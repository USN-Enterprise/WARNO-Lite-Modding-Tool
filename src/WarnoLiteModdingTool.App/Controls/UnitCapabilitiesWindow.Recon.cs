using System.Windows;
using System.Windows.Controls;
using WarnoLiteModdingTool.Core.Ndf;
using WarnoLiteModdingTool.Core.Units;
using static WarnoLiteModdingTool.App.Controls.CapabilityNames;

namespace WarnoLiteModdingTool.App.Controls;

public sealed partial class UnitCapabilitiesWindow
{
    private string? ReconValue(string key) => State.ChangeFor(key)?.After ?? _pending.GetValueOrDefault(key) ?? _unit.Field(key)?.RawValue;
    private string ReconRole => (_pending.GetValueOrDefault("structure.role") ?? _fields.Role ?? "—").Trim('\'', '"');
    private string? BranchTag => CapabilityFields.ReconPlatform(_systems) is {} platform ? platform + "_Reco" : null;
    private string TagState(string tag) => _issues.Contains("TagSet") || !_systems.HasTags ? "?" : Yes(State.Tags.Contains(tag));
    private string? _probabilityInput, _intervalInput;
    private string? Probability => State.IdentifyProbability?.After ?? _fields.IdentifyProbability;
    private string? Interval => State.IdentifyInterval?.After ?? _fields.IdentifyInterval;

    private void ReconRows()
    {
        var flag = Visible(10, Label("_falseflag") || State.Tags.Contains("noSIGINT"),
            "假旗 威胁 选靶 TDangerousnessModuleDescriptor Dangerousness threat False flag _falseflag noSIGINT 信号情报 外观 MimeticName BlackHoleKey ReferenceMesh TagSet");
        var recon = Visible(10, Label("_reco") || ReconRole == "reco" || State.HasIdentification || State.Optics != null || _systems.Optic(UnitSystems.AntiRadar) != null ||
            State.Tags.Any(t => t == "Reco" || t.EndsWith("_Reco", StringComparison.Ordinal)) ||
            ReconValue("structure.factory") == "Factory/Recons",
            "侦察 视野 观察 隐蔽 识别 概率 间隔 反雷达 AntiRadar 评级 等级 部署 前置 DeploymentShiftGRU deployment #RECO1 #RECO2 #RECO3 reconnaissance vision optics concealment identification _reco Reco TagSet UnitRole FactoryType " +
            "VisionRangesGRU OpticalStrengths UnitConcealmentBonus IdentifyBaseProbability TimeBetweenEachIdentifyRoll " +
            "VisibilityRuleDescriptor TReverseScannerWithIdentificationDescriptor TScannerConfigurationDescriptor",
            BranchTag, string.Join(" ", State.Tags.Where(t => t.EndsWith("_Reco", StringComparison.Ordinal))));
        if (!flag && !recon) return;
        _traits.Children.Add(Heading(Local("假旗与侦察", "False flag & recon")));
        if (flag)
        {
            Row("_falseflag", IconName("_falseflag"), LabelStatus("_falseflag") + " · noSIGINT " + TagState("noSIGINT"),
                out var buttons, onOpen: FalseFlag);
            LabelAction(buttons, "_falseflag");
        }
        if (recon)
        {
            Row("_reco", IconName("_reco"), LabelStatus("_reco") + " · " + ReconRole + " · " + (Platform == "Avion" ? "Avion_Reco " + TagState("Avion_Reco") : "Reco " + TagState("Reco")),
                out var buttons, onOpen: Recon);
            LabelAction(buttons, "_reco");
        }
    }

