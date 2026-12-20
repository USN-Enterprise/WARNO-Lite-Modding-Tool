using System.Globalization;
using WarnoLiteModdingTool.Core.Ndf;

namespace WarnoLiteModdingTool.Core.Units;

public sealed record ReconBand(string Key, int Min, int? Max)
{
    public bool Contains(double value) => value >= Min && (Max == null || value < Max);
    public override string ToString() => $"{Key}  [{Min}, {Max?.ToString() ?? "∞"})";
}

public sealed record ReconScale(string File, ReconBand[] Bands)
{
    public string? Match(string? raw) => CapabilityFields.Number(raw, out var value)
        ? Bands.SingleOrDefault(b => b.Contains(value))?.Key : null;
}

public sealed record ReconRules(ReconScale? Ground, ReconScale? Air, ReconScale? GroundArmory, ReconScale? AirArmory)
{
    public static ReconRules Read(UnitProjectGraph graph)
    {
        var ui = graph.Files.Values.Where(f => f.Text.Contains("UnitMatchersForTFS", StringComparison.Ordinal) &&
            f.Syntax.FindAssignmentsAnywhere("UnitMatchersForTFS").Count != 0).ToArray();
        var tables = graph.Files.Values.Where(f => f.Text.Contains("PaliersDOptique", StringComparison.Ordinal)).ToArray();
        return new(Markers(ui, "Ground"), Markers(ui, "Aerial"),
            Armory(tables, "PaliersDOptiqueGRU"), Armory(tables, "PaliersDOptiqueDAltitudeGRU"));
    }

    // Recognise the actual comparisons and tag guards. Argument names alone cannot establish the rule.
    private static bool StandardTemplate(NdfSyntaxDocument doc)
    {
        var tokens = doc.Tokens;
        var starts = Enumerable.Range(0, Math.Max(0,tokens.Count - 1))
            .Where(i => tokens[i].Text == "template" && tokens[i+1].Text == "RecoUnitMatcherTemplate").ToArray();
        if (starts is not [var start]) return false;
        var bodies = doc.FindConstructors("TAnyUnitMatchers", start, tokens.Count - 1);
        if (bodies.Count == 0) return false;
        string Compact(int first, int end) => string.Concat(tokens.Skip(first).Take(end-first+1)
            .Select(t => t.Text)).Replace("'", "\"").Replace("True","true");
        var body = bodies[0];
        if (Compact(start, body.TypeTokenIndex - 1) != "templateRecoUnitMatcherTemplate[HasMaxVision:bool=true," +
            "MinGroundVisionValue:int=0,MaxGroundVisionValue:int=0,MinAerialVisionValue:int=0,MaxAerialVisionValue:int=0,]is") return false;
        static string Branch(string tag, string axis, string name)
        {
            string Test(string op, string limit) => "TOpticalStrengthUnitMatcher(OpticalStrengthType=EOpticalStrength/" +
                axis + "Operator=ComparisonOperator_" + op + "OpticalValue=<" + limit + name + "VisionValue>)";
            return "TAllUnitMatchers(Matchers=[TTagsMatcher(Tags=[\"" + tag + "\"])," + Test("MoreOrEqual","Min") +
                ",]+(<HasMaxVision>?[" + Test("StrictlyLess","Max") + ",]:[])),";
        }
        var expected = "TAnyUnitMatchers(Matchers=[" + Branch("Reco","Standard","Ground") +
            Branch("Avion_Reco","HighAltitude","Aerial") + "])";
        return Compact(body.TypeTokenIndex,body.CloseTokenIndex).Replace(",]","]") == expected.Replace(",]","]");
    }

    private static int? Threshold(string? raw) =>
        int.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out int result) ? result : null;

    private static ReconScale? Markers(UnitProjectGraph.Source[] sources, string axis)
    {
        if (sources is not [var file] || file.HasScanErrors) return null;
        var doc = file.Syntax;
        if (!StandardTemplate(doc) || doc.FindConstructors("TUICommonUnitNameResources") is not [var root] ||
            doc.FindDirectAssignments(root,"UnitMatchersForTFS") is not [var array] ||
            doc.Tokens[array.StartTokenIndex].Text != "[" || doc.Tokens[array.EndTokenIndex].Text != "]") return null;
        var bands = new List<ReconBand>();
        foreach (var entry in doc.ReadMapEntries(array))
        {
            string key = NdfSyntaxDocument.Unquote(doc.Raw(entry.Key));
            if (!key.StartsWith("#RECO", StringComparison.Ordinal)) continue;
            if (doc.FindConstructors("RecoUnitMatcherTemplate", entry.Value) is not [var call] ||
                call.TypeTokenIndex != entry.Value.StartTokenIndex || call.CloseTokenIndex != entry.Value.EndTokenIndex) return null;
            string? Arg(string name) => doc.FindDirectAssignments(call,name) is [var value] ? doc.Raw(value) : null;
            if (Threshold(Arg("Min"+axis+"VisionValue")) is not int min) return null;
            var hasMax = doc.FindDirectAssignments(call,"HasMaxVision");
            int? max = null;
            if (hasMax.Count == 0 || Arg("HasMaxVision") is "True" or "true")
            {
                max = Threshold(Arg("Max"+axis+"VisionValue"));
                if (max == null || max <= min) return null;
            }
            else if (Arg("HasMaxVision") is not ("False" or "false")) return null;
            bands.Add(new(key,min,max));
        }
        var sorted = bands.OrderBy(b => b.Min).ToArray();
        if (!sorted.Select(b => b.Key).SequenceEqual(["#RECO1","#RECO2","#RECO3"]) ||
            sorted[0].Max != sorted[1].Min || sorted[1].Max != sorted[2].Min || sorted[2].Max != null) return null;
        return new(file.Path,sorted);
    }

    private static ReconScale? Armory(UnitProjectGraph.Source[] sources, string field)
    {
        if (sources.Where(f => f.Syntax.FindAssignmentsAnywhere(field).Count != 0).ToArray() is not [var file] ||
            file.HasScanErrors) return null;
        var doc = file.Syntax;
        var matches = new[] { "TWargameTunableConstante", "TWargameArmoryTunableConstante" }
            .SelectMany(type => doc.FindConstructors(type)).SelectMany(c => doc.FindDirectAssignments(c,field)).ToArray();
        if (matches is not [var map] || doc.Tokens[map.StartTokenIndex].Text != "MAP" ||
            doc.Tokens[map.EndTokenIndex].Text != "]") return null;
        var bands = new List<ReconBand>();
        foreach (var item in doc.ReadMapEntries(map))
        {
            var raw = doc.Raw(item.Value);
            if (Threshold(doc.Raw(item.Key)) is not int min || item.Value.StartTokenIndex != item.Value.EndTokenIndex ||
                raw[0] is not ('\'' or '"') || bands.Count > 0 && min <= bands[^1].Min) return null;
            if (bands.Count > 0) bands[^1] = bands[^1] with { Max = min };
            bands.Add(new(NdfSyntaxDocument.Unquote(raw), min, null));
        }
        return bands.Count > 0 && bands.Count == doc.ReadArrayElements(map).Count ? new(file.Path,bands.ToArray()) : null;
    }
}
