using System.Text.Json;
using WarnoLiteModdingTool.Core.Drafts;
using WarnoLiteModdingTool.Core.Ndf;
using WarnoLiteModdingTool.Core.Transactions;

namespace WarnoLiteModdingTool.Core.Units;

public sealed record UnitCapabilityState(int Version, string[] Skills, string[] Specialties, string[] Tags)
{
    public CarrierChange? Carrier { get; init; }
    public bool? AirCargo { get; init; }
    public ModuleTemplate? Command { get; init; }
    public BombChange? Bombing { get; init; }
    public SmokeChange? Smoke { get; init; }
    [System.Text.Json.Serialization.JsonIgnore]
    public bool HasSystems => Carrier != null || AirCargo != null || Command != null || Bombing != null || Smoke != null;
    public MovementChange? Movement { get; init; }
    public CapabilityValue? Deployment { get; init; }
    public CapabilityValue? IdentifyProbability { get; init; }
    public CapabilityValue? IdentifyInterval { get; init; }
    [System.Text.Json.Serialization.JsonIgnore]
    public bool HasIdentification => IdentifyProbability != null || IdentifyInterval != null;
    public CapabilityValue? Experience { get; init; }
    [System.Text.Json.Serialization.JsonIgnore]
    public bool HasSpecialFields => Optics != null || HasIdentification || Movement != null || Deployment != null || Experience != null;
    public Dictionary<string,CapabilityValue>? Optics { get; init; }
    public CapabilityValue? ChangeFor(string key) => key switch
    {
        "deployment.shift" => Deployment,
        "experience.type" => Experience,
        _ => Optics?.GetValueOrDefault(key)
    };
    public bool Edits(string key) => ChangeFor(key) != null;

    internal UnitCapabilityState WithoutField(string key)
    {
        if (key == "deployment.shift") return this with { Deployment = null };
        if (key == "experience.type") return this with { Experience = null };
        var remaining = new Dictionary<string,CapabilityValue>(Optics!);
        remaining.Remove(key);
        return this with { Optics = remaining.Count == 0 ? null : remaining };
    }
    public EraChange? Era { get; init; }
    public TerrainChange? Terrain { get; init; }
}
public sealed record UnitCapabilityChoice(string Reference, string Name, string Summary, string? Error)
{
    public string[] Conditions { get; init; } = [];
    public string[] Filters { get; init; } = [];
    public string Source { get; init; } = "";
    public string[] Users { get; init; } = [];
}
public sealed record UnitTrait(string Key, string Label, string Specialty, string[] Skills, string? Tag = null);

public static class UnitCapabilities
{
    public static IReadOnlyList<UnitTrait> Traits { get; } = [
        new("resolute", "坚定", "_resolute", ["resolute"]), new("militia", "民兵", "_militia", ["militia"]),
        new("reservist", "预备役", "_reservist", ["reserviste"]), new("security", "警戒", "_security", ["security"]),
        new("gsr", "地面监视雷达", "_gsr", ["GSR"], "isGSR"), new("cbr", "反炮兵雷达", "_cbr", ["Counter_Battery_Radar"]),
        new("electronic_warfare", "雷达防空干扰", "_electronic_warfare", ["electronic_warfare"]),
        new("eo_dazzler", "光电干扰", "_eo_dazzler", ["eo_dazzler"]),
        new("choc", "突击", "_choc", ["Choc", "Choc_feedback"]), new("mp", "宪兵", "_mp", ["MilitaryPolice", "MilitaryPolice_feedback"]),
        new("sniper", "狙击", "_sniper", ["sniper", "sniper_no_snipe", "sniper_feedback"]),
        new("jammer", "地面干扰", "_jammer", ["jammer", "jammer_arty", "jammer_gsr"]),
        new("instructor_inf", "教官 · 步兵", "_instructor", ["Instructor_INF"]), new("instructor_tnk", "教官 · 坦克", "_instructor", ["Instructor_TNK"]),
        new("ifv_provider", "步战车协同 · 提供支援", "_ifv", ["IFV"]), new("ifv_receiver", "步战车协同 · 接受支援", "_ifv", ["IFV_feedback"], "Infanterie_IFV"),
        new("sigint", "信号情报", "_singint", ["sigint_close", "sigint_far", "sigint_feedback"])
    ];
    public static readonly UnitTrait Gunship = new("gunship_plane", "炮艇机", "_gunship_plane", ["gunship_plane"], "Gunship");
    public static readonly UnitTrait Drone = new("UAV", "无人机", "", ["UAV"]);
    public static readonly UnitTrait Signature = new("Artillerie_tag_on_shoot", "火炮射后暴露", "", ["Artillerie_tag_on_shoot"]);
    public static readonly UnitTrait SignalFeedback = new("feedback", "信号情报反馈", "", ["sigint_feedback"]);

