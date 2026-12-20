using System.Globalization;
using WarnoLiteModdingTool.Core.Ndf;
using WarnoLiteModdingTool.Core.Transactions;

namespace WarnoLiteModdingTool.Core.Units;

public sealed record CapabilityValue(string? Before, string After);
public sealed record MovementChange(MovementPair Before, MovementPair After);

public sealed record MovementPair(string Path, string Type)
{
    public const string Prefix = "$/Pathfind/PathfindTypes/";
    public bool Amphibious => Path == Prefix + "AmphibiousVehicle";
    public MovementPair? Opposite() => (Path, Type) switch
    {
        (Prefix + "Vehicle", "EUnitMovingType/Track" or "EUnitMovingType/Wheel")
            => new(Prefix + "AmphibiousVehicle", Type + "Amphibious"),
        (Prefix + "AmphibiousVehicle", "EUnitMovingType/TrackAmphibious" or "EUnitMovingType/WheelAmphibious")
            => new(Prefix + "Vehicle", Type[..^"Amphibious".Length]),
        _ => null
    };

    public static bool HasPathTypes(UnitProjectGraph graph)
    {
        if (graph.FindObjects("PathfindTypes") is not [{ TypeName: "TBaseClass" } obj] || graph.FileOf(obj).HasScanErrors)
            return false;
        var tokens = graph.Document(obj).Tokens;
        var values = new Dictionary<string,int>();
        var depth = 0;
        for (var i = 0; i < tokens.Count; i++)
        {
            if (tokens[i].Text is "(" or "[") depth++;
            if (tokens[i].Text is ")" or "]") depth--;
            if (depth != 1 || tokens[i].Text != "export") continue;
            if (i + 3 >= tokens.Count || tokens[i + 2].Text != "is" ||
                !int.TryParse(tokens[i + 3].Text, out var value) || !values.TryAdd(tokens[i + 1].Text, value)) return false;
        }
        return values.ContainsKey("Vehicle") && values.ContainsKey("AmphibiousVehicle") &&
            values.Values.Distinct().Count() == values.Count;
    }
}

public sealed partial class CapabilityFields
{
    private const string Generic = "TGenericMovementModuleDescriptor";
    private const string ExperienceModule = "TExperienceModuleDescriptor";
    private const string ShiftModule = "TDeploymentShiftModuleDescriptor";
    private NdfValueSpan? _path, _moving, _shift, _xp;
    private bool _canInsert;
    public MovementPair? Movement => _path == null || _moving == null ? null : new(_doc.Raw(_path), _doc.Raw(_moving));
    public string? Pathfind => _path == null ? null : _doc.Raw(_path);
    public string? Deployment => _shift == null ? null : _doc.Raw(_shift);
    public string? Experience => _xp == null ? null : _doc.Raw(_xp);
    public bool FixedWing { get; private set; }
    public string? Role { get; private set; }
    public string? ValidOrders { get; private set; }
    public string? UnlockableOrders { get; private set; }
    public bool CanShift => Deployment == null ? _canInsert : Number(Deployment, out _);

    private void ReadSpecialFields(Func<string,NdfConstructorSpan?> module)
    {
        NdfValueSpan? Scalar(string name, string field) =>
            module(name) is {} c && Direct(_doc,c,field) is {} s && s.StartTokenIndex == s.EndTokenIndex ? s : null;
        string? Value(string name, string field) => Scalar(name,field) is {} s ? _doc.Raw(s) : null;
        _path = Scalar(Generic, "PathfindType");
        _moving = Scalar(Land, "UnitMovingType");
        _shift = Scalar(ShiftModule, "DeploymentShiftGRU");
        _xp = Scalar(ExperienceModule, "ExperienceLevelsPackDescriptor");
        FixedWing = Pathfind == MovementPair.Prefix + "Flying" && module("AirplaneMovementDescriptor") != null &&
            module("TAirplaneModuleDescriptor") != null && module(Land) == null;
        Role = Value("TUnitUIModuleDescriptor", "UnitRole");
        ValidOrders = Value("TOrderConfigModuleDescriptor", "ValidOrders");
        UnlockableOrders = Value("TOrderableModuleDescriptor", "UnlockableOrders");
        _canInsert = _doc.FindConstructors(ShiftModule).Count == 0 && module("TUnitUpkeepModuleDescriptor") is {} upkeep &&
            module("TVisualShootPositionsModuleDescriptor") is {} visual && upkeep.CloseTokenIndex < visual.TypeTokenIndex;
    }