    private void FalseFlag(StackPanel panel)
    {
        ThreatEvidence(panel);
        TagOptions(panel, ["noSIGINT"]);
        panel.Children.Add(Note(Local("识别基础概率 / 判定间隔（在侦察中编辑）", "Identification probability / interval (edit under Reconnaissance)") +
            "   " + (Probability ?? "—") + " / " + (Interval ?? "—")));
        Details(panel, Local("本单位外观与识别引用", "Appearance and identification references"),
            () => Appearance(new(UnitCreation.Source(_unit))));
        var labels = _catalog.Icons.GetValueOrDefault("_falseflag") ?? [];
        var excluded = Index.Units.Where(u => u.Systems.Tags.Contains("noSIGINT")).ToArray();
        panel.Children.Add(Note(Local("正式文件中有假旗图标的单位 ", "Source units with the label ") + labels.Count +
            "   ·   noSIGINT " + excluded.Length + Local("   ·   两者都有 ", "   ·   Both ") + excluded.Count(u => labels.Contains(u.Name))));
        Details(panel, Local("对照假旗单位的识别与外观", "Compare labeled units and their appearance"), () =>
            string.Join("\n", Index.Units.Where(u => labels.Contains(u.Name)).Select(u => Profile(u) + "\n" + Appearance(_graph.Document(u.Source))).DefaultIfEmpty("—")));
        Details(panel, Local("图标来源", "Display sources"), () => IconDetails("_falseflag"));
    }

    private static string Appearance(NdfSyntaxDocument doc)
    {
        var lines = new List<string>();
        foreach (var name in new[] { "MimeticName", "MimeticDescriptor", "ReferenceMesh", "BlackHoleKey", "SoldierBlackHoleKey",
            "ShowRoomBlackHoleIdentifier", "VisibilityRuleDescriptor" })
        foreach (var value in doc.FindAssignmentsAnywhere(name).Where(v => v.StartTokenIndex == v.EndTokenIndex))
            lines.Add(name + " = " + doc.Raw(value));
        return lines.Count == 0 ? "—" : string.Join("\n", lines.Distinct());
    }

    private static string Profile(SystemUnit u)
    {
        var s = u.Systems;
        return u.Name + " · " + (s.Dangerousness == null ? "" : "Dangerousness " + s.Dangerousness + " · ") + (s.Value("TUnitUIModuleDescriptor","UnitRole") ?? "—") + " · " +
            (s.Value(CapabilityFields.IdentificationModule, "IdentifyBaseProbability") ?? "—") + " / " +
            (s.Value(CapabilityFields.IdentificationModule, "TimeBetweenEachIdentifyRoll") ?? "—") + " · " +
            string.Join(", ", s.Tags.Where(t => t is "noSIGINT" or "Reco" || t.EndsWith("_Reco", StringComparison.Ordinal)));
    }

