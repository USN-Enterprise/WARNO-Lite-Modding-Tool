using WarnoLiteModdingTool.Core.Indexing;
using WarnoLiteModdingTool.Core.Localisation;
using WarnoLiteModdingTool.Core.Ndf;
using WarnoLiteModdingTool.Core.Projects;

namespace WarnoLiteModdingTool.Core.Units;

public sealed class UnitProjectLoader(
    UnitCatalogBuilder? catalogBuilder = null,
    UnitLocalisationLoader? localisationLoader = null)
{
    private readonly UnitCatalogBuilder _catalogBuilder = catalogBuilder ?? new UnitCatalogBuilder();
    private readonly UnitLocalisationLoader _localisationLoader = localisationLoader ?? new UnitLocalisationLoader();
    private readonly NdfFieldLocator _locator = new();

    // Operations on independent rules or shared motion need no unit field rows.
    internal UnitWorkspaceData LoadWithoutUnitFields(ModProjectContext context, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        return new([], new(new Dictionary<string, IReadOnlyList<string>>(), new Dictionary<string, IReadOnlyList<string>>(), new Dictionary<string, IReadOnlyList<string>>()),
            _localisationLoader.Load(context), DamageResistanceCatalog.Load(context), [])
            { Rules = ProjectReadScope.Memo("rules", () => Rules.RuleWorkspace.Load(context.Layout.RootPath)).NewSession() };
    }

    // Capability-only transactions resolve their cross-unit dependencies on the full
    // project graph. Only selected units need editable field rows for the draft resolver.
    internal UnitWorkspaceData LoadCapabilityTargets(ModProjectContext context, ProjectIndexResult index, CancellationToken token)
    {
        var objects = index.Objects.Where(o => o.ModuleKey == "units").ToArray();
        var sources = objects.Select(o => o.SourceFile).Distinct(StringComparer.OrdinalIgnoreCase)
            .ToDictionary(path => path, ProjectReadScope.ReadAllText, StringComparer.OrdinalIgnoreCase);
        var units = _catalogBuilder.Build(objects, sources, token, applyChoices: false);
        return new(units, new(new Dictionary<string, IReadOnlyList<string>>(), new Dictionary<string, IReadOnlyList<string>>(),
            new Dictionary<string, IReadOnlyList<string>>()), _localisationLoader.Load(context), DamageResistanceCatalog.Load(context), []);
    }

    public Task<UnitWorkspaceData> LoadAsync(
        ModProjectContext context,
        ProjectIndexResult index,
        CancellationToken cancellationToken = default,
        ProjectLoadCache? cache = null, bool referencesOnly = false) =>
        Task.Run(() => Load(context, index, cancellationToken, referencesOnly ? null : cache, referencesOnly), cancellationToken);

    private UnitWorkspaceData Load(
        ModProjectContext context,
        ProjectIndexResult index,
        CancellationToken cancellationToken, ProjectLoadCache? cache, bool referencesOnly)
    {
        var diagnostics = new List<string>();
        var sources = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var path in index.Objects.Select(item => item.SourceFile).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                sources[path] = WarnoLiteModdingTool.Core.Projects.ProjectReadScope.ReadAllText(path);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                diagnostics.Add($"无法读取 {Path.GetRelativePath(context.Layout.RootPath, path)}：{exception.Message}");
            }
        }

        var unitObjects = index.Objects.Where(item => item.ModuleKey == "units").ToArray();
        var restored = cache?.RestoreUnits(sources) ?? [];
        foreach (var unit in restored)
        {
            UnitCatalogBuilder.Remember(unit);
            _ = ProjectReadScope.ObjectValue("unit-links:" + unit.Source.SourceFile + ":" + unit.Name, unit.SourceSnapshot!,
                unit.Source.CharacterOffset, unit.Source.CharacterLength, () => new UnitLinks(unit.Weapons, unit.PresentationReferences));
        }
        var restoredBySource = restored.ToDictionary(u => (u.Source.SourceFile, u.Source.CharacterOffset));
        // Extract references while the field reader still owns the syntax tree.
        // Keep only the compact result. Reused fields can still fall back to the link projection.
        var freshLinks = new Dictionary<NdfObjectInfo, UnitLinks>();
        var rebuilt = _catalogBuilder.BuildCore(unitObjects.Where(o => !restoredBySource.ContainsKey((o.SourceFile, o.CharacterOffset))).ToArray(),
            sources, cancellationToken, false, referencesOnly, (obj, doc) => freshLinks[obj] = ReadLinks(doc));
        foreach (var unit in rebuilt) restoredBySource.Add((unit.Source.SourceFile, unit.Source.CharacterOffset), unit);
        var units = unitObjects.Where(o => restoredBySource.ContainsKey((o.SourceFile, o.CharacterOffset))).Select(o => restoredBySource[(o.SourceFile, o.CharacterOffset)]).ToArray();
        var damageResistance = ProjectReadScope.Memo("damage-resistance", () => DamageResistanceCatalog.Load(context));
        diagnostics.AddRange(damageResistance.Diagnostics);
        var localisation = _localisationLoader.Load(context);
        diagnostics.AddRange(localisation.Diagnostics);
        ReadNames(units, sources, localisation);
        if (!referencesOnly)
        {
            UnitCatalogBuilder.ApplyChoices(units, damageResistance);
            ProjectReadScope.Memo("experience-catalog", () => ExperienceCatalog.Load(context.Layout.RootPath)).Apply(units);
        }

        if (restored.Length == units.Length && cache?.RelationshipsUnchanged == true && units.Select(u => u.Name).Distinct(StringComparer.Ordinal).Count() == units.Length)
        {
            if (diagnostics.Count == 0) cache.SetUnits(units);
            return new UnitWorkspaceData(units, new UnitReferenceIndex(
                units.ToDictionary(u => u.Name, u => u.Weapons, StringComparer.Ordinal),
                units.ToDictionary(u => u.Name, u => u.Ammunition, StringComparer.Ordinal),
                units.ToDictionary(u => u.Name, u => u.Divisions, StringComparer.Ordinal)),
                localisation, damageResistance, diagnostics) { Rules = ProjectReadScope.Memo("rules", () => Rules.RuleWorkspace.Load(context.Layout.RootPath)).NewSession() };
        }

        var weaponAmmo = BuildWeaponAmmo(index, sources, cancellationToken);
        var unitWeapons = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        var unitAmmo = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        foreach (var unit in units)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!sources.TryGetValue(unit.Source.SourceFile, out var source))
            {
                continue;
            }

            var links = ProjectReadScope.ObjectValue("unit-links:" + unit.Source.SourceFile + ":" + unit.Name, source,
                unit.Source.CharacterOffset, unit.Source.CharacterLength, () =>
                    freshLinks.TryGetValue(unit.Source, out var fresh) ? fresh :
                    ReadLinks(new NdfSyntaxDocument(source, unit.Source.CharacterOffset, unit.Source.CharacterLength)));
            var weapons = links.Weapons;
            unit.PresentationReferences = links.Presentation;
            var ammo = weapons
                .SelectMany(weapon => weaponAmmo.TryGetValue(weapon, out var values) ? values : [])
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal)
                .ToArray();
            unit.Weapons = weapons;
            unit.Ammunition = ammo;
            unitWeapons[unit.Name] = weapons;
            unitAmmo[unit.Name] = ammo;
        }

        var divisions = BuildDivisionUnits(index, sources, cancellationToken);
        var unitDivisions = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        foreach (var unit in units)
        {
            var matching = divisions
                .Where(pair => pair.Value.Contains(unit.Name, StringComparer.Ordinal))
                .Select(pair => pair.Key)
                .Order(StringComparer.CurrentCultureIgnoreCase)
                .ToArray();
            unit.Divisions = matching;
            unitDivisions[unit.Name] = matching;
        }

        if (diagnostics.Count == 0) cache?.SetUnits(units);
        return new UnitWorkspaceData(
            units,
            new UnitReferenceIndex(unitWeapons, unitAmmo, unitDivisions),
            localisation,
            damageResistance,
            diagnostics) { Rules = ProjectReadScope.Memo("rules", () => Rules.RuleWorkspace.Load(context.Layout.RootPath)).NewSession() };
    }

    private void ReadNames(
        IEnumerable<UnitRecord> units,
        IReadOnlyDictionary<string, string> sources,
        UnitLocalisationCatalog localisation)
    {
        var unitArray = units.ToArray();
        var tokens = new List<string>();
        var uniqueNameFields = new Dictionary<string, bool>(StringComparer.Ordinal);
        foreach (var unit in unitArray)
        {
            if (!sources.TryGetValue(unit.Source.SourceFile, out var source))
            {
                continue;
            }

            if (unit.HasUniqueNameField is null)
            {
                var document = new NdfSyntaxDocument(source, unit.Source.CharacterOffset, unit.Source.CharacterLength);
                var match = _locator.Locate(document, new NdfFieldSelector("TUnitUIModuleDescriptor", "NameToken"));
                unit.HasUniqueNameField = match.Values.Count == 1;
                if (match.Values.Count == 1) unit.NameToken = NdfSyntaxDocument.Unquote(document.Raw(match.Values[0]));
            }
            uniqueNameFields[unit.Name] = unit.HasUniqueNameField == true;
            if (!string.IsNullOrWhiteSpace(unit.NameToken)) tokens.Add(unit.NameToken);

            if (localisation.TryResolve(unit.NameToken, out var localised))
            {
                unit.DisplayName = localised;
                unit.NameSource = "UNITS.csv";
            }
            else
            {
                unit.DisplayName = unit.Source.DisplayName;
                unit.NameSource = localisation.IsTokenAmbiguous(unit.NameToken)
                    ? "token 重复，使用内部名称"
                    : "内部描述符";
            }

            unit.UnitsCsvRelativePath = localisation.UniqueUnitsCsvPath is null
                ? null
                : Path.GetRelativePath(localisation.ProjectRoot, localisation.UniqueUnitsCsvPath);
        }

        localisation.AddKnownTokens(tokens);
        var tokenCounts = unitArray
            .Where(unit => !string.IsNullOrWhiteSpace(unit.NameToken))
            .GroupBy(unit => unit.NameToken!, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);
        foreach (var unit in unitArray)
        {
            var ndfTokenDuplicate = unit.NameToken is not null &&
                tokenCounts.TryGetValue(unit.NameToken, out var count) && count > 1;
            unit.NameTokenRequiresReplacement = unit.NameToken?.Length != 10 || ndfTokenDuplicate;
            unit.CanEditName = localisation.UniqueUnitsCsvPath is not null &&
                uniqueNameFields.GetValueOrDefault(unit.Name) &&
                !localisation.IsTokenAmbiguous(unit.NameToken);
            unit.NameEditReason = unit.CanEditName
                ? string.Empty
                : localisation.UniqueUnitsCsvPath is null
                    ? "没有唯一可解析的 UNITS.csv 目标"
                    : localisation.IsTokenAmbiguous(unit.NameToken)
                        ? "NameToken 在 UNITS.csv 中重复"
                        : ndfTokenDuplicate
                            ? "NameToken 被多个 Unit 共用"
                            : "NameToken 字段缺失或多义";
        }
    }

    private static UnitLinks ReadLinks(NdfSyntaxDocument document) =>
        new(document.FindReferenceLeaves("WeaponDescriptor_"), document.FindReferenceLeaves(string.Empty)
            .Where(item => item.Contains("MissileCarriage", StringComparison.OrdinalIgnoreCase) ||
                           item.Contains("Depiction", StringComparison.OrdinalIgnoreCase) ||
                           item.StartsWith("Modele_", StringComparison.Ordinal) ||
                           item.StartsWith("Texture_Button", StringComparison.Ordinal))
            .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray());

    private sealed record UnitLinks(IReadOnlyList<string> Weapons, IReadOnlyList<string> Presentation);

    private static IReadOnlyDictionary<string, IReadOnlyList<string>> BuildWeaponAmmo(
        ProjectIndexResult index,
        IReadOnlyDictionary<string, string> sources,
        CancellationToken cancellationToken)
    {
        var result = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        foreach (var weapon in index.Objects.Where(item => item.ModuleKey == "weapons"))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (sources.TryGetValue(weapon.SourceFile, out var source))
            {
                result[weapon.Name] = ProjectReadScope.ObjectValue("weapon-ammo:" + weapon.SourceFile + ":" + weapon.Name,
                    source, weapon.CharacterOffset, weapon.CharacterLength, () => new NdfSyntaxDocument(source, weapon.CharacterOffset, weapon.CharacterLength).FindReferenceLeaves("Ammo_").ToArray());
            }
        }

        return result;
    }

    private static IReadOnlyDictionary<string, IReadOnlyList<string>> BuildDivisionUnits(
        ProjectIndexResult index,
        IReadOnlyDictionary<string, string> sources,
        CancellationToken cancellationToken)
    {
        var result = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        foreach (var division in index.Objects.Where(item =>
                     item.ModuleKey == "divisions" && item.TypeName.Contains("DivisionRule", StringComparison.Ordinal)))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (sources.TryGetValue(division.SourceFile, out var source))
            {
                result[division.DisplayName] = ProjectReadScope.ObjectValue("division-units:" + division.SourceFile + ":" + division.Name,
                    source, division.CharacterOffset, division.CharacterLength, () => new NdfSyntaxDocument(source, division.CharacterOffset, division.CharacterLength).FindReferenceLeaves("Descriptor_Unit_").ToArray());
            }
        }

        return result;
    }
}
