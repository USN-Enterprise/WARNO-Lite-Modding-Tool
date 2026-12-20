using WarnoLiteModdingTool.Core.Ndf;

namespace WarnoLiteModdingTool.Core.Units;

public sealed record SystemUnit(NdfObjectInfo Source, UnitSystems Systems)
{
    public string Name => Source.Name;
}

public sealed class UnitSystemIndex
{
    public IReadOnlyList<SystemUnit> Units { get; }
    public IReadOnlyList<SystemUnit> Carriers { get; }
    public IReadOnlyList<SystemUnit> Passengers { get; }
    public IReadOnlyList<SystemUnit> Commanders { get; }
    private readonly Dictionary<string,HashSet<string>> _decks = new(StringComparer.Ordinal);
    private readonly Dictionary<string,HashSet<string>> _assignments = new(StringComparer.Ordinal);
    private readonly Dictionary<string,HashSet<string>> _filters = new(StringComparer.Ordinal);

    public UnitSystemIndex(UnitProjectGraph graph)
    {
        var units = new List<SystemUnit>();
        foreach (var obj in graph.Objects)
        {
            if (obj.TypeName is not ("TEntityDescriptor" or "TCapaciteDescriptor") && !obj.TypeName.Contains("Deck") &&
                !obj.TypeName.Contains("Division") && !obj.TypeName.Contains("Pack")) continue;
            var doc = graph.Document(obj);
            if (obj.TypeName == "TEntityDescriptor")
            {
                var systems = new UnitSystems(doc);
                if (systems.HasTags) units.Add(new(obj,systems));
                continue;
            }
            if (obj.TypeName == "TCapaciteDescriptor" && doc.FindConstructors(obj.TypeName) is [var ability])
            {
                // FindAssignmentsAnywhere stops at the first token, which is just '[' for a list.
                foreach (var key in new[]{"AllowedTargetTags","ForbiddenTargetTags"})
                foreach (var list in doc.FindDirectAssignments(ability,key).Where(s => doc.Raw(s).StartsWith('[')))
                foreach (var entry in doc.ReadArrayElements(list))
                    if (entry.StartTokenIndex == entry.EndTokenIndex && doc.Raw(entry)[0] is '"' or '\'')
                        Index(_filters,NdfSyntaxDocument.Unquote(doc.Raw(entry)),obj.Name + " · " + key);
            }
            if (obj.TypeName == "TDeckDivisionRule")
            foreach (var rule in doc.FindConstructors("TDeckUniteRule"))
            {
                if (doc.FindDirectAssignments(rule,"UnitDescriptor") is not [var passenger] ||
                    doc.FindDirectAssignments(rule,"AvailableTransportList") is not [var transports] ||
                    !doc.Raw(transports).StartsWith('[')) continue;
                var name = NdfSyntaxDocument.Leaf(doc.Raw(passenger));
                foreach (var entry in doc.ReadArrayElements(transports))
                {
                    var carrier = NdfSyntaxDocument.Leaf(doc.Raw(entry));
                    Index(_assignments,carrier+"|"+name,obj.Name);
                }
            }
            if (obj.TypeName.Contains("Deck") || obj.TypeName.Contains("Division") || obj.TypeName.Contains("Pack"))
                foreach (var token in doc.Tokens)
                {
                    var key = NdfSyntaxDocument.Leaf(token.Text);
                    if (key.StartsWith("Descriptor_Unit_",StringComparison.Ordinal)) Index(_decks,key,obj.Name);
                }
        }
        Units = units;
        Carriers = units.Where(u => u.Systems.Whitelist != null && u.Systems.Seats > 0).ToArray();
        Passengers = units.Where(u => u.Systems.Occupied > 0).ToArray();
        Commanders = units.Where(u => u.Systems.CommandComplete).ToArray();
    }

    private static void Index(Dictionary<string,HashSet<string>> index, string key, string value)
    {
        if (!index.TryGetValue(key,out var items)) index[key] = items = [];
        items.Add(value);
    }
    public string[] Decks(string unit) => _decks.GetValueOrDefault(unit)?.Order().ToArray() ?? [];
    public string[] Filters(IEnumerable<string> tags) => tags.SelectMany(t => _filters.GetValueOrDefault(t) ?? []).Distinct().Order().ToArray();
    public string[] AffectedRules(string unit, bool carrier, IEnumerable<string> changed) =>
        changed.SelectMany(other => _assignments.GetValueOrDefault(carrier ? unit+"|"+other : other+"|"+unit) ?? [])
            .Distinct().Order().ToArray();

    public string[] Matches(string name, bool carrier, IEnumerable<string> tags, int seats)
    {
        var keys = tags.ToHashSet(StringComparer.Ordinal);
        return (carrier ? Passengers : Carriers).Where(u => u.Name != name && (carrier
            ? u.Systems.Occupied <= seats && keys.Overlaps(u.Systems.Tags)
            : u.Systems.Seats >= seats && seats > 0 && keys.Overlaps(u.Systems.Whitelist!)))
            .Select(u => u.Name).Order().ToArray();
    }
}
