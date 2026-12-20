using WarnoLiteModdingTool.Core.Ndf;
using WarnoLiteModdingTool.Core.Transactions;
using WarnoLiteModdingTool.Core.Weapons;

namespace WarnoLiteModdingTool.Core.Units;

public sealed record ModuleTemplate(string File, string Unit, string[] Modules);
public sealed record CarrierChange(string[] Before, string[] After, ModuleTemplate? Template = null, CarrierOrders? Orders = null);
public sealed record BombChange(string[] Before, int Index, string After);
public sealed record SmokeChange(bool Add, WeaponStructureState Plan);

// Direct module members only. References, duplicate modules and nested lookalikes are never insertion anchors.
public sealed partial class UnitSystems
{
    public const string Transport = "TTransporterModuleDescriptor", Passenger = "TTransportableModuleDescriptor";
    public const string Air = "CanBeAirlifted";
    public const string Commander = "TCommanderModuleDescriptor", Map = "TInfluenceMapModuleDescriptor", Scout = "TInfluenceScoutModuleDescriptor";
    public const string Dive = "DiveBombAttackStrategyDescriptor", Level = "BombAttackStrategyDescriptor";
    private static readonly string[] CommandTypes = [Commander, Map, Scout];
    private static readonly string[] Platforms = ["Vehicule","Char","Infanterie","Helo"];
    private static readonly string[] StrengthFields = ["InfluenceStrength","MinimumInfluenceStrength","StrengthDecayPerSecond","PreventsDecayInZone"];
    private static readonly string[] WreckFields = ["WreckUnloadPhysicalDamageBonus","WreckUnloadSuppressDamageBonus","WreckUnloadStunDamageBonus"];
    private readonly NdfSyntaxDocument _doc;
    private readonly NdfValueSpan? _array;
    private readonly IReadOnlyList<NdfValueSpan> _modules = [];
    private readonly IReadOnlyList<NdfValueSpan> _strategies = [];
    public string[] Strategies { get; } = [];
    public string[] Tags { get; } = [];
    public string[]? Whitelist { get; }
    public string? Valid { get; }
    public string? Unlock { get; }
    public int Seats { get; }
    public int Occupied { get; }
    public bool Helo { get; }
    public bool Land { get; }
    public bool Plane { get; }
    public string? Platform { get; }
    public bool HasTransport => Module(Transport) != null;
    public bool HasPassenger => Module(Passenger) != null;
    public bool HasCommandPart => CommandTypes.Any(t => !Missing(t)) || Tags.Any(t => t is "InfmapCommander" or "Commandant" || Platforms.Any(p => t == p + "_CMD"));
    public bool CommandComplete => Platform != null && CommandTypes.All(t => Module(t) != null) && CommandTags.All(Tags.Contains) && CommandCompatible;
    public string[] CommandTags => Platform == null ? [] : Helo ? ["InfmapCommander","Helo_CMD"] : ["InfmapCommander","Commandant", Platform + "_CMD"];
    public bool CommandCompatible => Platform != null && (!Helo || !Tags.Contains("Commandant")) &&
        !Platforms.Any(p => p != Platform && Tags.Contains(p + "_CMD")) && CommandTypes.All(t => Missing(t) || SafeTemplate(t));
    public bool CanReceiveCarrier => Missing(Transport) && Platform is "Char" or "Vehicule" or "Helo" && _array != null;
    public bool HasTags { get; }
    public string[] References { get; } = [];

    public UnitSystems(string body) : this(new NdfSyntaxDocument(body)) { }
    public UnitSystems(NdfSyntaxDocument doc)
    {
        _doc = doc;
        if (doc.FindConstructors("TEntityDescriptor") is not [var root] ||
            doc.FindDirectAssignments(root,"ModulesDescriptors") is not [var array] || !doc.Raw(array).StartsWith('[')) return;
        _array = array;
        _modules = doc.ReadArrayElements(array);
        References = _modules.Where(x => x.StartTokenIndex == x.EndTokenIndex).Select(doc.Raw).ToArray();
        if (Strings("TTagsModuleDescriptor","TagSet") is {} tags) { Tags = tags; HasTags = true; }
        Whitelist = Strings(Transport,"TransportableTagSet");
        Valid = Value("TOrderConfigModuleDescriptor","ValidOrders");
        Unlock = Value("TOrderableModuleDescriptor","UnlockableOrders");
        Seats = int.TryParse(Value(Transport,"NbSeatsAvailable"),out int n) ? n : 0;
        Occupied = int.TryParse(Value(Passenger,"NbSeatsOccupied"),out n) ? n : 0;
        Helo = Module("THelicopterMovementModuleDescriptor") != null;
        Land = Module("TLandMovementModuleDescriptor") != null;
        Plane = Module("AirplaneMovementDescriptor") != null && Module("TAirplaneModuleDescriptor") != null &&
            Value("TGenericMovementModuleDescriptor","PathfindType") == MovementPair.Prefix + "Flying";
        if (Platforms.Where(Tags.Contains).ToArray() is [var p] && Helo != Land && !Plane &&
            (p == "Helo" ? Helo : Land && Tags.Contains("GroundUnits"))) Platform = p;
        if (Field("AirplaneMovementDescriptor","AttackStrategiesDescriptorsSortedByPriority") is {} list && doc.Raw(list).StartsWith('['))
        {
            _strategies = doc.ReadArrayElements(list);
            Strategies = _strategies.Select(doc.Raw).ToArray();
        }
    }