    public static UnitCapabilityState Read(DraftOperation op)
    {
        var state = JsonSerializer.Deserialize<UnitCapabilityState>(op.TargetRaw);
        ValidateState(state);
        return state!;
    }

    public static void ValidateState(UnitCapabilityState? state)
    {
        if (state is not { Version: 1 or 2 or 3 or 4 or 5 or 6, Skills: not null, Specialties: not null, Tags: not null } ||
            state.Optics is {} optics && (state.Version < 6 || optics.Count == 0 || optics.Any(p =>
                UnitSystems.OpticsAxis(p.Key) == null || p.Value == null || !UnitSystems.OpticalNumber(p.Value.Before) ||
                !UnitSystems.OpticalNumber(p.Value.After))) ||
            state.Version < 5 && state.HasIdentification ||
            state.Version < 4 && state.HasSystems ||
            state.Carrier is {} carrier && (carrier.Before == null || carrier.After == null || carrier.After.Any(string.IsNullOrWhiteSpace)) ||
            state.Carrier?.Orders is {} orders && (orders.Before == null || orders.Added == null || orders.Original == null || orders.File == null) ||
            state.Carrier?.Template is { Modules: null } ||
            state.Command is {} cmd && (cmd.Modules == null || cmd.Modules.Any(string.IsNullOrWhiteSpace)) ||
            state.Bombing is {} bombing && (bombing.Before == null || bombing.Index < 0 || bombing.Index >= bombing.Before.Length) ||
            state.Smoke is {} smoke && (smoke.Plan == null || smoke.Plan.Weapon == null ||
                smoke.Plan.Added?.Count != (smoke.Add ? 1 : 0) || smoke.Plan.Removed?.Count != (smoke.Add ? 0 : 1)) ||
            state.Version < 3 && state.HasSpecialFields ||
            state.Version == 1 && (state.Era != null || state.Terrain != null) ||
            state.Skills.Concat(state.Specialties).Concat(state.Tags).Any(string.IsNullOrWhiteSpace) ||
            state.Movement is {} m && (m.Before is null || m.After is null) ||
            state.Terrain is {} t && (t.Before is null || t.After is null))
            throw new InvalidDataException("能力草稿版本无效 / Invalid capability draft");
    }

    public static bool RequiresV12(DraftOperation op) => RequiredSchema(op) >= 12;
    public static int RequiredSchema(DraftOperation op)
    {
        var state = op.TargetKind switch
        {
            DraftTargetKind.UnitCapabilities => Read(op),
            DraftTargetKind.UnitCreate => UnitCreation.Read(op).Capabilities,
            _ => null
        };
        if (state is null) return 1;
        ValidateState(state);
        return state.Version switch { 6 => 16, 5 => 15, 4 => 14, 3 => 13, 2 => 12, _ => 1 };
    }

    public static bool SameLists(UnitCapabilityState a, UnitCapabilityState b) =>
        a.Skills.SequenceEqual(b.Skills) && a.Specialties.SequenceEqual(b.Specialties) && a.Tags.SequenceEqual(b.Tags);

    public static bool HasChanges(UnitCapabilityState baseline, UnitCapabilityState state) =>
        state.Era != null || state.Terrain != null || state.HasSpecialFields || state.HasSystems || !SameLists(baseline, state);