    private void Recon(StackPanel panel)
    {
        Ratings(panel);
        string Axes(string key) => string.Join(" / ", new[] { "standard", "low", "high" }
            .Select(axis => ReconValue("recon." + key + "." + axis) is { Length: > 0 } x ? x : "—"));
        panel.Children.Add(Note(Local("角色与生产栏位", "Role and factory") + "   " + ReconRole + "  ·  " +
            (ReconValue("structure.factory") ?? "—") + Local("   ·   部署偏移 ", "   ·   Deployment shift ") +
            Distance(ReconValue("deployment.shift") is {Length: >0} shift ? shift : _fields.Deployment)));
        panel.Children.Add(Note(Local("按标准、低空、高空排列。视野、观察强度和隐蔽在单位页的“侦察与感知”中编辑。",
            "Standard / low / high altitude. Edit vision, optics and concealment on the unit page.")));
        panel.Children.Add(Note(Local("视野上限 ", "Vision ") + Axes("vision") + " GRU   ·   " +
            Local("观察强度 ", "Optics ") + Axes("optics") + Local("   ·   隐蔽 ", "   ·   Concealment ") + (ReconValue("recon.concealment") ?? "—")));
        if (_pending.Keys.Any(k => k.StartsWith("recon.",StringComparison.Ordinal) || k is "deployment.shift" or "structure.role" or "structure.factory"))
            panel.Children.Add(Note(Local("以上包含尚未应用的设置。", "Includes pending edits.")));
        panel.Children.Add(Note(Local("图标、角色和标签互相独立。修改标签可能影响能力筛选，固定翼不自动添加 Reco。",
            "Labels, roles and tags are independent. Tags affect filters. Aircraft do not automatically get Reco.")));
        var tags = new[] { "Reco" }.Concat(BranchTag is {} branch ? [branch] : Array.Empty<string>())
            .Concat(State.Tags.Where(t => t.EndsWith("_Reco",StringComparison.Ordinal))).Distinct().ToArray();
        TagOptions(panel, tags);
        Radar(panel);
        Identification(panel);
        if (State.Optics?.Keys.Any(k=>k != UnitSystems.AntiRadar) == true)
        {
            var line = new WrapPanel();
            AddButton(line, Local("还原三轴观察", "Reset three optics axes"), () =>
            {
                foreach (var key in State.Optics!.Keys.Where(k=>k!=UnitSystems.AntiRadar).ToArray())
                    SetOptic(key,_systems.Optic(key)!);
                Refresh();
            });
            panel.Children.Add(line);
        }
        DeploymentOptions(panel);
        ProfileOptions(panel);
        if (_showFieldLinks)
        {
            var links = new WrapPanel();
            void Link(string text, string key)
            {
                if (_unit.Field(key) != null)
                    AddButton(links, text, () => { Validate(); TargetField = key; DialogResult = true; });
            }
            Link(Local("视野", "Vision"),"recon.vision.standard");
            Link(Local("观察", "Optics"),"recon.optics.standard");
            Link(Local("隐蔽", "Concealment"),"recon.concealment");
            Link(Local("角色", "Role"),"structure.role");
            Link(Local("部署", "Deployment"),"deployment.shift");
            panel.Children.Add(new Expander { Name="ReconFieldLinks", Header=Local("保存草稿并转到单位参数","Save draft and go to unit fields"),
                Content=links, Margin=new(0,5,0,2) });
        }
        Details(panel, Local("同平台侦察样本 · 角色、概率 / 间隔、标签", "Recon examples · role, probability / interval, tags"), () =>
            string.Join("\n", Index.Units.Where(u => CapabilityFields.ReconPlatform(_systems) is {} p &&
                CapabilityFields.ReconPlatform(u.Systems) == p && (u.Systems.Tags.Intersect(tags).Any() ||
                u.Systems.Value("TUnitUIModuleDescriptor","UnitRole")?.Trim('\'', '"') == "reco")).Select(Profile).DefaultIfEmpty("—")));
        Details(panel, Local("图标与识别规则来源", "Label and identification rule"), () => IconDetails("_reco") + "\n" +
            _systems.Summary(CapabilityFields.IdentificationModule));
    }

    private string? ReconIssue(string module)
    {
        try { UnitCapabilities.ValidateModuleScope(UnitCreation.Source(_unit), _graph, FileName, module); return null; }
        catch (InvalidOperationException ex) { return ex.Message; }
    }

    private void TagOptions(Panel panel, string[] tags)
    {
        var issue = !_systems.HasTags || _issues.Contains("TagSet")
            ? Local("标签缺失或多义，保留原值。", "Missing or ambiguous tag list. Original preserved.")
            : ReconIssue("TTagsModuleDescriptor");
        if (issue != null) panel.Children.Add(Note(issue));
        var line = new WrapPanel();
        panel.Children.Add(line);
        foreach (var tag in tags)
        {
            bool present = State.Tags.Contains(tag);
            var button = AddButton(line, (present ? "− " : "+ ") + tag, () =>
            {
                var next = State.Tags.Where(t => t != tag).ToList();
                if (!present)
                {
                    int original = Array.IndexOf(_baseline.Tags, tag);
                    next.Insert(original < 0 ? next.Count : Math.Min(original, next.Count), tag);
                }
                State = State with { Version = 5, Tags = next.ToArray() };
                Refresh();
            });
            button.IsEnabled = issue == null && _baseline.Tags.Count(t => t == tag) <= 1 &&
                (present || _baseline.Tags.Contains(tag) || CapabilityFields.CanAddReconTag(Index, _systems, tag));
            if (!button.IsEnabled && issue == null)
                panel.Children.Add(Note(tag + Local(" · 缺少匹配样本或标签重复", " · No matching example or duplicate tag")));
            var filters = Index.Filters([tag]);
            string Describe(string filter) => _advanced ? filter : filter
                .Replace(" · ForbiddenTargetTags", Local(" · 排除目标", " · excluded target"))
                .Replace(" · AllowedTargetTags", Local(" · 允许目标", " · allowed target"));
            if (filters.Length > 0) panel.Children.Add(Note(tag + " → " + string.Join(", ", filters.Select(Describe))));
        }
    }