    private NdfConstructorSpan? Module(string type) => _doc.FindConstructors(type) is [var c] &&
        _modules.Any(e => e.StartTokenIndex == c.TypeTokenIndex && e.EndTokenIndex == c.CloseTokenIndex) ? c : null;
    private bool Missing(string type) => _doc.FindConstructors(type).Count == 0;
    private NdfValueSpan? Field(string type, string field) => Module(type) is {} c &&
        _doc.FindDirectAssignments(c,field) is [var s] ? s : null;
    public string? Value(string type, string field) => Field(type,field) is {} v && v.StartTokenIndex == v.EndTokenIndex ? _doc.Raw(v) : null;
    private string[]? Strings(string type, string field)
    {
        if (Field(type,field) is not {} v || !_doc.Raw(v).StartsWith('[')) return null;
        var values = _doc.ReadArrayElements(v);
        if (values.Any(e => e.StartTokenIndex != e.EndTokenIndex || _doc.Raw(e)[0] is not ('\'' or '"'))) return null;
        return values.Select(e => NdfSyntaxDocument.Unquote(_doc.Raw(e))).ToArray();
    }
    private string Body(string type)
    {
        var c = Module(type) ?? throw Invalid(type);
        return _doc.Raw(new(c.TypeTokenIndex,c.CloseTokenIndex));
    }
    public string Summary(string type) => Module(type) is {} c ? string.Join("\n",
        _doc.EnumerateDirectAssignments(c).Select(a => a.Name + " = " + _doc.Raw(a.Value))) : "—";
    public string CommandDetail => string.Join("\n", CommandTypes.Select(t => (Module(t) == null ? "— " : "✓ ") + t)) + "\n" + Summary(Map);

    private bool SafeTemplate(string type)
    {
        if (Module(type) is not {} c) return false;
        var fields = _doc.EnumerateDirectAssignments(c).ToArray();
        if (type is Commander or Scout) return c.CloseTokenIndex == c.TypeTokenIndex + 2;
        if (type == Map)
            return fields.Length == 4 && StrengthFields.Take(3).All(k => CapabilityFields.Number(Value(type,k), out _))
                && Value(type,StrengthFields[3]) is "True" or "False";
        return type == Transport && Seats > 0 && Whitelist is { Length: > 0 } &&
            fields.All(a => a.Name is "TransportableTagSet" or "NbSeatsAvailable" or "LoadRadiusGRU" || WreckFields.Contains(a.Name)) &&
            CapabilityFields.Number(Value(type,"LoadRadiusGRU"),out _) && WreckFields.All(k => !fields.Any(a => a.Name == k) ||
                Value(type,k) is {} raw && (CapabilityFields.Number(raw,out _) || raw.StartsWith("WreckUnloadDamageBonus_") &&
                    raw.All(ch => char.IsAsciiLetterOrDigit(ch) || ch == '_')));
    }

    public bool HasOrders(CapabilityCatalog catalog, params string[] required) =>
        catalog.Commands(Valid) is {} valid && catalog.Commands(Unlock) is {} unlock &&
        required.All(k => valid.Contains(k) && unlock.Contains(k));
    public bool CanLoad(CapabilityCatalog catalog) => HasOrders(catalog,"Load","UnloadFromTransport","UnloadAtPosition") &&
        (!Helo || HasOrders(catalog,"Land"));

    public ModuleTemplate? Template(NdfObjectInfo source, UnitSystems other, bool command, CapabilityCatalog catalog)
    {
        if (command)
        {
            if (!CommandCompatible || !other.CommandComplete || other.Platform != Platform) return null;
            return new(source.RelativeSourceFile, source.Name, CommandTypes.Where(Missing).Select(other.Body).ToArray());
        }
        if (!CanReceiveCarrier || Platform != other.Platform || !other.SafeTemplate(Transport) ||
            !other.CanLoad(catalog) || !CanLoad(catalog) && !CarrierOrders.CanCopy(this,catalog)) return null;
        return new(source.RelativeSourceFile, source.Name,[other.Body(Transport)]);
    }