    public static string[] Differences(UnitCapabilityState baseline, UnitCapabilityState state)
    {
        var result = new List<string>();
        if (state.Era is {} e) result.Add($"ERA   {e.Before} → {e.After}");
        if (state.Terrain is {} t) result.Add($"TerrainSpeedFactors   {t.Before.Reference} → {t.After.Reference}");
        if (state.Movement is {} m)
        {
            result.Add($"PathfindType   {m.Before.Path} → {m.After.Path}");
            result.Add($"UnitMovingType   {m.Before.Type} → {m.After.Type}");
        }
        if (state.Optics != null)
            foreach (var (key,change) in state.Optics)
                result.Add($"OpticalStrengths/{UnitSystems.OpticsAxis(key)}   {change.Before} → {change.After}");
        if (state.IdentifyProbability is {} p) result.Add($"IdentifyBaseProbability   {p.Before} → {p.After}");
        if (state.IdentifyInterval is {} i) result.Add($"TimeBetweenEachIdentifyRoll   {i.Before} → {i.After}");
        if (state.Deployment is {} d) result.Add($"DeploymentShiftGRU   {d.Before ?? "—"} → {d.After}");
        if (state.Experience is {} x) result.Add($"ExperienceLevelsPackDescriptor   {x.Before} → {x.After}");
        if (state.Carrier is {} c)
        {
            if (c.Template != null) result.Add("TTransporterModuleDescriptor + " + c.Template.Unit);
            if (c.Orders is {} orders) result.Add("ValidOrders / UnlockableOrders · " + orders.Original + " → " + orders.Reference + " + " + string.Join(", ",orders.Added));
            Diff("TransportableTagSet", c.Before, c.After);
        }
        if (state.Command is {} command) result.Add("Commander + " + command.Unit + " · " + string.Join(", ", command.Modules.Select(s => s.Split('(')[0].Trim())));
        if (state.Bombing is {} bomb) result.Add($"AttackStrategies[{bomb.Index}]   {bomb.Before[bomb.Index]} → {bomb.After}");
        if (state.Smoke is {} smoke) result.Add($"Smoke · {smoke.Plan.Weapon.Name} " + (smoke.Add ? "+ " + smoke.Plan.Added.Single().SourceUnit : "− " + smoke.Plan.Removed.Single()));
        void Diff(string field, string[] before, string[] after)
        {
            var delta = before.Except(after).Select(x => "− " + x).Concat(after.Except(before).Select(x => "+ " + x)).ToArray();
            if (delta.Length > 0) result.Add(field + "   " + string.Join(", ", delta));
        }
        Diff("SpecialtiesList", baseline.Specialties, state.Specialties);
        Diff("DefaultSkillList", baseline.Skills, state.Skills);
        Diff("TagSet", baseline.Tags, state.Tags);
        return result.ToArray();
    }

    // Use only on the independent field path. An opaque list is never replaced with an empty list.
    public static UnitCapabilityState Inspect(string body, out string[] issues)
    {
        var errors = new List<string>();
        string[] List(string type, string key, bool strings)
        {
            try { return ReadList(body, type, key, strings); }
            catch (InvalidDataException) { errors.Add(key); return []; }
        }
        var state = new UnitCapabilityState(1, List("TCapaciteModuleDescriptor", "DefaultSkillList", false),
            List("TUnitUIModuleDescriptor", "SpecialtiesList", true), List("TTagsModuleDescriptor", "TagSet", true));
        issues = errors.ToArray();
        return state;
    }

    public static UnitCapabilityState Baseline(string body, UnitCapabilityState state)
    {
        if (state.Version == 1) return FromBody(body);
        var before = Inspect(body, out var errors);
        if (errors.Contains("DefaultSkillList") && state.Skills.Length > 0 ||
            errors.Contains("SpecialtiesList") && state.Specialties.Length > 0 ||
            errors.Contains("TagSet") && state.Tags.Length > 0)
            throw new InvalidDataException("无法编辑多义列表 / Ambiguous lists: " + string.Join(", ", errors));
        return before;
    }

    public static UnitCapabilityState FromBody(string body) => new(1, ReadList(body, "TCapaciteModuleDescriptor", "DefaultSkillList", false), ReadList(body, "TUnitUIModuleDescriptor", "SpecialtiesList", true), ReadList(body, "TTagsModuleDescriptor", "TagSet", true));
    internal static bool DirectModule(NdfSyntaxDocument doc, NdfConstructorSpan module)
    {
        if (doc.FindConstructors("TEntityDescriptor") is not [var entity] ||
            doc.FindDirectAssignments(entity, "ModulesDescriptors") is not [var array] ||
            doc.Tokens[array.StartTokenIndex].Text != "[") return false;
        return doc.ReadArrayElements(array).Any(e => e.StartTokenIndex == module.TypeTokenIndex && e.EndTokenIndex == module.CloseTokenIndex);
    }