    private void AcceptIdentification()
    {
        if (_probabilityInput == null && _intervalInput == null) return;
        CapabilityValue? Change(string? input, string? original, CapabilityValue? previous, bool probability)
        {
            if (input == null) return previous;
            if (input == original) return null;
            if (!CapabilityFields.ValidIdentification(original, probability) || !CapabilityFields.ValidIdentification(input, probability))
                throw new InvalidOperationException(Local("请在侦察中输入 0 到 1 的概率和大于 0 的间隔，使用小数点。",
                    "Under Reconnaissance, enter a probability from 0 to 1 and a positive interval. Use a decimal point."));
            return new(original, input);
        }
        State = State with { Version = 5,
            IdentifyProbability = Change(_probabilityInput, _fields.IdentifyProbability, State.IdentifyProbability, true),
            IdentifyInterval = Change(_intervalInput, _fields.IdentifyInterval, State.IdentifyInterval, false) };
    }

    private void Identification(Panel panel)
    {
        var issue = ReconIssue(CapabilityFields.IdentificationModule);
        if (issue != null) panel.Children.Add(Note(issue));
        var line = new WrapPanel { Margin = new(0,4,0,2) };
        TextBox Input(string label, string name, string? raw, bool probability)
        {
            var pair = new StackPanel { Orientation = Orientation.Horizontal };
            var text = Note(label);
            text.VerticalAlignment = VerticalAlignment.Center;
            pair.Children.Add(text);
            var box = new TextBox { Name = name, Text = raw ?? "—", Width = 82, Margin = new(6,2,10,2),
                IsEnabled = issue == null && CapabilityFields.ValidIdentification(raw, probability), ToolTip = name };
            box.Text = (probability ? _probabilityInput : _intervalInput) ?? box.Text;
            box.TextChanged += (_,_) =>
            {
                if (probability) _probabilityInput = box.Text;
                else _intervalInput = box.Text;
            };
            pair.Children.Add(box);
            line.Children.Add(pair);
            return box;
        }
        var prob = Input(Local("识别基础概率", "Base probability"), "IdentifyBaseProbability", Probability, true);
        var interval = Input(Local("判定间隔", "Roll interval"), "TimeBetweenEachIdentifyRoll", Interval, false);
        if (prob.IsEnabled || interval.IsEnabled)
            AddButton(line, Local("设置识别参数", "Set identification"), () =>
            {
                AcceptIdentification();
                _probabilityInput = _intervalInput = null;
                Refresh();
            });
        panel.Children.Add(line);
        if (State.HasIdentification)
        {
            var reset = new WrapPanel();
            AddButton(reset, Local("撤回识别参数", "Reset identification"), () =>
            {
                _probabilityInput = _intervalInput = null;
                State = State with { IdentifyProbability = null, IdentifyInterval = null };
                Refresh();
            });
            panel.Children.Add(reset);
        }
        if (issue == null && (!prob.IsEnabled || !interval.IsEnabled))
            panel.Children.Add(Note(Local("缺失、多义或非常量的识别字段只读。", "Missing, ambiguous or nonliteral identification fields are read-only.")));
        if (_advanced) panel.Children.Add(Note("TReverseScannerWithIdentificationDescriptor · IdentifyBaseProbability / TimeBetweenEachIdentifyRoll"));
    }
}