    public static TransactionValidationException Invalid(string detail) =>
        new("配套结构不兼容或已变化 / Incompatible or changed configuration · " + detail);

    public BombChange? SwitchBomb()
    {
        const string dog = "DogfightAttackStrategyDescriptor", dive = "DiveAttackStrategyDescriptor";
        if (!Plane || Strategies is not ([dog, Dive or Level, dive] or [Dive or Level, dive] or [Dive or Level, dog, dive] or [Dive or Level])) return null;
        int i = Array.FindIndex(Strategies, s => s is Dive or Level);
        return new(Strategies, i, Strategies[i] == Dive ? Level : Dive);
    }

    public void Check(UnitCapabilityState state, bool final)
    {
        if (state.Carrier is {} carrier)
        {
            if (!final && carrier.Template != null)
            {
                if (!CanReceiveCarrier || carrier.Before.Length != 0) throw Invalid(Transport);
            }
            else if (Seats <= 0 || Whitelist == null || !Whitelist.SequenceEqual(final ? carrier.After : carrier.Before))
                throw Invalid("TransportableTagSet");
        }
        if (state.Carrier?.Orders is {} orders && (state.Carrier.Template == null ||
            Valid != (final ? orders.Reference : orders.Original) || Unlock != Valid)) throw Invalid("ValidOrders / UnlockableOrders");
        if (state.AirCargo is {} enabled && (!HasPassenger || !HasTags || Occupied <= 0 ||
            state.Tags.Contains(Air) != enabled || final && Tags.Contains(Air) != enabled)) throw Invalid(Passenger);
        if (state.Command != null && (!CommandCompatible || !CommandTags.All(state.Tags.Contains) || final && !CommandComplete))
            throw Invalid(Commander);
        if (state.Bombing is {} bomb)
        {
            if (bomb.Index < 0 || bomb.Index >= bomb.Before.Length || !Plane) throw Invalid("AttackStrategies");
            if (!final && (SwitchBomb() is not {} choice || choice.Index != bomb.Index || choice.After != bomb.After)) throw Invalid("AttackStrategies");
            if (!Strategies.SequenceEqual(bomb.Before.Select((s,i) => final && i == bomb.Index ? bomb.After : s))) throw Invalid("AttackStrategies");
        }
    }

    public string Patch(string body, UnitCapabilityState state)
    {
        Check(state,false);
        if (state.Bombing is {} bomb)
        {
            var span = _strategies[bomb.Index];
            body = UnitProjectGraph.Patch(body,[new(_doc.StartOffset(span),_doc.Length(span),_doc.Raw(span),bomb.After,"AttackStrategies")]);
        }
        if (state.Carrier?.Orders is {} orders)
        {
            var current = new UnitSystems(body);
            TextReplacement Rebind(string type, string field)
            {
                var span = current.Field(type,field) ?? throw Invalid(field);
                return new(current._doc.StartOffset(span),current._doc.Length(span),orders.Original,orders.Reference,field);
            }
            body = UnitProjectGraph.Patch(body,[Rebind("TOrderConfigModuleDescriptor","ValidOrders"),
                Rebind("TOrderableModuleDescriptor","UnlockableOrders")]);
        }
        var modules = (state.Command?.Modules ?? []).Concat(state.Carrier?.Template?.Modules ?? []).ToArray();
        if (modules.Length > 0)
        {
            var current = new UnitSystems(body);
            var array = current._array ?? throw Invalid("ModulesDescriptors");
            var doc = current._doc;
            var close = doc.Tokens[array.EndTokenIndex].Start;
            var line = body.LastIndexOf('\n', close-1) + 1;
            var outer = body[line..close];
            if (!string.IsNullOrWhiteSpace(outer)) { line = close; outer = ""; }
            var indent = outer + (outer.Contains('\t') ? "\t" : "    ");
            if (current._modules.FirstOrDefault() is {} first)
            {
                var at = doc.StartOffset(first);
                var prefix = body[(body.LastIndexOf('\n',at-1)+1)..at];
                if (prefix.Length > 0 && string.IsNullOrWhiteSpace(prefix)) indent = prefix;
            }
            var nl = body.Contains("\r\n") ? "\r\n" : "\n";
            string Format(string module)
            {
                var lines = module.Replace("\r\n","\n").Split('\n');
                var cut = lines.Skip(1).Where(s => s.Trim().Length > 0).Select(s => s.Length - s.TrimStart().Length).DefaultIfEmpty(0).Min();
                return indent + string.Join(nl + indent, lines.Select((s,i) => i == 0 ? s : s[Math.Min(s.Length,cut)..])) + "," + nl;
            }
            body = body.Insert(line,(line == close ? nl : "") + string.Concat(modules.Select(Format)));
            if (doc.NeedsArraySeparator(array)) body = body.Insert(doc.Tokens[array.EndTokenIndex-1].End,",");
        }
        if (state.Carrier is {} change)
        {
            var initial = new UnitSystems(body).Whitelist ?? throw Invalid(Transport);
            body = UnitCapabilities.UpdateList(body,Transport,"TransportableTagSet",initial,change.After,true,false);
        }
        return body;
    }

