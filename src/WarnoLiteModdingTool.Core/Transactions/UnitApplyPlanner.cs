using System.Text;
using WarnoLiteModdingTool.Core.Drafts;
using WarnoLiteModdingTool.Core.Indexing;
using WarnoLiteModdingTool.Core.Ndf;
using WarnoLiteModdingTool.Core.Projects;
using WarnoLiteModdingTool.Core.Units;
using WarnoLiteModdingTool.Core.Weapons;
using WarnoLiteModdingTool.Core.Divisions;
using WarnoLiteModdingTool.Core.Strategic;

namespace WarnoLiteModdingTool.Core.Transactions;

public sealed class UnitApplyPlanner(
    ModProjectDetector? detector = null,
    ProjectIndexer? indexer = null,
    UnitProjectLoader? unitLoader = null,
    WeaponProjectLoader? weaponLoader = null,
    DivisionProjectLoader? divisionLoader = null)
{
    private readonly ModProjectDetector _detector = detector ?? new ModProjectDetector();
    private readonly ProjectIndexer _indexer = indexer ?? new ProjectIndexer();
    private readonly UnitProjectLoader _unitLoader = unitLoader ?? new UnitProjectLoader();
    private readonly WeaponProjectLoader _weaponLoader = weaponLoader ?? new WeaponProjectLoader();
    private readonly DivisionProjectLoader _divisionLoader = divisionLoader ?? new DivisionProjectLoader();
    private readonly NdfFieldLocator _fieldLocator = new();
    private readonly NdfTopLevelScanner _scanner = new();

    public Task<ApplyPreview> PrepareAsync(
        string projectRoot,
        IReadOnlyList<DraftOperation> operations,
        CancellationToken cancellationToken = default,
        IProgress<MissileRepairProgress>? repairProgress = null) =>
        PrepareCoreAsync(projectRoot, operations, new ProjectReadScope(cancellation: cancellationToken), cancellationToken, repairProgress);

    public async Task<ApplyPreview> PrepareRepairsAsync(string projectRoot, IReadOnlyList<string> selected,
        CancellationToken cancellationToken = default, IProgress<MissileRepairProgress>? progress = null)
    {
        var scope = new ProjectReadScope(cancellation: cancellationToken); using var entered = scope.Enter();
        var operations = MissileDebugRepair.Analyze(projectRoot, cancellationToken, progress).Prepare(selected, cancellationToken);
        return await PrepareCoreAsync(projectRoot, operations, scope, cancellationToken, progress);
    }

    private async Task<ApplyPreview> PrepareCoreAsync(string root, IReadOnlyList<DraftOperation> operations,
        ProjectReadScope reads, CancellationToken token, IProgress<MissileRepairProgress>? progress)
    {
        var digest = ModSources.Open(root, true)?.Digest;
        var preview = await PlanAsync(root, operations, reads, token, progress);
        return ModSources.Bind(preview, digest);
    }

    private async Task<ApplyPreview> PlanAsync(string projectRoot, IReadOnlyList<DraftOperation> operations,
        ProjectReadScope readSnapshot, CancellationToken cancellationToken, IProgress<MissileRepairProgress>? repairProgress)
    {
        if (operations.Any(o => o.TargetKind == DraftTargetKind.SourceFile))
            return await SourceWorkspace.SourceEditing.Prepare(projectRoot, operations, cancellationToken);
        using var readScope = readSnapshot.Enter();
        if (operations.Count == 0)
        {
            throw new TransactionValidationException("没有可应用的草稿。");
        }

        if (operations.Select(item => item.Id).Distinct(StringComparer.Ordinal).Count() != operations.Count)
        {
            throw new TransactionValidationException("草稿包含重复操作编号。");
        }

        var root = Path.GetFullPath(projectRoot);
        using var currentDrafts = new DraftStore(root);
        var loadedDrafts = await currentDrafts.LoadAsync(cancellationToken);
        if (loadedDrafts.IsBlocked) throw new TransactionValidationException(loadedDrafts.Error ?? "草稿不可读取");
        var allOperations = UnitDraftLinks.Expand(operations, currentDrafts.Operations);
        var deleteNames = allOperations.Where(o=>o.TargetKind==DraftTargetKind.UnitDelete).Select(o=>o.ObjectName).ToHashSet();
        operations = allOperations.Where(o=>!deleteNames.Contains(o.ObjectName)||o.TargetKind==DraftTargetKind.UnitDelete).ToArray();
        if (operations.All(MissileDebugRepair.IsRepair))
            return MissileRepairPlanner.Prepare(root, operations, currentDrafts.Operations, cancellationToken, repairProgress)
                with { DraftRevision = currentDrafts.PersistedRevision };
        var sharedMotionOnly = operations.Any(MissileMotion.Has) && operations.All(o => MissileDebugRepair.IsRepair(o) ||
            o.TargetKind == DraftTargetKind.AmmoField && o.EditScope == DraftEditScope.AllReferences && MissileMotion.IsParameter(o.FieldKey) &&
            MissileMotion.Has(o) && o.ApBindings is null && !o.InsertAmmoField);
        var lifecycle = allOperations.Any(o=>MissileMotion.Has(o)||MissileDebugRepair.IsRepair(o)||ApBinding.Has(o)||UnitDraftLinks.Lifecycle(o)||o.TargetKind is DraftTargetKind.UnitCreate or DraftTargetKind.UnitPicture or DraftTargetKind.WeaponBatch or DraftTargetKind.WeaponStructure or DraftTargetKind.DamageDistance);
        var sharedAmmo = allOperations.Any(Batch.AmmoBatchPlanner.IsShared);
        var reviewInputs = lifecycle || sharedAmmo || allOperations.Any(o => o.FieldKey is "structure.tags" or "structure.specialties") || allOperations.Any(o => o.InsertAmmoField || AmmoProfessional.RequiresV3(o.FieldKey) || o.TargetKind is DraftTargetKind.DivisionText or DraftTargetKind.DivisionIdentity or DraftTargetKind.TerrainField or DraftTargetKind.DamageRule or DraftTargetKind.DamageDistance);
        var deletionReview = operations.Any(UnitDeletionV2.IsNew) ? UnitProjectGraph.Read(root, deletionScope: true) : null;
        var unitReview = reviewInputs && deletionReview is null ? allOperations.Any(o => MissileMotion.Has(o) || MissileDebugRepair.IsRepair(o))
            ? new Dictionary<string, byte[]>(MissileDebugRepair.Analyze(root, cancellationToken, repairProgress).Dependencies, StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, byte[]>(UnitProjectGraph.Read(root).Dependencies, StringComparer.OrdinalIgnoreCase) : null;
        var historyPath = Path.Combine(root,UnitCreationHistory.LedgerPath);
        if(unitReview is not null) unitReview[UnitCreationHistory.LedgerPath] = File.Exists(historyPath)?File.ReadAllBytes(historyPath):[];

        var context = _detector.Detect(root);
        if (!context.IsRecognized)
        {
            throw new TransactionValidationException(context.Summary);
        }

        var index = await _indexer.IndexAsync(context, cancellationToken: cancellationToken);
        var unitCapability = index.Modules.FirstOrDefault(item => item.Key == "units");
        if (operations.Any(o => !Batch.AmmoBatchPlanner.IsShared(o) && !MissileDebugRepair.IsRepair(o) && !(o.TargetKind == DraftTargetKind.DamageDistance && o.EditScope == DraftEditScope.AllReferences) && o.TargetKind != DraftTargetKind.AmmoName && o.TargetKind is not (DraftTargetKind.StrategicPlan or DraftTargetKind.StrategicPack or DraftTargetKind.GlobalRule or DraftTargetKind.ExperienceLevel or DraftTargetKind.TerrainField or DraftTargetKind.DamageRule or DraftTargetKind.DivisionText)) &&
            (unitCapability?.CanScan != true || unitCapability.Availability == ModuleAvailability.ParseError))
        {
            throw new TransactionValidationException("单位模块当前不可安全写入；请先处理扫描诊断。");
        }

        var smokeStructure = operations.Any(o => WeaponStructurePlanner.Smoke(o) != null);
        var hasWeaponOperations = smokeStructure || operations.Any(item => item.TargetKind is
            DraftTargetKind.WeaponField or DraftTargetKind.MountedWeaponAmmo or DraftTargetKind.AmmoField or DraftTargetKind.UnitWeaponReference or DraftTargetKind.UnitCreate or DraftTargetKind.AmmoName or DraftTargetKind.WeaponBatch or DraftTargetKind.WeaponStructure or DraftTargetKind.DamageDistance);
        if (hasWeaponOperations)
        {
            var weaponCapability = index.Modules.FirstOrDefault(item => item.Key == "weapons");
            var ammoCapability = index.Modules.FirstOrDefault(item => item.Key == "ammo");
            var needsWeapons = smokeStructure || operations.Any(o => o.TargetKind is DraftTargetKind.WeaponField or DraftTargetKind.MountedWeaponAmmo or DraftTargetKind.UnitWeaponReference or DraftTargetKind.UnitCreate or DraftTargetKind.WeaponBatch or DraftTargetKind.WeaponStructure || o.TargetKind == DraftTargetKind.AmmoField && !Batch.AmmoBatchPlanner.IsShared(o) || o.TargetKind == DraftTargetKind.DamageDistance && o.EditScope != DraftEditScope.AllReferences);
            if ((needsWeapons && weaponCapability?.CanScan != true) || weaponCapability?.Availability == ModuleAvailability.ParseError || unitCapability?.Availability == ModuleAvailability.ParseError ||
                ammoCapability?.CanScan != true || ammoCapability.Availability == ModuleAvailability.ParseError)
            {
                throw new TransactionValidationException("Weapon/Ammo 模块当前不完整或存在解析错误，无法安全计算共享影响。");
            }
        }

        repairProgress?.Report(new("核对草稿 / Checking drafts", 0, operations.Count));
        // Ordinary inline unit fields only need the selected unit baselines. The full
        // index and final candidate graph still validate file syntax and relationships.
        var capabilityOnly = !hasWeaponOperations && operations.All(o => o.TargetKind == DraftTargetKind.UnitCapabilities);
        var ordinaryUnits = operations.All(o => o.TargetKind == DraftTargetKind.NdfField && !MissileMotion.Has(o) && !ApBinding.Has(o));
        var unitNames = operations.Select(o => o.ObjectName).ToHashSet(StringComparer.Ordinal);
        var unitIndex = ordinaryUnits || capabilityOnly ? index with { Objects = index.Objects.Where(o => o.ModuleKey != "units" || unitNames.Contains(o.Name)).ToArray() } : index;
        var rulesOnly = operations.All(o => o.TargetKind is DraftTargetKind.GlobalRule or DraftTargetKind.ExperienceLevel or DraftTargetKind.TerrainField or DraftTargetKind.DamageRule);
        var workspace = capabilityOnly ? _unitLoader.LoadCapabilityTargets(context, unitIndex, cancellationToken) :
            sharedMotionOnly || rulesOnly ? _unitLoader.LoadWithoutUnitFields(context, cancellationToken) :
            await _unitLoader.LoadAsync(context, unitIndex, cancellationToken, referencesOnly: operations.All(Batch.AmmoBatchPlanner.IsShared));
        WeaponWorkspaceData? weaponWorkspace = null;
        if (hasWeaponOperations)
        {
            var weaponIndex = sharedMotionOnly ? index with { Objects = index.Objects.Where(o => o.ModuleKey == "ammo").ToArray() } : index;
            weaponWorkspace = await _weaponLoader.LoadAsync(context, weaponIndex, workspace, cancellationToken);
        }
        DivisionWorkspaceData? divisionWorkspace = null;
        if (operations.Any(item => item.TargetKind is DraftTargetKind.DivisionPlan or DraftTargetKind.DivisionIdentity or DraftTargetKind.DivisionText || item.TargetKind==DraftTargetKind.UnitCreate && UnitCreation.Read(item).Divisions.Count>0))
        {
            var divisionCapability = index.Modules.FirstOrDefault(item => item.Key == "divisions");
            if (divisionCapability?.CanScan != true || divisionCapability.Availability == ModuleAvailability.ParseError)
            {
                throw new TransactionValidationException("战术师模块存在解析错误，无法安全应用 P5 草稿。");
            }

            divisionWorkspace = await _divisionLoader.LoadAsync(context, index, workspace, cancellationToken);
            if (!divisionWorkspace.HasCompleteFileSet)
            {
                throw new TransactionValidationException("战术师编辑所需的五个文件不完整。");
            }
        }

        StrategicWorkspace? strategic = null;
        if (operations.Any(o => o.TargetKind is DraftTargetKind.StrategicPlan or DraftTargetKind.StrategicPack))
            strategic = await new StrategicLoader().LoadAsync(context, index, workspace, cancellationToken);
        var resolved = DraftResolver.Resolve(workspace, weaponWorkspace, divisionWorkspace, operations, strategic, cancellationToken);
        var conflicts = resolved.Where(item => item.Status == DraftResolutionStatus.Conflict).ToArray();
        if (conflicts.Length > 0)
        {
            throw new TransactionValidationException(
                "草稿基线冲突：" + string.Join("；", conflicts.Take(5).Select(item => $"{item.Operation.Summary}（{item.Reason}）")));
        }

        ValidateOperationIdentity(operations);
        foreach (var raw in operations.Where(o => o.TargetKind is DraftTargetKind.NdfField or DraftTargetKind.OptionalUnitModule &&
                     o.FieldKey is "structure.tags" or "structure.specialties"))
        {
            var graph = UnitProjectGraph.Read(root);
            var unit = graph.RequireObject(raw.RelativeSourceFile, raw.ObjectName);
            UnitCapabilities.ValidateModuleScope(graph.Body(unit), graph, raw.RelativeSourceFile,
                raw.FieldKey == "structure.tags" ? "TTagsModuleDescriptor" : "TUnitUIModuleDescriptor");
        }
        if (weaponWorkspace is not null && (operations.Any(ApBinding.Has) || operations.Any(o => o.FieldKey == ApBinding.PiercingKey || o.FieldKey == DamageDistance.ReferenceKey)))
            operations = ApBinding.Expand(weaponWorkspace, workspace.Rules!.Damage, operations);
        var damageOperations = operations;
        DistanceExpansion? distanceExpansion = null;
        if (operations.Any(o => o.TargetKind == DraftTargetKind.DamageDistance))
        {
            distanceExpansion = DamageDistance.Expand(workspace.Rules!.Damage, weaponWorkspace!, operations);
            weaponWorkspace = distanceExpansion.Workspace; operations = distanceExpansion.Operations;
        }
        if (operations.Any(o=>o.Module != "rules")) ValidateArmorFamilies(workspace, operations);
        if (weaponWorkspace is not null)
        {
            ValidateDamageFamilies(workspace, weaponWorkspace, operations);
            Batch.AmmoBatchPlanner.ValidateFinal(workspace, weaponWorkspace, operations);
            WeaponStructurePlanner.ValidateCombination(workspace, weaponWorkspace, operations);
        }
        var units = workspace.Units.ToDictionary(item => item.Name, StringComparer.Ordinal);
        var snapshots = new Dictionary<string, TextFileSnapshot>(StringComparer.OrdinalIgnoreCase);
        var replacements = new Dictionary<string, List<TextReplacement>>(StringComparer.OrdinalIgnoreCase);
        var summaries = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        TextFileSnapshot NdfSnapshot(string relativePath)
        {
            var normalized = Normalize(relativePath);
            if (!snapshots.TryGetValue(normalized, out var snapshot))
            {
                snapshot = TextFileSnapshot.Load(root, normalized, FormalTextFileKind.Ndf);
                snapshots[normalized] = snapshot;
            }

            return snapshot;
        }

        void AddReplacement(string relativePath, TextReplacement replacement, string summary)
        {
            var normalized = Normalize(relativePath);
            _ = NdfSnapshot(normalized);
            if (!replacements.TryGetValue(normalized, out var list))
            {
                list = [];
                replacements[normalized] = list;
            }

            list.Add(replacement);
            if (!summaries.TryGetValue(normalized, out var fileSummaries))
            {
                fileSummaries = [];
                summaries[normalized] = fileSummaries;
            }

            fileSummaries.Add(summary);
        }

        if (operations.Any(MissileDebugRepair.IsRepair))
        {
            var repairAnalysis = MissileDebugRepair.Analyze(root, cancellationToken, repairProgress);
            foreach (var operation in operations.Where(MissileDebugRepair.IsRepair))
            {
                var patch = repairAnalysis.Replacement(operation, cancellationToken);
                AddReplacement(patch.RelativePath, patch.Replacement, patch.Summary);
            }
        }
        foreach (var operation in operations.Where(item => item.TargetKind == DraftTargetKind.NdfField))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var unit = units[operation.ObjectName];
            var field = unit.Field(operation.FieldKey)
                ?? throw new TransactionValidationException($"字段不存在：{operation.FieldKey}");
            if (!UnitValueConverter.TryFormatTarget(field, operation.TargetValue, out var normalized, out var targetRaw, out var error))
            {
                throw new TransactionValidationException($"目标值校验失败：{operation.Summary}（{error}）");
            }

            if (!string.Equals(normalized, operation.TargetValue, StringComparison.Ordinal) ||
                !string.Equals(targetRaw, operation.TargetRaw, StringComparison.Ordinal))
            {
                throw new TransactionValidationException($"草稿目标值与当前字段规则不一致：{operation.Summary}");
            }

            var location = field.Location!;
            var snapshot = NdfSnapshot(location.RelativeSourceFile);
            AddReplacement(
                location.RelativeSourceFile,
                new TextReplacement(
                    location.CharacterOffset,
                    location.CharacterLength,
                    operation.BaselineRaw,
                    operation.TargetRaw,
                    operation.Summary),
                operation.Summary);
        }

        foreach (var operation in operations.Where(item => item.TargetKind == DraftTargetKind.OptionalUnitModule))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var unit = units[operation.ObjectName];
            var field = unit.Field(operation.FieldKey)
                ?? throw new TransactionValidationException($"字段不存在：{operation.FieldKey}");
            var error = string.Empty;
            if (!field.Definition.CanInsertWhenMissing || field.Availability != UnitFieldAvailability.Missing ||
                !UnitValueConverter.TryFormatTarget(field, operation.TargetValue, out var normalized, out var targetRaw, out error) ||
                !string.Equals(normalized, operation.TargetValue, StringComparison.Ordinal) ||
                !string.Equals(targetRaw, operation.TargetRaw, StringComparison.Ordinal))
            {
                throw new TransactionValidationException($"补建字段校验失败：{operation.Summary}（{error}）");
            }

            var snapshot = NdfSnapshot(unit.Source.RelativeSourceFile);
            var document = new NdfSyntaxDocument(snapshot.Text, unit.Source.CharacterOffset, unit.Source.CharacterLength);
            if (operation.FieldKey == "structure.specialties")
            {
                var modules = document.FindConstructors("TUnitUIModuleDescriptor");
                if (modules.Count != 1 || !UnitCapabilities.DirectModule(document, modules[0]) || document.FindDirectAssignments(modules[0], "SpecialtiesList").Count != 0)
                    throw new TransactionValidationException("单位特性插入锚点不唯一");
                var offset = document.StartOffset(new NdfValueSpan(modules[0].CloseTokenIndex, modules[0].CloseTokenIndex));
                AddReplacement(snapshot.RelativePath, new TextReplacement(offset, 0, "", "SpecialtiesList = " + operation.TargetRaw + snapshot.NewLine, operation.Summary), operation.Summary);
                continue;
            }
            AddReplacement(unit.Source.RelativeSourceFile, CapabilityFields.InsertShift(document, snapshot.Text,
                snapshot.NewLine, operation.TargetRaw, operation.Summary), operation.Summary);
        }

        var nameOperations = operations.Where(item => item.TargetKind == DraftTargetKind.UnitName).ToArray();
        ValidateAndPlanNameTokens(nameOperations, workspace, units, NdfSnapshot, AddReplacement);
        ValidateUpgradeReferences(operations, workspace);

        var weaponPlan = weaponWorkspace is null
            ? new WeaponApplyPlan([], new Dictionary<string, IReadOnlyList<string>>(), [])
            : new WeaponApplyPlanner().Plan(root, workspace, weaponWorkspace, operations, NdfSnapshot);
        foreach (var item in weaponPlan.Replacements)
        {
            AddReplacement(item.RelativePath, item.Replacement, item.Summary);
        }

        var divisionPlanner = new DivisionApplyPlanner();
        var divisionPlan = divisionPlanner.Plan(root, divisionWorkspace, operations, NdfSnapshot);
        foreach (var item in divisionPlan.Replacements)
        {
            AddReplacement(item.RelativePath, item.Replacement, item.Summary);
        }

        var plannedFiles = new List<PlannedFileChange>();
        foreach (var pair in replacements.OrderBy(item => item.Key, StringComparer.OrdinalIgnoreCase))
        {
            var snapshot = snapshots[pair.Key];
            var candidate = SemicolonCsvDocument.ApplyReplacements(snapshot.Text, pair.Value);
            var expectedNewObjects = (weaponPlan.NewObjectsByFile.GetValueOrDefault(pair.Key) ?? [])
                .Concat(divisionPlan.NewObjectsByFile.GetValueOrDefault(pair.Key) ?? [])
                .ToArray();
            ValidateNdfCandidate(snapshot, candidate, operations.Where(item =>
                item.TargetKind is DraftTargetKind.NdfField or DraftTargetKind.OptionalUnitModule &&
                string.Equals(Normalize(item.RelativeSourceFile), pair.Key, StringComparison.OrdinalIgnoreCase)).ToArray(),
                expectedNewObjects);
            plannedFiles.Add(ToWriteChange(snapshot, candidate, summaries[pair.Key]));
        }

        foreach (var csvGroup in nameOperations.GroupBy(item => Normalize(item.RelativeSourceFile), StringComparer.OrdinalIgnoreCase))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var snapshot = TextFileSnapshot.Load(root, csvGroup.Key, FormalTextFileKind.Csv, allowMissing: true);
            var candidate = BuildCsvCandidate(snapshot, csvGroup.ToArray());
            plannedFiles.Add(ToWriteChange(snapshot, candidate, csvGroup.Select(item => item.Summary).ToArray()));
        }

        if (strategic is not null)
        {
            var strategicChanges = new StrategicPlanner().Plan(strategic, operations, plannedFiles);
            foreach (var change in strategicChanges)
            {
                plannedFiles.RemoveAll(f => f.RelativePath.Equals(change.RelativePath, StringComparison.OrdinalIgnoreCase));
                plannedFiles.Add(change);
            }
        }
        workspace.Rules?.Plan(operations, plannedFiles);
        divisionPlanner.ValidateCandidates(divisionWorkspace, divisionPlan, plannedFiles);
        var emblemDependencies = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        DivisionIdentity.Plan(root,divisionWorkspace,index,operations,plannedFiles,emblemDependencies);
        var creationOrigins = operations.Any(o => o.TargetKind == DraftTargetKind.UnitCreate)
            ? UnitCreation.Plan(root, workspace, weaponWorkspace!, divisionWorkspace, index, operations, plannedFiles) : [];
        if(weaponWorkspace is not null)AmmoNames.Plan(root,workspace,weaponWorkspace,operations,plannedFiles);
        var structureMessages = weaponWorkspace is null ? [] : WeaponStructurePlanner.Plan(root, workspace, weaponWorkspace, operations, plannedFiles);
        if(strategic is not null)StrategicPackEditing.Plan(strategic,operations,plannedFiles);
        DivisionText.Plan(root, divisionWorkspace, operations, currentDrafts.Operations, plannedFiles);
        workspace.Rules?.Terrain.Plan(operations, plannedFiles);
        if (distanceExpansion is not null) DamageDistance.Append(root, distanceExpansion, plannedFiles);
        if (operations.Any(o => o.TargetKind == DraftTargetKind.DamageRule)) workspace.Rules!.Damage.Plan(operations, plannedFiles);
        var experienceEdits = operations.Any(o => o.TargetKind == DraftTargetKind.ExperienceLevel) ? workspace.Rules!.Experience : null;
        var finalExperience = experienceEdits?.Plan(operations, plannedFiles);
        var experience = operations.Any(o=>o.FieldKey=="experience.type") ? ExperienceCatalog.Load(root) : null;
        experience?.Validate(operations);
        UnitCapabilities.Plan(root,operations,plannedFiles);
        CarrierOrders.Plan(root,operations,plannedFiles);
        var pictureDependencies = Images.UnitPictures.Plan(root,operations,plannedFiles);
        foreach(var (path, bytes) in emblemDependencies) pictureDependencies[path] = bytes;
        UnitIdentityEditing.Plan(root,operations,plannedFiles);
        UnitDeletion.Plan(root,workspace,operations,plannedFiles);
        var deletionResult = deletionReview is null ? null : UnitDeletionV2.Plan(root, workspace, operations, plannedFiles);
        if (finalExperience is not null && operations.Any(o => o.TargetKind is DraftTargetKind.UnitRename or DraftTargetKind.UnitDelete))
            finalExperience = Rules.ExperienceWorkspace.Load(root, plannedFiles.Where(f => f.Kind == FormalTextFileKind.Ndf).ToDictionary(f => f.RelativePath, f => Encoding.UTF8.GetString(f.CandidateBytes), StringComparer.OrdinalIgnoreCase));
        if(operations.Any(o=>o.TargetKind is DraftTargetKind.UnitRename or DraftTargetKind.UnitDelete)) UnitLifecycleValidation.Validate(root,plannedFiles, deletionResult);
        if (distanceExpansion is not null) DamageDistance.ValidateFinal(new Rules.DamageWorkspace(root, plannedFiles), damageOperations, distanceExpansion);
        var capabilityGraph = CapabilityFields.ValidateFinal(root, operations, plannedFiles);
        var aviationDependencies = AviationMovement.ValidateFinal(root, workspace.Units, operations, plannedFiles);
        foreach (var dependency in aviationDependencies) pictureDependencies[dependency.Key] = dependency.Value;
        var backupId = CreateBackupId("apply");
        UnitCreationHistory.Plan(root,operations,plannedFiles,backupId, deletionResult);
        var preparedUtc = DateTimeOffset.UtcNow;
        if (weaponWorkspace is not null &&
            (weaponPlan.ValidationMessages.Count > 0 || structureMessages.Count > 0 || operations.Any(o => o.TargetKind == DraftTargetKind.UnitCreate)))
        {
            ValidateCandidateReferenceClosure(index, plannedFiles, weaponWorkspace);
        }
        MissileDebugRepair.ValidateFinal(root, plannedFiles, cancellationToken);
        var weaponSafetyMessages = new List<string>();
        var weaponSafetyDependencies = sharedMotionOnly
            ? WeaponSafety.ValidateSharedMotion(root, weaponWorkspace!, operations, plannedFiles, weaponSafetyMessages)
            : WeaponSafety.ValidatePrepared(root, plannedFiles, weaponSafetyMessages, true, creationOrigins,
                capabilityOnly ? UnitProjectGraph.Read(root) : null, capabilityOnly ? capabilityGraph : null);
        var validation = new List<string>
        {
            $"已重新索引并确认 {operations.Count} 项草稿基线",
            $"已构建并验证 {plannedFiles.Count} 个正式文件候选"
        };
        if (nameOperations.Length > 0) validation.Add("已校验本批单位名称与 NameToken / Checked unit names and tokens in this batch");
        if (divisionWorkspace != null) validation.Add("已校验战术师候选 / Checked tactical division candidates");
        validation.AddRange(weaponPlan.ValidationMessages);
        validation.AddRange(weaponSafetyMessages);
        validation.AddRange(structureMessages);
        validation.AddRange(divisionPlan.ValidationMessages);
        if (deletionResult is not null)
        {
            validation.RemoveAll(m => m.StartsWith("NDF 对象签名") || m.StartsWith("战术默认 Deck"));
            validation.Add("删除已检查明确目标及写入区段；共享资源保留 / Deletion target and patches checked; shared resources retained");
            validation.AddRange(deletionResult.Warnings);
        }
        if (lifecycle) validation.Add("提交前将复查相关输入文件和关联草稿 / Related files and drafts will be checked again before writing");
        if (deleteNames.Count > 0) validation.Add("删除组中同单位的编辑草稿本次不写入，删除成功后随组清理；共享资源保留");
        if (finalExperience is not null)
        {
            validation.Add("经验路线、效果数值及最终组合已验证；游戏提示文本未同步");
            foreach (var route in finalExperience.Routes.Where(r => operations.Any(o => o.TargetKind == DraftTargetKind.ExperienceLevel && o.ObjectName == r.Name)))
                validation.Add(route.Name + " · 最终共享使用者 " + route.Users.Count + "\n" + string.Join("\n", route.Users));
        }
        if (strategic is not null) validation.Add("战略编组、单位/运输、共享隔离及 PackIndex 候选已校验");
        var logRelativePath = Normalize(Path.Combine("logs", $"WARNO Lite Modding Tool-{backupId}.md"));
        var logSnapshot = TextFileSnapshot.Load(root, logRelativePath, FormalTextFileKind.Log, allowMissing: true);
        if (logSnapshot.Existed)
        {
            throw new TransactionValidationException($"目标日志已存在：{logRelativePath}");
        }

        var logText = BuildApplyLog(backupId, preparedUtc, operations, plannedFiles, validation);
        plannedFiles.Add(ToWriteChange(logSnapshot, logText, ["写入本次应用记录"]));

        if (!readSnapshot.IsStable()) throw new TransactionValidationException("准备预览期间源文件发生变化，请重新预览。");
        return new ApplyPreview(
            root,
            backupId,
            preparedUtc,
            allOperations.ToArray(),
            plannedFiles,
            validation.ToArray())
        {
            DraftRevision = currentDrafts.PersistedRevision,
            FullNdfReview = allOperations.Any(o => MissileMotion.Has(o) || MissileDebugRepair.IsRepair(o)),
            DeletionReview = deletionReview, DeletionWarnings = deletionResult?.Warnings.ToArray() ?? [],
            ObservedFiles = readSnapshot.ObservedPaths, PictureReadDependencies = pictureDependencies,
            WeaponReadDependencies = weaponSafetyDependencies, ReadDependencies = experience?.Dependencies ?? new(),
            ExperienceReview = experienceEdits?.Review(operations), UnitReadDependencies = unitReview,
            DraftReview = reviewInputs || operations.Any(o => AviationMovement.IsField(o.FieldKey) || o.GroupId?.StartsWith("aviation-speed:", StringComparison.Ordinal) == true)
                ? currentDrafts.Operations.ToArray() : null
        };
    }

    internal static string CreateBackupId(string prefix) =>
        $"{prefix}-{DateTime.UtcNow:yyyyMMddTHHmmssfffZ}-{Guid.NewGuid():N}"[..42];

    internal static PlannedFileChange ToWriteChange(
        TextFileSnapshot snapshot,
        string candidate,
        IReadOnlyList<string> summaries) =>
        new(
            snapshot.RelativePath,
            snapshot.FullPath,
            snapshot.Kind,
            PlannedFileAction.Write,
            snapshot.Existed,
            snapshot.OriginalBytes,
            snapshot.Encode(candidate),
            snapshot.LastWriteUtc,
            summaries);

    internal static void ValidateOperationIdentity(IReadOnlyList<DraftOperation> operations)
    {
        foreach (var operation in operations)
        {
            var expectedModule = operation.TargetKind switch
            {
                DraftTargetKind.WeaponField or DraftTargetKind.MountedWeaponAmmo or DraftTargetKind.WeaponBatch or DraftTargetKind.WeaponStructure or DraftTargetKind.MissileDebugRepair => "weapons",
                DraftTargetKind.AmmoField or DraftTargetKind.AmmoName => "ammo",
                DraftTargetKind.DivisionPlan or DraftTargetKind.DivisionIdentity or DraftTargetKind.DivisionText => "divisions",
                DraftTargetKind.StrategicPlan => "strategic",
                DraftTargetKind.StrategicPack => "sp",
                DraftTargetKind.GlobalRule or DraftTargetKind.ExperienceLevel or DraftTargetKind.TerrainField or DraftTargetKind.DamageRule => "rules",
                DraftTargetKind.DamageDistance => "ammo",
                _ => "units"
            };
            if (!string.Equals(operation.Module, expectedModule, StringComparison.Ordinal) ||
                !string.Equals(
                    operation.Id,
                    DraftOperation.CreateId(operation.TargetKind, operation.RelativeSourceFile, operation.ObjectName, operation.FieldKey),
                    StringComparison.Ordinal))
            {
                throw new TransactionValidationException($"草稿身份无效：{operation.Summary}");
            }
        }
    }

    private static void ValidateArmorFamilies(UnitWorkspaceData workspace, IReadOnlyList<DraftOperation> operations)
    {
        var active = operations
            .Where(item => item.TargetKind == DraftTargetKind.NdfField && item.Module == "units")
            .ToDictionary(item => (item.ObjectName, item.FieldKey), item => item, EqualityComparer<(string, string)>.Default);
        foreach (var unit in workspace.Units)
        {
            foreach (var side in new[] { "front", "side", "rear", "top" })
            {
                var familyKey = $"armor.{side}.family";
                var indexKey = $"armor.{side}";
                var familyRaw = active.GetValueOrDefault((unit.Name, familyKey))?.TargetRaw ?? unit.Field(familyKey)?.RawValue ?? string.Empty;
                var familyName = NdfSyntaxDocument.Leaf(familyRaw);
                var index = active.GetValueOrDefault((unit.Name, indexKey))?.TargetValue ?? unit.Field(indexKey)?.DisplayValue;
                if (workspace.DamageResistance.ResistanceFamilies.FirstOrDefault(item => item.Name == familyName) is { } family &&
                    (!int.TryParse(index, out var parsed) || parsed < family.MinimumIndex || parsed > family.MaximumIndex))
                {
                    throw new TransactionValidationException($"{unit.DisplayName} 的{side}护甲索引超出 {familyName} 的 {family.MinimumIndex}–{family.MaximumIndex} 范围");
                }

                if (!string.Equals(familyName, "ResistanceFamily_infanterie", StringComparison.Ordinal))
                {
                    continue;
                }

                if (!string.Equals(index, "1", StringComparison.Ordinal))
                {
                    throw new TransactionValidationException($"{unit.DisplayName} 的{side}步兵护甲族装甲索引必须为 1");
                }
            }
        }
    }

    private static void ValidateDamageFamilies(
        UnitWorkspaceData units,
        WeaponWorkspaceData weapons,
        IReadOnlyList<DraftOperation> operations)
    {
        var relevant = operations.Where(item => item.TargetKind == DraftTargetKind.AmmoField).ToArray();
        foreach (var ammo in weapons.Ammunition)
        {
            var familyRaw = relevant.FirstOrDefault(item => item.ObjectName == ammo.Name && item.FieldKey == "ammo.damage.family")?.TargetRaw
                            ?? ammo.Field("ammo.damage.family")?.RawValue;
            var indexValue = relevant.FirstOrDefault(item => item.ObjectName == ammo.Name && item.FieldKey == "ammo.damage.index")?.TargetValue
                             ?? ammo.Field("ammo.damage.index")?.DisplayValue;
            if (familyRaw is null || indexValue is null)
            {
                continue;
            }

            var familyName = NdfSyntaxDocument.Leaf(familyRaw);
            var family = units.DamageResistance.DamageFamilies.FirstOrDefault(item => item.Name == familyName);
            if (family is not null && (!int.TryParse(indexValue, out var index) || index < family.MinimumIndex || index > family.MaximumIndex))
            {
                throw new TransactionValidationException($"{ammo.Name} 的伤害索引超出 {familyName} 的 {family.MinimumIndex}–{family.MaximumIndex} 范围");
            }
        }
    }

    private void ValidateAndPlanNameTokens(
        IReadOnlyList<DraftOperation> operations,
        UnitWorkspaceData workspace,
        IReadOnlyDictionary<string, UnitRecord> units,
        Func<string, TextFileSnapshot> getSnapshot,
        Action<string, TextReplacement, string> addReplacement)
    {
        if (operations.Count == 0)
        {
            return;
        }

        var desiredByUnit = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var operation in operations)
        {
            var unit = units[operation.ObjectName];
            var baselineToken = operation.BaselineNameToken
                ?? throw new TransactionValidationException($"名称草稿缺少 NameToken 基线：{operation.Summary}");
            var targetToken = operation.NameToken
                ?? throw new TransactionValidationException($"名称草稿缺少目标 NameToken：{operation.Summary}");
            if (!string.Equals(unit.NameToken, baselineToken, StringComparison.Ordinal))
            {
                throw new TransactionValidationException($"NameToken 基线已变化：{operation.Summary}");
            }

            WarnoLiteModdingTool.Core.Localisation.VanillaNames.RequireAvailable();
            if (operation.RequiresNameTokenChange && WarnoLiteModdingTool.Core.Localisation.VanillaNames.Lookup("UNITS", targetToken) is not null)
                throw new TransactionValidationException("名称token已占用");
            var mustReplace = unit.NameTokenRequiresReplacement;
            if ((mustReplace && !operation.RequiresNameTokenChange) || targetToken.Length != 10 ||
                (operation.RequiresNameTokenChange == string.Equals(targetToken, baselineToken, StringComparison.Ordinal)))
            {
                throw new TransactionValidationException($"NameToken 变更规则无效：{operation.Summary}");
            }

            desiredByUnit[unit.Name] = targetToken;
            if (!operation.RequiresNameTokenChange)
            {
                continue;
            }

            var snapshot = getSnapshot(unit.Source.RelativeSourceFile);
            var document = new NdfSyntaxDocument(snapshot.Text, unit.Source.CharacterOffset, unit.Source.CharacterLength);
            var match = _fieldLocator.Locate(document, new NdfFieldSelector("TUnitUIModuleDescriptor", "NameToken"));
            if (match.Values.Count != 1)
            {
                throw new TransactionValidationException($"NameToken 字段不唯一：{unit.Name}");
            }

            var span = match.Values[0];
            var raw = document.Raw(span);
            if (raw.Length < 2 || raw[0] is not ('\'' or '"') || raw[^1] != raw[0] ||
                !string.Equals(NdfSyntaxDocument.Unquote(raw), baselineToken, StringComparison.Ordinal))
            {
                throw new TransactionValidationException($"NameToken 不是可安全替换的字符串：{unit.Name}");
            }

            var targetRaw = $"{raw[0]}{targetToken}{raw[0]}";
            addReplacement(
                unit.Source.RelativeSourceFile,
                new TextReplacement(
                    document.StartOffset(span),
                    document.Length(span),
                    raw,
                    targetRaw,
                    $"{unit.DisplayName} · NameToken：{baselineToken} → {targetToken}"),
                $"{unit.DisplayName} · NameToken：{baselineToken} → {targetToken}");
        }

        var finalTokens = workspace.Units
            .Select(unit => desiredByUnit.TryGetValue(unit.Name, out var target) ? target : unit.NameToken)
            .Where(token => !string.IsNullOrWhiteSpace(token))
            .GroupBy(token => token!, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);
        foreach (var targetToken in desiredByUnit.Values)
        {
            if (finalTokens.GetValueOrDefault(targetToken) != 1)
            {
                throw new TransactionValidationException($"目标 NameToken 不唯一：{targetToken}");
            }
        }
    }

    private static void ValidateUpgradeReferences(
        IReadOnlyList<DraftOperation> operations,
        UnitWorkspaceData workspace)
    {
        var upgradeOperations = operations.Where(item => item.FieldKey == "structure.upgradeFrom").ToArray();
        if (upgradeOperations.Length == 0)
        {
            return;
        }

        var names = workspace.Units.Select(item => item.Name).ToHashSet(StringComparer.Ordinal);
        var graph = workspace.Units.ToDictionary(
            unit => unit.Name,
            unit => NdfSyntaxDocument.Leaf(unit.Field("structure.upgradeFrom")?.RawValue ?? string.Empty),
            StringComparer.Ordinal);
        foreach (var operation in upgradeOperations)
        {
            var target = NdfSyntaxDocument.Leaf(operation.TargetRaw);
            if (!names.Contains(target))
            {
                throw new TransactionValidationException($"UpgradeFromUnit 目标不存在：{target}");
            }

            graph[operation.ObjectName] = target;
        }

        foreach (var operation in upgradeOperations)
        {
            var visited = new HashSet<string>(StringComparer.Ordinal);
            var current = operation.ObjectName;
            while (!string.IsNullOrWhiteSpace(current) && graph.TryGetValue(current, out var next))
            {
                if (!visited.Add(current))
                {
                    throw new TransactionValidationException($"UpgradeFromUnit 会形成循环：{operation.ObjectName}");
                }

                current = next;
            }
        }
    }

    private void ValidateNdfCandidate(
        TextFileSnapshot snapshot,
        string candidate,
        IReadOnlyList<DraftOperation> fieldOperations,
        IReadOnlyList<string> expectedNewObjects)
    {
        var module = Path.GetFileName(snapshot.FullPath) switch
        {
            "WeaponDescriptor.ndf" => "weapons",
            "Ammunition.ndf" or "AmmunitionMissiles.ndf" => "ammo",
            _ => "units"
        };
        var originalScan = _scanner.Scan(snapshot.Text, snapshot.FullPath, module, snapshot.ProjectRoot);
        var candidateScan = _scanner.Scan(candidate, snapshot.FullPath, module, snapshot.ProjectRoot);
        if (candidateScan.Diagnostics.Any(item => item.Severity == NdfDiagnosticSeverity.Error))
        {
            throw new TransactionValidationException($"候选 NDF 结构校验失败：{snapshot.RelativePath}");
        }

        var originalSignature = originalScan.Objects.Select(item => (item.Name, item.TypeName)).ToArray();
        var candidateSignature = candidateScan.Objects.Select(item => (item.Name, item.TypeName)).ToArray();
        if (!originalSignature.All(candidateSignature.Contains) ||
            candidateSignature.Length != originalSignature.Length + expectedNewObjects.Count ||
            expectedNewObjects.Any(name => candidateSignature.Count(item => item.Name == name) != 1))
        {
            throw new TransactionValidationException($"候选 NDF 顶层对象签名发生变化：{snapshot.RelativePath}");
        }

        if (fieldOperations.Count == 0)
        {
            return;
        }

        var candidateUnits = new UnitCatalogBuilder().Build(
            candidateScan.Objects,
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { [snapshot.FullPath] = candidate });
        foreach (var operation in fieldOperations)
        {
            var field = candidateUnits.Single(unit => unit.Name == operation.ObjectName).Field(operation.FieldKey);
            if (field is null || !string.Equals(field.RawValue, operation.TargetRaw, StringComparison.Ordinal))
            {
                throw new TransactionValidationException($"候选字段值校验失败：{operation.Summary}");
            }
        }
    }

    private void ValidateCandidateReferenceClosure(
        ProjectIndexResult index,
        IReadOnlyList<PlannedFileChange> files,
        WeaponWorkspaceData workspace)
    {
        var candidates = files.Where(file => file.Kind == FormalTextFileKind.Ndf).Select(file =>
        {
            var text = new UTF8Encoding(false, true).GetString(file.CandidateBytes);
            var module = index.Objects.FirstOrDefault(o => string.Equals(o.SourceFile, file.FullPath, StringComparison.OrdinalIgnoreCase))?.ModuleKey ?? "units";
            var scan = _scanner.Scan(text, file.FullPath, module,
                Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(file.FullPath))) ?? string.Empty);
            return (File: file, Text: text, Objects: scan.Objects);
        }).ToArray();
        var changedPaths = candidates.Select(c => c.File.FullPath).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var weaponTypes = workspace.Weapons.Select(w => w.Source.TypeName).ToHashSet(StringComparer.Ordinal);
        var ammoTypes = workspace.Ammunition.Select(a => a.Source.TypeName).ToHashSet(StringComparer.Ordinal);
        // Use every final candidate declaration, including objects produced by UnitCreation.
        // Declarations in a replaced file must not survive solely through the old index.
        var declarations = index.Objects.Where(o => !changedPaths.Contains(o.SourceFile))
            .Concat(candidates.SelectMany(c => c.Objects)).ToArray();
        HashSet<string> Names(HashSet<string> types)
        {
            var groups = declarations.Where(o => types.Contains(o.TypeName)).GroupBy(o => o.Name, StringComparer.Ordinal).ToArray();
            var duplicate = groups.FirstOrDefault(g => g.Count() > 1);
            if (duplicate is not null) throw new TransactionValidationException($"候选武器/弹药对象重复：{duplicate.Key}");
            return groups.Select(g => g.Key).ToHashSet(StringComparer.Ordinal);
        }
        var weaponNames = Names(weaponTypes);
        var ammoNames = Names(ammoTypes);
        foreach (var candidate in candidates)
        {
            foreach (var descriptor in candidate.Objects)
            {
                var document = new NdfSyntaxDocument(candidate.Text, descriptor.CharacterOffset, descriptor.CharacterLength);
                if (weaponTypes.Contains(descriptor.TypeName))
                {
                    var missing = document.FindReferenceLeaves("Ammo_").Where(name => !ammoNames.Contains(name)).ToArray();
                    if (missing.Length > 0)
                        throw new TransactionValidationException($"候选 Weapon 存在悬空 Ammo 引用：{string.Join(", ", missing.Take(3))}");
                }
                else if (descriptor.ModuleKey == "units")
                {
                    var missing = document.FindReferenceLeaves("WeaponDescriptor_").Where(name => !weaponNames.Contains(name)).ToArray();
                    if (missing.Length > 0)
                        throw new TransactionValidationException($"候选 Unit 存在悬空 Weapon 引用：{string.Join(", ", missing.Take(3))}");
                }
            }
        }
    }

    private static string BuildCsvCandidate(TextFileSnapshot snapshot, IReadOnlyList<DraftOperation> operations)
    {
        var source = snapshot.Text;
        if (source.Length == 0)
        {
            source = "\"TOKEN\";\"REFTEXT\"";
        }

        var document = SemicolonCsvDocument.Parse(source);
        var header = document.Rows.FirstOrDefault();
        if (header is null || header.Fields.Count < 2 ||
            !string.Equals(header.Fields[0].Value.Trim(), "TOKEN", StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(header.Fields[1].Value.Trim(), "REFTEXT", StringComparison.OrdinalIgnoreCase))
        {
            throw new TransactionValidationException($"UNITS.csv 表头不是 TOKEN;REFTEXT：{snapshot.RelativePath}");
        }

        var replacements = new List<TextReplacement>();
        var appended = new List<string>();
        var usedRows = new HashSet<int>();
        foreach (var operation in operations)
        {
            var baselineToken = operation.BaselineNameToken!;
            var targetToken = operation.NameToken!;
            var baselineRows = document.Rows.Skip(1)
                .Where(row => row.Fields.Count >= 2 && string.Equals(row.Fields[0].Value.Trim(), baselineToken, StringComparison.Ordinal))
                .ToArray();
            if (baselineRows.Length > 1)
            {
                throw new TransactionValidationException($"UNITS.csv token 行不唯一：{baselineToken}");
            }

            var targetRows = document.Rows.Skip(1)
                .Where(row => row.Fields.Count >= 1 && string.Equals(row.Fields[0].Value.Trim(), targetToken, StringComparison.Ordinal))
                .ToArray();
            if (!string.Equals(targetToken, baselineToken, StringComparison.Ordinal) && targetRows.Length > 0)
            {
                throw new TransactionValidationException($"目标 token 已存在于 UNITS.csv：{targetToken}");
            }

            if (baselineRows.Length == 0 || operation.RequiresNameTokenChange)
            {
                appended.Add($"{SemicolonCsvDocument.Quote(targetToken)};{SemicolonCsvDocument.Quote(operation.TargetValue)}");
                continue;
            }

            var row = baselineRows[0];
            if (!usedRows.Add(row.Offset))
            {
                throw new TransactionValidationException($"多个名称操作命中同一 CSV 行：{baselineToken}");
            }

            if (!string.Equals(targetToken, baselineToken, StringComparison.Ordinal))
            {
                var tokenField = row.Fields[0];
                replacements.Add(new TextReplacement(
                    tokenField.Offset,
                    tokenField.Length,
                    tokenField.Raw,
                    SemicolonCsvDocument.Quote(targetToken),
                    $"UNITS.csv token {baselineToken}"));
            }

            var nameField = row.Fields[1];
            replacements.Add(new TextReplacement(
                nameField.Offset,
                nameField.Length,
                nameField.Raw,
                SemicolonCsvDocument.Quote(operation.TargetValue),
                $"UNITS.csv 名称 {targetToken}"));
        }

        var candidate = SemicolonCsvDocument.ApplyReplacements(source, replacements);
        if (appended.Count > 0)
        {
            var endsWithNewLine = candidate.EndsWith('\n') || candidate.EndsWith('\r');
            if (!endsWithNewLine)
            {
                candidate += snapshot.NewLine;
            }

            candidate += string.Join(snapshot.NewLine, appended);
            if (endsWithNewLine)
            {
                candidate += snapshot.NewLine;
            }
        }

        var verified = SemicolonCsvDocument.Parse(candidate);
        foreach (var operation in operations)
        {
            var rows = verified.Rows.Skip(1).Where(row =>
                row.Fields.Count >= 2 && string.Equals(row.Fields[0].Value.Trim(), operation.NameToken, StringComparison.Ordinal)).ToArray();
            if (rows.Length != 1 || !string.Equals(rows[0].Fields[1].Value, operation.TargetValue, StringComparison.Ordinal))
            {
                throw new TransactionValidationException($"UNITS.csv 候选校验失败：{operation.Summary}");
            }
        }

        return candidate;
    }

    internal static string BuildApplyLog(
        string backupId,
        DateTimeOffset preparedUtc,
        IReadOnlyList<DraftOperation> operations,
        IReadOnlyList<PlannedFileChange> files,
        IReadOnlyList<string> validation)
    {
        var builder = new StringBuilder();
        builder.AppendLine("# WARNO Lite Modding Tool 应用记录");
        builder.AppendLine();
        builder.AppendLine($"- 应用时间：{preparedUtc:O}");
        builder.AppendLine($"- 备份编号：`{backupId}`");
        var modules = operations.Select(item => item.Module).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal);
        builder.AppendLine($"- 模块：{string.Join(" / ", modules)}");
        builder.AppendLine($"- 操作数量：{operations.Count}");
        builder.AppendLine();
        builder.AppendLine("## 修改");
        builder.AppendLine();
        foreach (var operation in operations)
        {
            var scope = operation.EditScope switch
            {
                DraftEditScope.SelectedUnits => $"所选 Unit（{operation.SelectedUnitNames?.Count ?? 0}）",
                DraftEditScope.AllReferences => "全部引用",
                DraftEditScope.CurrentUnit => "仅当前 Unit",
                _ => "当前 Unit"
            };
            var isolation = operation.TargetKind switch
            {
                DraftTargetKind.AmmoField when operation.EditScope != DraftEditScope.AllReferences => "自动克隆最小 Ammo→Weapon→Unit 链",
                DraftTargetKind.WeaponField or DraftTargetKind.MountedWeaponAmmo when operation.EditScope != DraftEditScope.AllReferences => "必要时克隆 Weapon 并重定向 Unit",
                DraftTargetKind.AmmoField or DraftTargetKind.WeaponField or DraftTargetKind.MountedWeaponAmmo => "直接修改共享对象",
                _ => "不涉及 Weapon/Ammo 克隆"
            };
            builder.AppendLine($"- `{operation.ObjectName}` · `{operation.FieldPath}`：`{Inline(operation.BaselineValue)}` → `{Inline(operation.TargetValue)}`；文件 `{Normalize(operation.RelativeSourceFile)}`；影响范围：{scope}；共享/隔离：{isolation}。");
        }

        builder.AppendLine();
        builder.AppendLine("## 文件");
        builder.AppendLine();
        foreach (var file in files)
        {
            builder.AppendLine($"- `{file.RelativePath}`");
        }

        builder.AppendLine();
        builder.AppendLine("## 校验");
        builder.AppendLine();
        foreach (var message in validation)
        {
            builder.AppendLine($"- {message}");
        }

        return builder.ToString();
    }

    private static string Inline(string value) => value.Replace("`", "'", StringComparison.Ordinal).Replace("\r", " ").Replace("\n", " ");

    private static string Normalize(string path) => path.Replace('\\', '/');
}
