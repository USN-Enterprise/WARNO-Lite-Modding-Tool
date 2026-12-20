using WarnoLiteModdingTool.Core.Ndf;
using WarnoLiteModdingTool.Core.Transactions;

namespace WarnoLiteModdingTool.Core.Units;

public sealed partial class UnitSystems
{
    public const string Scanner = "TScannerConfigurationDescriptor";
    public const string Threat = "TDangerousnessModuleDescriptor";
    public const string AntiRadar = "recon.optics.antiRadar";
    public bool MissingThreat => Missing(Threat);
    public bool HasRadarEntry => _doc.Tokens.Any(t => t.Text == "EOpticalStrength/AntiRadar");
    public string? Dangerousness => Value(Threat, "Dangerousness") is {} raw &&
        int.TryParse(raw, System.Globalization.NumberStyles.AllowLeadingSign,
            System.Globalization.CultureInfo.InvariantCulture, out _) ? raw : null;

    public static string? OpticsAxis(string key) => key switch
    {
        "recon.optics.standard" => "Standard",
        "recon.optics.low" => "LowAltitude",
        "recon.optics.high" => "HighAltitude",
        AntiRadar => "AntiRadar",
        _ => null
    };

    public static bool OpticalNumber(string? value) =>
        !string.IsNullOrEmpty(value) && char.IsAsciiDigit(value[0]) && char.IsAsciiDigit(value[^1]) &&
        value.All(c => char.IsAsciiDigit(c) || c == '.') && CapabilityFields.Number(value, out _);

    private NdfValueSpan? OpticSpan(string key)
    {
        if (OpticsAxis(key) is not {} axis || Field(Scanner,"OpticalStrengths") is not {} map ||
            _doc.Tokens[map.StartTokenIndex].Text != "MAP" || map.EndTokenIndex < map.StartTokenIndex+2 ||
            _doc.Tokens[map.StartTokenIndex+1].Text != "[" || _doc.Tokens[map.EndTokenIndex].Text != "]") return null;
        var entries = _doc.ReadMapEntries(map);
        if (entries.Count != _doc.ReadArrayElements(map).Count ||
            entries.Where(e => _doc.Raw(e.Key) == "EOpticalStrength/" + axis).ToArray() is not [var item] ||
            item.Value.StartTokenIndex != item.Value.EndTokenIndex || !OpticalNumber(_doc.Raw(item.Value))) return null;
        return item.Value;
    }

    public string? Optic(string key) => OpticSpan(key) is {} value ? _doc.Raw(value) : null;

    internal void CheckOptics(UnitCapabilityState state, bool final, List<TextReplacement>? edits)
    {
        if (state.Optics == null) return;
        foreach (var (key,change) in state.Optics)
        {
            if (state.Version < 6 || change == null || !OpticalNumber(change.Before) || !OpticalNumber(change.After) ||
                OpticSpan(key) is not {} span || _doc.Raw(span) != (final ? change.After : change.Before))
                throw new TransactionValidationException("观察强度无效或已变化 / Invalid or changed optics: " + key);
            edits?.Add(new(_doc.StartOffset(span), _doc.Length(span), _doc.Raw(span), change.After, key));
        }
    }
}
