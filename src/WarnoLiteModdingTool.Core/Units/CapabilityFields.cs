using System.Security.Cryptography;
using System.Text;
using WarnoLiteModdingTool.Core.Drafts;
using WarnoLiteModdingTool.Core.Ndf;
using WarnoLiteModdingTool.Core.Transactions;

namespace WarnoLiteModdingTool.Core.Units;

public sealed record TerrainBinding(string Reference, string File, string Name, string Digest);
public sealed record TerrainChange(TerrainBinding Before, TerrainBinding After);
public sealed record EraChange(string Before, string After);
public sealed record TerrainOption(TerrainBinding Binding, string Factors, bool Empty)
{
    public string Label => Binding.Reference + "  ·  " + Binding.File;
}

// Only direct, unit-local fields are writable. The referenced tables remain shared.
public sealed partial class CapabilityFields
{
    public const string TableType = "TRTTIGameplayTerrainSpeedFactors";
    public const string Mountain = "MountaineerTerrainSpeedFactors";
    public const string Infantry = "InfantryTerrainSpeedFactors";
    private const string Damage = "TDamageModuleDescriptor";
    private const string Land = "TLandMovementModuleDescriptor";
    private readonly NdfSyntaxDocument _doc;
    private readonly NdfValueSpan? _era, _terrain;
    public string? Era => _era is null ? null : _doc.Raw(_era);
    public string? Terrain => _terrain is null ? null : _doc.Raw(_terrain);
    public bool IsInfantry { get; }
    public bool IsArmored { get; }

    public CapabilityFields(string body)
    {
        _doc = new(body);
        var units = _doc.FindConstructors("TEntityDescriptor");
        if (units.Count != 1 || Direct(_doc, units[0], "ModulesDescriptors") is not {} array ||
            _doc.Tokens[array.StartTokenIndex].Text != "[") return;
        var elements = _doc.ReadArrayElements(array);
        NdfConstructorSpan? Module(string type)
        {
            var all = _doc.FindConstructors(type);
            return all.Count == 1 && elements.Any(e => Exact(e, all[0])) ? all[0] : null;
        }
        ReadSpecialFields(Module);
        if (Module(IdentificationModule) is {} scanner)
        {
            _probability = Direct(_doc, scanner, "IdentifyBaseProbability");
            _interval = Direct(_doc, scanner, "TimeBetweenEachIdentifyRoll");
        }
        if (Module(Damage) is {} damage && Direct(_doc, damage, "BlindageProperties") is {} prop &&
            _doc.FindConstructors("TBlindageProperties", prop) is [var armor] && Exact(prop, armor))
        {
            if (Direct(_doc, armor, "ExplosiveReactiveArmor") is {} era &&
                _doc.Raw(era) is "True" or "False" or "true" or "false") _era = era;
            IsArmored = Direct(_doc, armor, "ResistanceFront") is {} front &&
                _doc.FindNamedArgument(front,"Family") is {} family &&
                NdfSyntaxDocument.Leaf(_doc.Raw(family)) == "ResistanceFamily_blindage";
        }
        if (Module(Land) is {} land)
        {
            if (Direct(_doc, land, "TerrainSpeedFactors") is {} table && table.StartTokenIndex == table.EndTokenIndex)
                _terrain = table;
            IsInfantry = Direct(_doc, land, "UnitMovingType") is {} moving &&
                NdfSyntaxDocument.Leaf(_doc.Raw(moving)) == "Infantry" &&
                Module("TGenericMovementModuleDescriptor") is {} movement &&
                Direct(_doc, movement, "PathfindType") is {} path && NdfSyntaxDocument.Leaf(_doc.Raw(path)) == "Infantry";
        }
    }

    private static bool Exact(NdfValueSpan s, NdfConstructorSpan c) =>
        s.StartTokenIndex == c.TypeTokenIndex && s.EndTokenIndex == c.CloseTokenIndex;
    private static NdfValueSpan? Direct(NdfSyntaxDocument doc, NdfConstructorSpan obj, string field) =>
        doc.FindDirectAssignments(obj, field) is [var value] ? value : null;

