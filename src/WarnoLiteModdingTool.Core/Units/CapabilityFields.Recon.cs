using System.Globalization;
using WarnoLiteModdingTool.Core.Ndf;
using WarnoLiteModdingTool.Core.Transactions;

namespace WarnoLiteModdingTool.Core.Units;

public sealed partial class CapabilityFields
{
    public const string IdentificationModule = "TReverseScannerWithIdentificationDescriptor";
    private readonly NdfValueSpan? _probability, _interval;
    public string? IdentifyProbability => Scalar(_probability);
    public string? IdentifyInterval => Scalar(_interval);
    private string? Scalar(NdfValueSpan? span) =>
        span != null && span.StartTokenIndex == span.EndTokenIndex ? _doc.Raw(span) : null;

    public static bool ValidIdentification(string? raw, bool probability) =>
        !string.IsNullOrEmpty(raw) && char.IsAsciiDigit(raw[0]) && char.IsAsciiDigit(raw[^1]) &&
        raw.All(c => char.IsAsciiDigit(c) || c == '.') &&
        decimal.TryParse(raw, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value) &&
        (probability ? value is >= 0 and <= 1 && (value != 1 || !raw.Contains('.') ||
            raw[(raw.IndexOf('.') + 1)..].All(c => c == '0')) : value > 0);

    private void CheckIdentification(UnitCapabilityState state, bool final, List<TextReplacement>? edits = null)
    {
        void CheckValue(NdfValueSpan? span, CapabilityValue? change, string name, bool probability)
        {
            if (change == null) return;
            if (state.Version < 5 || span == null || !ValidIdentification(change.Before, probability) ||
                !ValidIdentification(change.After, probability) || Scalar(span) != (final ? change.After : change.Before))
                throw new TransactionValidationException("识别字段无效或已变化 / Invalid or changed identification field: " + name);
            edits?.Add(new(_doc.StartOffset(span), _doc.Length(span), _doc.Raw(span), change.After, name));
        }
        CheckValue(_probability, state.IdentifyProbability, "IdentifyBaseProbability", true);
        CheckValue(_interval, state.IdentifyInterval, "TimeBetweenEachIdentifyRoll", false);
    }

    public static string? ReconPlatform(UnitSystems host) =>
        host.Plane && !host.Helo && !host.Land && host.Tags.Contains("Avion") ? "Avion" : host.Platform;

    private static bool ReconTag(string tag) => tag is "noSIGINT" or "Reco" or "Infanterie_Reco" or
        "Vehicule_Reco" or "Char_Reco" or "Helo_Reco" or "Avion_Reco";

    public static bool ReconTagsChanged(string[] before, string[] after) =>
        before.Except(after).Any(ReconTag) || after.Except(before).Any(ReconTag);

    public static bool CanAddReconTag(UnitSystemIndex index, UnitSystems host, string tag)
    {
        if (tag == "noSIGINT") return index.Filters([tag]).Length != 0 || index.Units.Any(u => u.Systems.Tags.Contains(tag));
        var platform = ReconPlatform(host);
        return platform != null && (tag == "Reco" || tag == platform + "_Reco") &&
            index.Units.Any(u => u.Systems.Tags.Contains(tag) && ReconPlatform(u.Systems) == platform);
    }

    private static void VerifyReconPlatform(UnitSystems host, string[] before, string[] after)
    {
        foreach (var tag in after.Except(before).Where(ReconTag))
            if (!host.HasTags || tag != "noSIGINT" && (ReconPlatform(host) is not {} p || tag != "Reco" && tag != p + "_Reco"))
                throw new TransactionValidationException("侦察标签与平台不匹配 / Incompatible recon tag: " + tag);
    }

    private static void ValidateReconTags(UnitProjectGraph graph, string file, string body, UnitCapabilityState state)
    {
        var host = new UnitSystems(body);
        if (!ReconTagsChanged(host.Tags, state.Tags)) return;
        UnitCapabilities.ValidateModuleScope(body, graph, file, "TTagsModuleDescriptor");
        VerifyReconPlatform(host, host.Tags, state.Tags);
        foreach (var tag in state.Tags.Except(host.Tags).Where(ReconTag))
            if (!CanAddReconTag(CapabilityCatalog.For(graph).Systems, host, tag))
                throw new TransactionValidationException("当前项目缺少匹配的标签样本 / No matching tag example: " + tag);
    }
}