    public static string[] ReadList(string body, string type, string field, bool strings)
    {
        var doc = new NdfSyntaxDocument(body); var modules = doc.FindConstructors(type);
        if (modules.Count > 1) throw new InvalidDataException("模块不唯一：" + type);
        if (modules.Count == 0) return [];
        if (!DirectModule(doc, modules[0])) throw new InvalidDataException("不是单位直接模块 / Not a direct unit module: " + type);
        var lists = doc.FindDirectAssignments(modules[0], field);
        if (lists.Count > 1) throw new InvalidDataException("字段不唯一：" + field);
        if (lists.Count == 0) return [];
        if (!doc.Raw(lists[0]).StartsWith('[') || !doc.Raw(lists[0]).EndsWith(']')) throw new InvalidDataException("只支持直接数组：" + field);
        var values = doc.ReadArrayElements(lists[0]).Select(doc.Raw).ToArray();
        if (strings && values.Any(v => v.Length < 2 || v[0] is not ('\'' or '"') || v[^1] != v[0])) throw new InvalidDataException("字符串数组结构不支持：" + field);
        return strings ? values.Select(NdfSyntaxDocument.Unquote).ToArray() : values;
    }
    public static IReadOnlyList<UnitCapabilityChoice> Choices(UnitProjectGraph graph, string unitFile)
    {
        return graph.Objects.Where(o => o.TypeName == "TCapaciteDescriptor").Select(o =>
        {
            string reference;
            try { reference = graph.ReferenceTo(unitFile, o); }
            catch (InvalidOperationException ex) { return new UnitCapabilityChoice(o.Name, o.Name, graph.Body(o), ex.Message) { Source = o.RelativeSourceFile }; }
            string? error = null;
            var chain = new List<string>();
            try { ValidateReference(graph, unitFile, reference, chain); }
            catch (Exception ex) when (ex is InvalidOperationException or IOException or InvalidDataException) { error = ex.Message; }
            var doc = new NdfSyntaxDocument(graph.Body(o));
            if (doc.FindConstructors(o.TypeName) is not [var top])
                return new UnitCapabilityChoice(reference, o.Name, "", "Ambiguous TCapaciteDescriptor");
            var entries = doc.EnumerateDirectAssignments(top).Where(a => a.Name != "DescriptorId").ToArray();
            var facts = entries.Select(a => a.Name + " = " + doc.Raw(a.Value));
            string[] Values(params string[] keys) => entries.Where(a => keys.Contains(a.Name)).SelectMany(a =>
                doc.Raw(a.Value).StartsWith('[') ? doc.ReadArrayElements(a.Value).Select(doc.Raw) : [doc.Raw(a.Value)]).ToArray();
            return new UnitCapabilityChoice(reference, o.Name, string.Join("\n", facts.Concat(chain)), error)
            {
                Source = o.RelativeSourceFile,
                Conditions = Values("Conditions", "Condition"),
                Filters = entries.Where(a => a.Name is "TargetTeamFilter" or "AllowedTargetTags" or "ForbiddenTargetTags")
                    .Select(a => (a.Name, Values: Values(a.Name))).Where(a => a.Values.Length != 0)
                    .Select(a => a.Name + " = " + string.Join(", ", a.Values)).ToArray(),
                Users = CapabilityCatalog.For(graph).Uses.GetValueOrDefault(CapabilityCatalog.Identity(o))?.Order().ToArray() ?? []
            };
        }).OrderBy(c => c.Name, StringComparer.Ordinal).ToArray();
    }
    public static void ValidateReference(UnitProjectGraph graph, string source, string reference, List<string>? chain = null)
    {
        var obj = graph.Resolve(source, reference);
        if (obj?.TypeName != "TCapaciteDescriptor") throw new TransactionValidationException("能力引用缺失、多义或类型不符：" + reference);
        var seen = new HashSet<string>();
        var visiting = new HashSet<string>();
        void Visit(NdfObjectInfo current)
        {
            var identity = CapabilityCatalog.Identity(current);
            if (seen.Contains(identity)) return;
            if (!visiting.Add(identity)) throw new TransactionValidationException("能力依赖循环 / Circular dependency: " + current.Name);
            if (current != obj) chain?.Add("\n" + current.RelativeSourceFile + "\n" + graph.Body(current));
            var document = new NdfSyntaxDocument(graph.Body(current)); var tokens = document.Tokens;
            var required = new HashSet<int>();
            string[] referenceFields = ["SelfEffect", "TargetEffect", "Conditions", "Condition", "ConditionToInverse", "EffectsDescriptors", "Effects", "Effect", "EffectDescriptor", "EffectsPackDescriptor"];
            foreach (var type in tokens.Where((t, i) => i + 1 < tokens.Count && tokens[i + 1].Text == "(").Select(t => t.Text).Distinct())
            foreach (var constructor in document.FindConstructors(type))
            foreach (var assignment in document.EnumerateDirectAssignments(constructor).Where(a => referenceFields.Contains(a.Name)))
            {
                var elements = document.Raw(assignment.Value).StartsWith('[') ? document.ReadArrayElements(assignment.Value) : [assignment.Value];
                foreach (var element in elements.Where(e => e.StartTokenIndex == e.EndTokenIndex))
                    if (document.Raw(element) is not ("nil" or "null")) required.Add(element.StartTokenIndex);
            }
            for (var i = 0; i < tokens.Count; i++)
            {
                var token = tokens[i];
                if (i + 1 < tokens.Count && tokens[i + 1].Text is "=" or "is" or "(") continue;
                if (token.Text[0] is '\'' or '"') continue;
                var leaf = NdfSyntaxDocument.Leaf(token.Text);
                // Effects and conditions are the assignable capacity's required chain;
                // engine enum/constants (stack policy, trigger, alliance) are preserved.
                if (!(required.Contains(i) || leaf.StartsWith("UnitEffect", StringComparison.Ordinal) || leaf.StartsWith("Condition", StringComparison.Ordinal))) continue;
                var dependency = graph.Resolve(current.RelativeSourceFile, token.Text) ?? throw new TransactionValidationException("能力依赖无法解析：" + current.Name + " → " + token.Text);
                Visit(dependency);
            }
            visiting.Remove(identity);
            seen.Add(identity);
        }
        Visit(obj);
    }
    public static string Status(UnitCapabilityState state, UnitTrait trait, UnitProjectGraph? graph = null, string? file = null)
    {
        var leaves = state.Skills.Select(s => graph is null ? NdfSyntaxDocument.Leaf(s) :
            graph.Resolve(file!, s) is { TypeName: "TCapaciteDescriptor" } o ? o.Name : "").ToHashSet(StringComparer.Ordinal);
        var required = trait.Key == "sigint" ? trait.Skills.Take(2) : trait.Skills;
        var any = trait.Skills.Any(s => leaves.Contains("Capacite_" + s)) || trait.Tag != null && state.Tags.Contains(trait.Tag);
        if (graph != null && state.Skills.Any(s => trait.Skills.Any(k => NdfSyntaxDocument.Leaf(s) == "Capacite_" + k)
            && graph.Resolve(file!, s)?.TypeName != "TCapaciteDescriptor")) return "自定义或无法判断";
        var complete = required.All(s => leaves.Contains("Capacite_" + s)) && (trait.Tag is null || state.Tags.Contains(trait.Tag));
        var icon = state.Specialties.Contains(trait.Specialty);
        var other = Traits.Any(t => t.Key != trait.Key && t.Specialty == trait.Specialty && t.Skills.Any(s => leaves.Contains("Capacite_" + s)));
        if (other && !any) return "未添加";
        if (complete && other) return "自定义或无法判断";
        return complete ? icon ? "已配套" : "仅能力" : any ? "配置不完整" : icon ? "仅显示" : "未添加";
    }
    public static UnitCapabilityState Toggle(UnitCapabilityState state, UnitTrait trait, bool add, UnitProjectGraph graph, string file, IReadOnlyList<UnitCapabilityChoice>? cached = null)
    {
        var skills = state.Skills.ToList(); var icons = state.Specialties.ToList(); var tags = state.Tags.ToList();
        var choices = cached ?? Choices(graph, file);
        // SIGINT feedback is optional. Only an explicit feedback action adds it.
        foreach (var name in trait.Skills.Where(s => !add || trait.Key != "sigint" || s != "sigint_feedback").Select(s => "Capacite_" + s))
        {
            var existing = skills.Where(s => graph.Resolve(file, s) is { TypeName: "TCapaciteDescriptor" } o && o.Name == name).ToArray();
            if (skills.Any(r => NdfSyntaxDocument.Leaf(r) == name && !existing.Contains(r)))
                throw new TransactionValidationException("无法确认原能力引用 / Unresolved ability: " + name);
            if (add)
            {
                var matches = choices.Where(c => c.Name == name).ToArray();
                if (matches.Length != 1 || matches[0].Error is not null) throw new TransactionValidationException("无法配套能力：" + name + " · " + matches.FirstOrDefault()?.Error);
                if (existing.Length == 0) skills.Add(matches[0].Reference);
            }
            else foreach (var item in existing) skills.Remove(item);
        }
        if (add) { if (trait.Specialty.Length > 0 && !icons.Contains(trait.Specialty)) icons.Add(trait.Specialty); if (trait.Tag is not null && !tags.Contains(trait.Tag)) tags.Add(trait.Tag); }
        else
        {
            var shared = Traits.Where(t => t.Key != trait.Key && t.Specialty == trait.Specialty).Any(t => t.Skills.Any(s => skills.Any(r => NdfSyntaxDocument.Leaf(r) == "Capacite_" + s)));
            if (!shared) icons.RemoveAll(s => s == trait.Specialty);
            if (trait.Tag is not null) tags.RemoveAll(t => t == trait.Tag);
        }
        return state with { Skills = skills.ToArray(), Specialties = icons.ToArray(), Tags = tags.ToArray() };
    }
    public static DraftOperation Operation(UnitRecord unit, UnitCapabilityState state, string? baseline = null)
    {
        ValidateState(state);
        var raw = baseline ?? UnitCreation.Source(unit); var payload = JsonSerializer.Serialize(state);
        var fields = state.Version >= 2 ? string.Join(" · ", Differences(Baseline(raw, state), state)) : "DefaultSkillList / SpecialtiesList";
        return new(DraftOperation.CreateId(DraftTargetKind.UnitCapabilities, unit.Source.RelativeSourceFile, unit.Name, "unit.capabilities"), "capabilities:" + unit.Name, DraftTargetKind.UnitCapabilities, "units", unit.Source.RelativeSourceFile, unit.Name, unit.Source.TypeName, "unit.capabilities", state.Version >= 2 ? "ModulesDescriptors" : fields, "UnitCapabilities",
            state.Version >= 2 ? unit.Name : raw, raw, state.Version >= 2 ? fields : payload, payload, "特性与实际能力 · " + unit.DisplayName, unit.NameToken, false, DateTimeOffset.UtcNow);
    }
    public static ResolvedDraftOperation Resolve(UnitWorkspaceData data, DraftOperation op)
    {
        try
        {
            var state = Read(op);
            var unit = data.Units.Single(u => u.Name == op.ObjectName &&
                UnitProjectGraph.Normalize(u.Source.RelativeSourceFile) == UnitProjectGraph.Normalize(op.RelativeSourceFile));
            var current = UnitCreation.Source(unit);
            if (current != op.BaselineRaw)
            {
                if (state.Version == 1 || state.Smoke != null || UnitIdentityEditing.GuidOf(current) != UnitIdentityEditing.GuidOf(op.BaselineRaw) ||
                    !SameLists(Baseline(current, state), Baseline(op.BaselineRaw, state)))
                    throw new InvalidDataException("能力编辑基线已变化");
            }
            if (state.Version >= 2) new CapabilityFields(current).Check(state, false);
            if (state.HasSystems) new UnitSystems(current).Check(state, false);
            return new(op, DraftResolutionStatus.Active, "");
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or InvalidOperationException or JsonException) { return new(op, DraftResolutionStatus.Conflict, ex.Message); }
    }
    public static string Apply(string body, UnitCapabilityState baseline, UnitCapabilityState state)
    {
        ValidateState(state);
        if (state.HasSpecialFields || state.Era != null || state.Terrain != null) body = new CapabilityFields(body).Patch(body, state);
        if (state.HasSystems) body = new UnitSystems(body).Patch(body, state);
        if(!baseline.Tags.Where(t=>t.StartsWith("UNITE_",StringComparison.Ordinal)).SequenceEqual(state.Tags.Where(t=>t.StartsWith("UNITE_",StringComparison.Ordinal))))
            throw new TransactionValidationException("能力配套不能修改单位身份标签");
        body = UpdateList(body, "TCapaciteModuleDescriptor", "DefaultSkillList", baseline.Skills, state.Skills, false, true);
        body = UpdateList(body, "TUnitUIModuleDescriptor", "SpecialtiesList", baseline.Specialties, state.Specialties, true, false);
        return UpdateList(body, "TTagsModuleDescriptor", "TagSet", baseline.Tags, state.Tags, true, false);
    }
    public static void ValidateModuleScope(string body, UnitProjectGraph graph, string source, string moduleType = "TCapaciteModuleDescriptor", bool inherited = false)
    {
        var doc = new NdfSyntaxDocument(body);
        var top = doc.FindConstructors("TEntityDescriptor").Single();
        var arrays = doc.FindDirectAssignments(top, "ModulesDescriptors");
        if (arrays.Count != 1 || !doc.Raw(arrays[0]).StartsWith('[')) throw new TransactionValidationException("ModulesDescriptors不可唯一定位");
        foreach (var element in doc.ReadArrayElements(arrays[0]))
        {
            var raw = doc.Raw(element);
            if (raw.Contains('(')) continue;
            var target = graph.Resolve(source, raw);
            if (target is null && !raw.StartsWith("$/",StringComparison.Ordinal))
            {
                var existing = graph.FindObjects(NdfSyntaxDocument.Leaf(raw)).ToArray();
                if(existing.Length==1)target=existing[0];
            }
            bool Competes(NdfObjectInfo candidate) => candidate.TypeName == moduleType ||
                graph.Document(candidate).FindConstructors(moduleType).Count > 0;
            if (target is null && inherited && !graph.FindObjects(NdfSyntaxDocument.Leaf(raw)).Any(Competes)) continue;
            if (target is null) throw new TransactionValidationException("共享模块引用无法确认：" + raw);
            if (Competes(target))
                throw new TransactionValidationException("能力模块来自共享引用，不能局部猜写：" + raw);
        }
    }
    public static string UpdateList(string body, string type, string field, string[] baseline, string[] desired, bool strings, bool allowModule)
    {
        if (baseline.SequenceEqual(desired)) return body;
        if (desired.Any(v => string.IsNullOrWhiteSpace(v) || v.Any(c => c is '\r' or '\n' or '"' or '\''))) throw new TransactionValidationException("列表值无效：" + field);
        var doc = new NdfSyntaxDocument(body); var modules = doc.FindConstructors(type);
        if (modules.Count > 1) throw new TransactionValidationException("模块多义：" + type);
        string Raw(string value) => strings ? "'" + value + "'" : value;
        var nl = body.Contains("\r\n") ? "\r\n" : "\n";
        if (modules.Count == 0)
        {
            if (!allowModule) throw new TransactionValidationException("不能定位配套模块：" + type);
            var top = doc.FindConstructors("TEntityDescriptor").Single();
            var array = doc.FindDirectAssignments(top, "ModulesDescriptors").Single();
            if (!doc.Raw(array).StartsWith('[')) throw new TransactionValidationException("ModulesDescriptors不是直接数组");
            var at = doc.Tokens[array.EndTokenIndex].Start;
            return body.Insert(at, (doc.NeedsArraySeparator(array) ? "," : "") + nl + "        " + type + "(" + field + " = [" + string.Join(", ", desired.Select(Raw)) + "])," + nl + "    ");
        }
        if (!DirectModule(doc, modules[0])) throw new TransactionValidationException("不能改写嵌套模块 / Nested module: " + type);
        var lists = doc.FindDirectAssignments(modules[0], field);
        if (lists.Count == 0)
        {
            var close = doc.Tokens[modules[0].CloseTokenIndex].Start;
            var line = body.LastIndexOf('\n', close - 1) + 1;
            var indent = body[line..close];
            var assignment = field + " = [" + string.Join(", ", desired.Select(Raw)) + "]";
            if (!string.IsNullOrWhiteSpace(indent)) return body.Insert(close, " " + assignment + " ");
            var adjacent = doc.EnumerateDirectAssignments(modules[0]).FirstOrDefault();
            var start = adjacent == null ? close : doc.StartOffset(adjacent.Value);
            var anchor = body.LastIndexOf('\n', start - 1) + 1;
            var inner = new string(body[anchor..start].TakeWhile(c => c is ' ' or '\t').ToArray());
            if (inner.Length <= indent.Length) inner = indent + (indent.Contains('\t') ? "\t" : "    ");
            return body.Insert(line, inner + assignment + nl);
        }
        if (lists.Count != 1 || !doc.Raw(lists[0]).StartsWith('[')) throw new TransactionValidationException("列表不可唯一写入：" + field);
        foreach (var value in baseline.Where(v => !desired.Contains(v)).Distinct())
        {
            while (true)
            {
                doc = new(body); var array = doc.FindDirectAssignments(doc.FindConstructors(type).Single(), field).Single();
                var element = doc.ReadArrayElements(array).FirstOrDefault(e => (strings ? NdfSyntaxDocument.Unquote(doc.Raw(e)) : doc.Raw(e)) == value);
                if (element is null) break;
                body = UnitProjectGraph.Patch(body, [UnitProjectGraph.RemoveElement(doc, array, element, field)]);
            }
        }
        var current = ReadList(body, type, field, strings);
        var additions = desired.Where(v => !baseline.Contains(v) && !current.Contains(v)).Distinct().ToArray();
        if (additions.Length > 0)
        {
            doc = new(body); var array = doc.FindDirectAssignments(doc.FindConstructors(type).Single(), field).Single();
            var close = doc.Tokens[array.EndTokenIndex].Start;
            var line = body.LastIndexOf('\n', close - 1) + 1;
            if (line > doc.StartOffset(array) && string.IsNullOrWhiteSpace(body[line..close]))
            {
                var outer = body[line..close];
                var indent = outer + (outer.Contains('\t') ? "\t" : "    ");
                if (doc.ReadArrayElements(array).FirstOrDefault() is {} first)
                {
                    var start = doc.StartOffset(first);
                    var prefix = body[(body.LastIndexOf('\n', start - 1) + 1)..start];
                    if (string.IsNullOrWhiteSpace(prefix)) indent = prefix;
                }
                body = body.Insert(line, string.Concat(additions.Select(v => indent + Raw(v) + "," + nl)));
                if (doc.NeedsArraySeparator(array)) body = body.Insert(doc.Tokens[array.EndTokenIndex - 1].End, ",");
            }
            else body = body.Insert(close, (doc.NeedsArraySeparator(array) ? ", " : " ") + string.Join(", ", additions.Select(Raw)) + ", ");
        }
        return body;
    }
    public static void Plan(string root, IReadOnlyList<DraftOperation> operations, List<PlannedFileChange> files)
    {
        var edits = operations.Where(o => o.TargetKind == DraftTargetKind.UnitCapabilities).ToArray();
        if (edits.Length == 0) return;
        // Transport, command and smoke may depend on a preceding change. Keep their sequential checks.
        bool independent = edits.All(o => !Read(o).HasSystems);
        var graph = files.Any(f => f.Kind == FormalTextFileKind.Ndf) ? new UnitProjectGraph(root, files) : UnitProjectGraph.Read(root);
        var batches = new Dictionary<string,List<TextReplacement>>(StringComparer.OrdinalIgnoreCase);
        foreach (var op in edits)
        {
            ProjectReadScope.Current?.Cancellation.ThrowIfCancellationRequested();
            var obj = graph.RequireObject(op.RelativeSourceFile, op.ObjectName);
            var desired = Read(op); var baseline = Baseline(op.BaselineRaw, desired);
            CapabilityFields.ValidateDependencies(graph, op.RelativeSourceFile, graph.Body(obj), desired);
            // Direct field operations have already patched the candidate at this point.
            foreach (var field in operations.Where(o => o.ObjectName == op.ObjectName && desired.Edits(o.FieldKey)))
            {
                if (desired.ChangeFor(field.FieldKey)!.After != field.TargetRaw)
                    throw new TransactionValidationException("同一字段有两份草稿，请撤回其中一项 / Conflicting unit drafts: " + field.FieldKey);
                desired = desired.WithoutField(field.FieldKey);
            }
            foreach(var field in operations.Where(o=>o.ObjectName==op.ObjectName && o.TargetKind is DraftTargetKind.NdfField or DraftTargetKind.OptionalUnitModule && o.FieldKey is "structure.specialties" or "structure.tags"))
            {
                var tags = field.FieldKey=="structure.tags";
                var target=tags?desired.Tags:desired.Specialties; var initial=tags?baseline.Tags:baseline.Specialties;
                if(initial.SequenceEqual(target))continue;
                var raw=new NdfSyntaxDocument("X is TObject(Value = "+field.TargetRaw+")");
                var array=raw.FindDirectAssignments(raw.FindConstructors("TObject").Single(),"Value").Single();
                var values=raw.ReadArrayElements(array).Select(e=>NdfSyntaxDocument.Unquote(raw.Raw(e))).ToArray();
                if(target.Except(initial).Any(t=>!values.Contains(t)) || initial.Except(target).Any(values.Contains))
                    throw new TransactionValidationException("配套能力与原始标签草稿冲突，请在特性与实际能力中合并："+field.FieldKey);
            }
            if (!desired.Skills.SequenceEqual(baseline.Skills)) ValidateModuleScope(graph.Body(obj), graph, op.RelativeSourceFile);
            if (!desired.Tags.SequenceEqual(baseline.Tags)) ValidateModuleScope(graph.Body(obj), graph, op.RelativeSourceFile, "TTagsModuleDescriptor");
            if (!desired.Specialties.SequenceEqual(baseline.Specialties)) ValidateModuleScope(graph.Body(obj), graph, op.RelativeSourceFile, "TUnitUIModuleDescriptor");
            foreach (var skill in desired.Skills.Where(s => !baseline.Skills.Contains(s))) ValidateReference(graph, op.RelativeSourceFile, skill);
            var file = graph.FileOf(obj); var body = graph.Body(obj); var changed = Apply(body, baseline, desired);
            if (!batches.TryGetValue(file.Path, out var patches)) batches[file.Path] = patches = [];
            patches.Add(new(obj.CharacterOffset, obj.CharacterLength, body, changed, op.Summary));
            if (!independent)
            {
                Flush();
                if (op != edits[^1]) graph = new UnitProjectGraph(root, files);
            }
        }
        Flush();

        void Flush()
        {
            foreach (var (path, patches) in batches)
            {
                var text = UnitProjectGraph.Patch(graph.Files[path].Text, patches);
                UnitProjectGraph.Put(root, path, text, files, patches[0].Description);
                if (patches.Count < 2) continue;
                int index = files.FindIndex(f => f.RelativePath.Equals(path, StringComparison.OrdinalIgnoreCase));
                if (index >= 0)
                    files[index] = files[index] with { Summaries = files[index].Summaries.Concat(patches.Skip(1).Select(p => p.Description)).Distinct().ToArray() };
            }
            batches.Clear();
        }
    }
}