    public static TerrainOption? Table(UnitProjectGraph graph, string file, string reference)
    {
        var obj = graph.Resolve(file, reference);
        if (obj?.TypeName != TableType || graph.FileOf(obj).HasScanErrors) return null;
        var doc = graph.Document(obj);
        if (doc.FindConstructors(TableType) is not [var table] ||
            Direct(doc, table, "SpeedFactorPerTerrainType") is not {} value ||
            doc.Tokens[value.StartTokenIndex].Text != "MAP" ||
            doc.Tokens[value.StartTokenIndex + 1].Text != "[" || doc.Tokens[value.EndTokenIndex].Text != "]") return null;
        var digest = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(graph.Body(obj))));
        return new(new(reference, obj.RelativeSourceFile, obj.Name, digest), doc.Raw(value),
            value.EndTokenIndex == value.StartTokenIndex + 2);
    }

    public static IEnumerable<TerrainOption> Tables(UnitProjectGraph graph, string file)
    {
        foreach (var obj in graph.Objects.Where(o => o.TypeName == TableType))
        {
            string reference;
            try { reference = graph.ReferenceTo(file, obj); }
            catch (InvalidOperationException) { continue; }
            if (UnitProjectGraph.Same(graph.Resolve(file, reference), obj) && Table(graph, file, reference) is {} table)
                yield return table;
        }
    }

    public static void ValidateDependencies(UnitProjectGraph graph, string file, string body, UnitCapabilityState state)
    {
        if (state.HasSystems) UnitSystems.ValidateDependencies(graph, file, body, state);
        ValidateSpecialDependencies(graph, file, body, state);
        if (state.Optics != null) UnitCapabilities.ValidateModuleScope(body, graph, file, UnitSystems.Scanner);
        if (state.HasIdentification) UnitCapabilities.ValidateModuleScope(body, graph, file, IdentificationModule);
        if (state.Version >= 5) ValidateReconTags(graph, file, body, state);
        if (state.Era is not null) UnitCapabilities.ValidateModuleScope(body, graph, file, Damage);
        if (state.Terrain is not {} change) return;
        UnitCapabilities.ValidateModuleScope(body, graph, file, Land);
        foreach (var binding in new[] { change.Before, change.After })
            if (binding is null || string.IsNullOrWhiteSpace(binding.Reference) ||
                Table(graph, file, binding.Reference)?.Binding != binding)
                throw new TransactionValidationException("地形速度表缺失、多义或已变化 / Terrain table missing, ambiguous or changed");
    }

    public static UnitProjectGraph? ValidateFinal(string root, IReadOnlyList<DraftOperation> operations, List<PlannedFileChange> files)
    {
        UnitProjectGraph? graph = null;
        foreach (var op in operations.Where(UnitCapabilities.RequiresV12))
        {
            var state = op.TargetKind == DraftTargetKind.UnitCreate
                ? UnitCreation.Read(op).Capabilities! : UnitCapabilities.Read(op);
            graph ??= new(root, files);
            var rename = operations.SingleOrDefault(x => x.TargetKind == DraftTargetKind.UnitRename && x.ObjectName == op.ObjectName);
            var name = rename?.TargetValue ?? op.ObjectName;
            var body = graph.Body(graph.RequireObject(op.RelativeSourceFile, name));
            ValidateDependencies(graph, op.RelativeSourceFile, state.HasSystems ? op.BaselineRaw : body, state);
            new CapabilityFields(body).Check(state, true);
            if (state.HasSystems) new UnitSystems(body).ValidateResult(graph, op.RelativeSourceFile, state);
            var actual = UnitCapabilities.Baseline(body, state);
            var before = UnitCapabilities.Baseline(op.BaselineRaw, state);
            void Verify(string[] initial, string[] desired, string[] result)
            {
                if (desired.Except(initial).Except(result).Any() || initial.Except(desired).Intersect(result).Any())
                    throw new TransactionValidationException("特性组合校验失败 / Capability mismatch: " + name);
            }
            Verify(before.Specialties, state.Specialties, actual.Specialties);
            Verify(before.Skills, state.Skills, actual.Skills);
            Verify(before.Tags, state.Tags, actual.Tags);
            if (state.Version >= 5 && ReconTagsChanged(before.Tags, state.Tags))
            {
                UnitCapabilities.ValidateModuleScope(body, graph, op.RelativeSourceFile, "TTagsModuleDescriptor");
                VerifyReconPlatform(new UnitSystems(body), before.Tags, state.Tags);
            }
        }
        return graph;
    }

    public void Check(UnitCapabilityState state, bool final) => Check(state, final, null);

    private void Check(UnitCapabilityState state, bool final, List<TextReplacement>? edits)
    {
        CheckSpecial(state, final);
        CheckIdentification(state, final, edits);
        if (state.Optics != null) new UnitSystems(_doc).CheckOptics(state, final, edits);
        if (state.Era is {} e && (Era is null || Era != (final ? e.After : e.Before) ||
            e.After is not ("True" or "False" or "true" or "false")))
            throw new TransactionValidationException("反应装甲字段无效或已变化 / ERA field invalid or changed");
        if (state.Terrain is {} t && (Terrain is null || t.Before is null || t.After is null ||
            Terrain != (final ? t.After.Reference : t.Before.Reference)))
            throw new TransactionValidationException("地形速度表引用无效或已变化 / Terrain reference invalid or changed");
    }

    public string Patch(string body, UnitCapabilityState state)
    {
        var edits = new List<TextReplacement>();
        Check(state, false, edits);
        void Replace(NdfValueSpan span, string value, string field)
        {
            if (string.IsNullOrWhiteSpace(value) || value.Any(ch => !char.IsLetterOrDigit(ch) && ch is not ('_' or '/' or '$' or '~')))
                throw new TransactionValidationException("无效引用 / Invalid reference");
            edits.Add(new(_doc.StartOffset(span), _doc.Length(span), _doc.Raw(span), value, field));
        }
        if (state.Era is {} era) Replace(_era!, era.After, "ExplosiveReactiveArmor");
        if (state.Terrain is {} terrain) Replace(_terrain!, terrain.After.Reference, "TerrainSpeedFactors");
        if (state.Movement is {} move)
        {
            Replace(_path!, move.After.Path, "PathfindType");
            Replace(_moving!, move.After.Type, "UnitMovingType");
        }
        if (state.Experience is {} xp) Replace(_xp!, xp.After, "experience.type");
        if (state.Deployment is {} shift)
        {
            if (_shift == null) edits.Add(InsertShift(_doc, body, body.Contains("\r\n") ? "\r\n" : "\n", shift.After, "deployment.shift"));
            else edits.Add(new(_doc.StartOffset(_shift), _doc.Length(_shift), _doc.Raw(_shift), shift.After, "deployment.shift"));
        }
        return UnitProjectGraph.Patch(body, edits);
    }
}