    public static void ValidateDependencies(UnitProjectGraph graph, string file, string body, UnitCapabilityState state)
    {
        var target = new UnitSystems(body);
        var catalog = CapabilityCatalog.For(graph);
        void Verify(ModuleTemplate template, bool command)
        {
            if (graph.FindObjects(template.Unit) is not [{ TypeName: "TEntityDescriptor" } obj] ||
                UnitProjectGraph.Normalize(obj.RelativeSourceFile) != UnitProjectGraph.Normalize(template.File) ||
                graph.FileOf(obj).HasScanErrors) throw Invalid(template.Unit);
            var source = new UnitSystems(graph.Document(obj));
            var expected = target.Template(obj,source,command,catalog);
            if (expected == null || !expected.Modules.SequenceEqual(template.Modules)) throw Invalid(template.Unit);
            foreach (var type in command ? CommandTypes : [Transport])
                UnitCapabilities.ValidateModuleScope(graph.Body(obj),graph,obj.RelativeSourceFile,type);
        }
        if (state.Carrier is {} c)
        {
            UnitCapabilities.ValidateModuleScope(body,graph,file,Transport);
            if (c.Template != null) Verify(c.Template,false);
            if (c.Orders != null)
            {
                if (c.Template == null) throw Invalid("Transport orders");
                UnitCapabilities.ValidateModuleScope(body,graph,file,"TOrderConfigModuleDescriptor");
                UnitCapabilities.ValidateModuleScope(body,graph,file,"TOrderableModuleDescriptor");
                c.Orders.Validate(target,catalog);
            }
            if (c.After.Distinct().Count() != c.After.Length || c.After.Length == 0 ||
                c.After.Except(c.Before).Except(catalog.TransportTags).Any() ||
                c.After.Except(c.Before).Any() && !target.CanLoad(catalog) && c.Orders == null) throw Invalid("TransportableTagSet / Load");
        }
        if (state.AirCargo is {} enabled)
        {
            UnitCapabilities.ValidateModuleScope(body,graph,file,Passenger);
            UnitCapabilities.ValidateModuleScope(body,graph,file,"TTagsModuleDescriptor");
            if (enabled && (!target.HasOrders(catalog,"Load") && state.Carrier?.Orders?.Added.Contains("Load") != true || !catalog.TransportTags.Contains(Air))) throw Invalid("Load / " + Air);
        }
        if (state.Command != null)
        {
            foreach (var type in CommandTypes.Append("TTagsModuleDescriptor"))
                UnitCapabilities.ValidateModuleScope(body,graph,file,type);
            Verify(state.Command,true);
        }
        if (state.Bombing != null)
        {
            UnitCapabilities.ValidateModuleScope(body,graph,file,"AirplaneMovementDescriptor");
            target.RequireBomb(graph,file,catalog);
        }
    }

    public void ValidateResult(UnitProjectGraph graph, string file, UnitCapabilityState state)
    {
        Check(state,true);
        var catalog = CapabilityCatalog.For(graph);
        if (state.Bombing != null) RequireBomb(graph,file,catalog);
        if (state.Smoke is {} smoke && (Loadout(graph,file).Count(m => m.Smoke) != (smoke.Add ? 1 : 0) ||
            smoke.Add && !SmokeOrders(catalog))) throw Invalid("SmokeDescriptor");
        if (state.Carrier is {} c && c.After.Except(c.Before).Any() && !CanLoad(catalog)) throw Invalid("Load");
        if (state.Carrier?.Orders is {} orders && (catalog.Order(Valid).Users != 1 ||
            catalog.Commands(Valid)?.SequenceEqual(orders.Before.Concat(orders.Added)) != true)) throw Invalid("Private transport orders");
        if (state.AirCargo == true && !HasOrders(catalog,"Load")) throw Invalid("Load");
    }
}
