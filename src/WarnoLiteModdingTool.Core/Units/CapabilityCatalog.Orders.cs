using WarnoLiteModdingTool.Core.Ndf;

namespace WarnoLiteModdingTool.Core.Units;

public sealed record CapabilityOrder(string? Reference, string? Source, bool? Allows, int Users);

public sealed partial class CapabilityCatalog
{
    public Dictionary<string, HashSet<string>> Shifts { get; } = new(StringComparer.Ordinal);
    public double? DistanceScale { get; }
    private Dictionary<string, HashSet<string>> OrderUsers { get; } = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string[]> _commands = new(StringComparer.Ordinal);
    public string[]? Commands(string? reference) => Order(reference).Allows == null ? null : _commands.GetValueOrDefault(reference!);
    private readonly Dictionary<string, (string File, bool? Allows)> _orders = new(StringComparer.Ordinal);

    // Plain named arrays are not constructor objects. Index once, without resolving
    // arbitrary qualified paths by their last component.
    private void IndexOrders(UnitProjectGraph graph)
    {
        var sought = OrderUsers.Keys.Where(k => k.StartsWith("~/") && !k[2..].Contains('/'))
            .Select(k => k[2..]).ToHashSet(StringComparer.Ordinal);
        if (sought.Count == 0) return;
        foreach (var file in graph.Files.Values)
        {
            var doc = file.Syntax;
            var t = doc.Tokens;
            int depth = 0;
            for (int i = 0; i + 2 < t.Count; i++)
            {
                string name = t[i].Text;
                if (name is "(" or "[") depth++;
                if (name is ")" or "]") depth--;
                if (depth != 0 || t[i+1].Text != "is" || !sought.Contains(name) &&
                    !(t[i+2].Text == "[" && i+3 < t.Count && t[i+3].Text.StartsWith("EOrderType/"))) continue;
                bool? allows = null;
                if (t[i+2].Text == "[" && !file.HasScanErrors)
                {
                    var end = i + 3;
                    while (end < t.Count && t[end].Text != "]" && (t[end].Text == "," ||
                        t[end].Text.StartsWith("EOrderType/", StringComparison.Ordinal))) end++;
                    if (end < t.Count && t[end].Text == "]")
                    {
                        var orders = doc.ReadArrayElements(new(i+2, end)).Select(e => NdfSyntaxDocument.Leaf(doc.Raw(e))).ToArray();
                        _commands["~/" + name] = orders;
                        allows = orders.Contains("UseCapacite");
                    }
                }
                if (!_orders.TryAdd(name, (file.Path, allows))) _orders[name] = ("", null);
            }
        }
    }

    public CapabilityOrder Order(string? reference)
    {
        if (reference == null || !reference.StartsWith("~/") || !_orders.TryGetValue(reference[2..], out var item))
            return new(reference, null, null, 0);
        return new(reference, item.File, item.Allows, OrderUsers.GetValueOrDefault(reference)?.Count ?? 0);
    }

    private static double? ReadScale(UnitProjectGraph graph)
    {
        const string field = "LBUToGRUConversionFactor";
        var sources = graph.Files.Values.Where(f => f.Text.Contains("TInitialisationGameDistanceUnits"))
            .SelectMany(f => f.Syntax.FindConstructors("TInitialisationGameDistanceUnits").Select(c => (Doc:f.Syntax, Module:c))).ToArray();
        if (sources is not [var source] || source.Doc.FindDirectAssignments(source.Module, field) is not [var span]) return null;
        if (source.Doc.Raw(span) == "~/" + field)
        {
            if (source.Doc.FindNamedValues(field) is not [var value]) return null;
            span = value;
        }
        return CapabilityFields.Number(source.Doc.Raw(span), out var factor) && factor > 0 ? factor : null;
    }
}