    public static bool Number(string? raw, out double value) =>
        double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && double.IsFinite(value) && value >= 0;

    internal static TextReplacement InsertShift(NdfSyntaxDocument document, string text, string newline, string raw, string label)
    {
        var existing = document.FindConstructors("TDeploymentShiftModuleDescriptor");
        var upkeep = document.FindConstructors("TUnitUpkeepModuleDescriptor");
        var visual = document.FindConstructors("TVisualShootPositionsModuleDescriptor");
        if (existing.Count != 0 || upkeep.Count != 1 || visual.Count != 1)
        {
            throw new TransactionValidationException($"{label} 的前置部署插入锚点不唯一");
        }

        var upkeepOffset = document.StartOffset(new NdfValueSpan(upkeep[0].TypeTokenIndex, upkeep[0].CloseTokenIndex));
        var visualOffset = document.StartOffset(new NdfValueSpan(visual[0].TypeTokenIndex, visual[0].CloseTokenIndex));
        if (upkeepOffset >= visualOffset)
        {
            throw new TransactionValidationException($"{label} 的模块顺序不支持安全插入前置部署");
        }

        var lineStart = text.LastIndexOf('\n', Math.Max(0, visualOffset - 1));
        lineStart = lineStart < 0 ? 0 : lineStart + 1;
        var indentation = text[lineStart..visualOffset];
        if (indentation.Any(character => character is not (' ' or '\t')))
        {
            throw new TransactionValidationException($"{label} 的前置部署插入缩进无法识别");
        }

        var insertion = $"TDeploymentShiftModuleDescriptor( DeploymentShiftGRU = {raw} ),{newline}{indentation}";

        return new(visualOffset, 0, string.Empty, insertion, label);
    }

    private static void ValidateSpecialDependencies(UnitProjectGraph graph, string file, string body, UnitCapabilityState state)
    {
        if (state.Movement != null)
        {
            UnitCapabilities.ValidateModuleScope(body, graph, file, Generic);
            UnitCapabilities.ValidateModuleScope(body, graph, file, Land);
            if (!MovementPair.HasPathTypes(graph))
                throw new TransactionValidationException("缺少唯一寻路枚举 / Missing or ambiguous PathfindTypes");
        }
        if (state.Deployment != null) UnitCapabilities.ValidateModuleScope(body, graph, file, ShiftModule);
        if (state.Experience is {} xp)
        {
            UnitCapabilities.ValidateModuleScope(body, graph, file, ExperienceModule);
            if (!ExperienceCatalog.FromGraph(graph).Packs.Any(p => p.Raw == xp.After && p.Error == null))
                throw new TransactionValidationException("经验路线无效 / Invalid experience route: " + xp.After);
        }
    }

    private void CheckSpecial(UnitCapabilityState state, bool final)
    {
        if (state.Movement is {} m && (m.Before == null || m.After == null || m.Before.Opposite() != m.After ||
            Movement != (final ? m.After : m.Before)))
            throw new TransactionValidationException("寻路与移动类型不匹配或已变化 / Movement pair invalid or changed");
        if (state.Experience is {} x && (string.IsNullOrWhiteSpace(x.After) || Experience == null ||
            Experience != (final ? x.After : x.Before)))
            throw new TransactionValidationException("经验字段无效或已变化 / Experience field invalid or changed");
        if (state.Deployment is {} d && (!CanShift || Deployment != (final ? d.After : d.Before) ||
            !Number(d.After, out _) || d.After.Any(c => !char.IsAsciiDigit(c) && c != '.')))
            throw new TransactionValidationException("部署偏移无效或已变化 / Deployment shift invalid or changed");
    }
}
