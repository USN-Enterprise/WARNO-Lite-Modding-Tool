using System.Runtime.CompilerServices;
using WarnoLiteModdingTool.Core.Ndf;

namespace WarnoLiteModdingTool.Core.Units;

// Cached only for the lifetime of one immutable project graph.
public sealed partial class CapabilityCatalog
{
    private static readonly ConditionalWeakTable<UnitProjectGraph, CapabilityCatalog> Cache = new();
    public static CapabilityCatalog For(UnitProjectGraph graph) => Cache.GetValue(graph, g => new(g));
    public Dictionary<string, HashSet<string>> Declarations { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, HashSet<string>> Icons { get; } = new(StringComparer.Ordinal);
    public HashSet<string> Roles { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, HashSet<string>> Uses { get; } = new(StringComparer.Ordinal);
    public List<string> Tandem { get; } = [];
    public static string Identity(NdfObjectInfo obj) => obj.RelativeSourceFile + "|" + obj.Name;

    public HashSet<string> TransportTags { get; } = new(StringComparer.Ordinal);
    private readonly Lazy<UnitSystemIndex> _systems;
    public UnitSystemIndex Systems => _systems.Value;

    private CapabilityCatalog(UnitProjectGraph graph)
    {
        _systems = new(() => new UnitSystemIndex(graph));
        static void Record(Dictionary<string, HashSet<string>> index, string key, string value)
        {
            if (!index.TryGetValue(key, out var entries)) index[key] = entries = new(StringComparer.Ordinal);
            entries.Add(value);
        }
        foreach (var file in graph.Files.Values)
        {
            var doc = file.Syntax;
            if (file.Text.Contains("TUnitSpecialtiesContainer", StringComparison.Ordinal))
            foreach (var container in doc.FindConstructors("TUnitSpecialtiesContainer"))
            foreach (var map in doc.FindDirectAssignments(container, "Descriptors"))
            foreach (var entry in doc.ReadMapEntries(map))
            {
                if (doc.FindConstructors("TUnitSpecialtyDescriptor", entry.Value).Count != 1) continue;
                var key = NdfSyntaxDocument.Unquote(doc.Raw(entry.Key));
                Record(Declarations, key, file.Path + " · " + doc.Raw(entry.Value).Trim());
            }
            if (file.Text.Contains("TandemModifier", StringComparison.Ordinal))
            foreach (var field in new[] { "TandemModifierValue", "TandemModifierType" })
            foreach (var span in doc.FindAssignmentsAnywhere(field))
                Tandem.Add(field + " = " + doc.Raw(span) + " · " + file.Path);

            foreach (var obj in file.Objects.Where(o => o.TypeName == "TEntityDescriptor"))
            {
                var unit = file.Document(obj);
                IEnumerable<string> Values(string type, string field, bool list)
                {
                    foreach (var module in unit.FindConstructors(type))
                    foreach (var span in unit.FindDirectAssignments(module, field))
                    {
                        if (!list) yield return unit.Raw(span);
                        else if (unit.Tokens[span.StartTokenIndex].Text == "[")
                            foreach (var element in unit.ReadArrayElements(span)) yield return unit.Raw(element);
                    }
                }
                foreach (var raw in Values("TUnitUIModuleDescriptor", "SpecialtiesList", true))
                    if (raw.Length >= 2 && raw[0] is '\'' or '"') Record(Icons, NdfSyntaxDocument.Unquote(raw), obj.Name);
                foreach (var raw in Values(UnitSystems.Transport,"TransportableTagSet",true))
                    if (raw.Length >= 2 && raw[0] is '\'' or '"') TransportTags.Add(NdfSyntaxDocument.Unquote(raw));
                foreach (var shift in Values("TDeploymentShiftModuleDescriptor", "DeploymentShiftGRU", false))
                    if (CapabilityFields.Number(shift, out _)) Record(Shifts, shift, obj.Name);
                foreach (var order in Values("TOrderConfigModuleDescriptor", "ValidOrders", false)
                    .Concat(Values("TOrderableModuleDescriptor", "UnlockableOrders", false)))
                    Record(OrderUsers, order, obj.Name);
                foreach (var key in new[] { "UnitRole", "PriceCategory" })
                foreach (var raw in Values("TUnitUIModuleDescriptor", key, false))
                    Roles.Add(NdfSyntaxDocument.Unquote(raw));
                foreach (var raw in Values("TCapaciteModuleDescriptor", "DefaultSkillList", true)
                    .Concat(Values("TLandMovementModuleDescriptor", "TerrainSpeedFactors", false)))
                    if (graph.Resolve(file.Path, raw) is {} target) Record(Uses, Identity(target), obj.Name);
            }
        }
        IndexOrders(graph);
        DistanceScale = ReadScale(graph);
    }
}
