using System.Windows;
using System.Windows.Controls;
using WarnoLiteModdingTool.App.Localisation;
using WarnoLiteModdingTool.Core.Units;
using static WarnoLiteModdingTool.App.Controls.CapabilityNames;

namespace WarnoLiteModdingTool.App.Controls;

public sealed partial class UnitCapabilitiesWindow
{
    private readonly IReadOnlyDictionary<string,string> _pending;
    private readonly string? _movementIssue, _shiftIssue, _xpIssue;
    private bool KnownIcon(string key) => CanEditIcons && (State.Specialties.Contains(key) ||
        _catalog.Icons.ContainsKey(key) || _catalog.Declarations.ContainsKey(key));

    private void LabelAction(Panel buttons, string key)
    {
        bool present = State.Specialties.Contains(key);
        AddButton(buttons, present ? Local("仅移除图标", "Remove label only") : Local("仅加图标", "Label only"), () =>
        {
            SetIcon(key, !present);
            Refresh();
        }).IsEnabled = KnownIcon(key);
    }

    private void SpecialRows()
    {
        var pair = State.Movement?.After ?? _fields.Movement;
        bool amphibious = pair is { Amphibious: true } && pair.Opposite() != null;
        bool icon = State.Specialties.Contains("_amphibie");
        if (Visible(2, icon || pair?.Amphibious == true || pair?.Type.EndsWith("Amphibious") == true,
            "_amphibie", "两栖", "Amphibious", "PathfindType", "UnitMovingType", pair?.Path, pair?.Type))
        {
            if (_traits.Children.Count == 0) _traits.Children.Add(Heading(Local("防护与机动", "Armor & movement")));
            var status = _movementIssue != null ? Local("不可转换", "Unavailable") :
                UiText.T(amphibious ? icon ? "已配套" : "仅能力" : icon ? "仅显示" : "未添加");
            var panel = Row("_amphibie", IconName("_amphibie"), status, out var buttons);
            if (_movementIssue != null) panel.Children.Add(Note(_movementIssue));
            panel.Children.Add(Note("PathfindType · " + (pair?.Path ?? _fields.Pathfind ?? "—") +
                "\nUnitMovingType · " + (pair?.Type ?? "—") + "\nTerrainSpeedFactors · " + (State.Terrain?.After.Reference ?? _fields.Terrain ?? "—")));
            panel.Children.Add(Note(Local("保留轮式或履带类型及当前地形速度表。", "Retains the chassis type and terrain table.")));
            var options = new WrapPanel();
            panel.Children.Add(options);
            LabelAction(options, "_amphibie");
            if (_movementIssue == null && pair?.Opposite() is {} next)
            {
                void Change(bool link)
                {
                    State = State with { Version = 3, Movement = next == _fields.Movement ? null : new(_fields.Movement!, next) };
                    if (link) SetIcon("_amphibie", next.Amphibious);
                    Refresh();
                }
                if (KnownIcon("_amphibie"))
                    AddButton(buttons, amphibious ? Local("改为陆行并移除图标", "Land only & remove label") :
                        Local("启用两栖并显示", "Enable amphibious"), () => Change(true));
                if (_advanced || !KnownIcon("_amphibie"))
                    AddButton(options, amphibious ? Local("仅改为陆行", "Land movement only") :
                        Local("仅启用两栖", "Amphibious movement only"), () => Change(false));
            }
            if (State.Movement != null || icon != _baseline.Specialties.Contains("_amphibie"))
                AddButton(buttons, Local("撤回", "Undo"), () =>
                {
                    State = State with { Movement = null };
                    SetIcon("_amphibie", _baseline.Specialties.Contains("_amphibie"));
                    Refresh();
                });
            Source(panel, "_amphibie");
        }

        var start = _traits.Children.Count;
        var distance = State.Deployment?.After ?? _fields.Deployment;
        var xp = State.Experience?.After ?? _fields.Experience;
        if (Visible(7, distance != null || State.Specialties.Contains("_para"), "_para", "伞兵前置部署", "Airborne deployment", "DeploymentShiftGRU", distance))
            DeploymentRow(distance);
        if (Visible(7, State.Specialties.Contains("_sf") || xp?.Contains("XP_pack_SF") == true || State.Experience != null,
            "_sf", "特种部队经验", "Special forces XP", "noSIGINT", "ExperienceLevelsPackDescriptor", xp))
            ExperienceRow(xp);
        foreach (var trait in new[] { UnitCapabilities.Gunship, UnitCapabilities.Drone, UnitCapabilities.Signature })
        {
            var names = Internal[trait.Key];
            var status = UnitCapabilities.Status(State, trait, _graph, FileName);
            if (!Visible(7, status != "未添加", trait.Key, trait.Specialty, trait.Tag, names.Chinese, names.English,
                "Capacite_" + trait.Key, trait == UnitCapabilities.Drone ? "Non_Radar_Targetable" : null)) continue;
            var plane = trait == UnitCapabilities.Gunship;
            var present = HasAbility(trait.Key);
            var available = Available(trait.Key);
            var summary = plane ? UiText.T(status) : present ? Local("已挂载", "Assigned") : UiText.T("未添加");
            if (!available) summary += Local(" · 定义受限", " · Limited definition");
            var panel = Row(trait.Key, Local(names.Chinese, names.English), summary, out var buttons);
            if (plane)
            {
                panel.Children.Add(Note(Local("Gunship 会影响目标筛选。保留原有绕飞或轰炸策略。", "Gunship changes targeting filters. Orbit and bombing strategies stay unchanged.")));
                if (!_fields.FixedWing) panel.Children.Add(Note(Local("未确认固定翼结构，无法整套转换。", "No confirmed fixed-wing structure for conversion.")));
                var options = new WrapPanel();
                panel.Children.Add(options);
                LabelAction(options, trait.Specialty);
                if (_fields.FixedWing && CanEditSkills && KnownIcon(trait.Specialty) && !_issues.Contains("TagSet"))
                {
                    if (status != "已配套" && available) AddButton(options, Local("配套能力、标签和图标", "Add ability, tag and label"), () => ChangeAbility(trait,true));
                    if (status != "未添加") AddButton(options, Local("整套移除", "Remove set"), () => ChangeAbility(trait,false));
                    if (present && State.Tags.Contains("Gunship"))
                        AddButton(options, Local("移除配套并保留标签", "Remove set and keep tag"), () =>
                            ChangeAbility(trait with { Tag = null }, false));
                }
            }
            else
            {
                if (trait == UnitCapabilities.Drone)
                {
                    panel.Children.Add(Note(Local("只切换抗压制与被瞄准修饰，保留以下配置。", "Only suppression and targeting modifiers change. Retains these settings.")));
                    panel.Children.Add(Note("UnitRole · " + (_fields.Role ?? "—") + "\nPathfindType · " + (_fields.Pathfind ?? "—") +
                        "\nNon_Radar_Targetable · " + TagStatus("Non_Radar_Targetable")));
                }
                else panel.Children.Add(Note(Local("开火后可能被敌方探测，增加遭反炮兵打击的风险。", "Firing can expose the unit to detection and counter-battery fire.")));
                var action = new WrapPanel();
                panel.Children.Add(action);
                AddButton(action, present ? Local("卸下能力", "Unassign") : Local("挂载能力", "Assign ability"),
                    () => ChangeAbility(trait,!present)).IsEnabled = CanEditSkills && (present || available);
            }
            DescribeTrait(panel, trait, _choices.Where(c => c.Name == "Capacite_" + trait.Key).ToArray(), available ? [] : trait.Skills);
        }
        if (start != _traits.Children.Count) _traits.Children.Insert(start, Heading(Local("部署、经验与特殊能力", "Deployment, XP & special abilities")));
    }

    private string TagStatus(string key) => _issues.Contains("TagSet") ? "?" : State.Tags.Contains(key) ? Local("有", "Present") : Local("无", "Absent");

    private void Source(Panel panel, string key) => panel.Children.Add(new Expander
        { Header = Local("图标来源", "Display source"), Content = Note(IconDetails(key)), Margin = new(0,6,0,0) });

    private bool CanChange(Panel panel, string key, string? error)
    {
        if (_pending.TryGetValue(key, out var pending))
            error = Local("已有独立字段草稿，请在单位参数中编辑", "Edit the existing draft in unit parameters") + " · " + pending;
        if (error == null) return true;
        panel.Children.Add(Note(error));
        return false;
    }

    private string Distance(string? raw) => raw == null ? "—" : raw + " GRU" +
        (_catalog.DistanceScale is {} scale && CapabilityFields.Number(raw, out var value) ? $" ≈ {value / scale:0.##} LBU" : "");

    private void DeploymentRow(string? distance)
    {
        const string key = "_para";
        var panel = Row(key, IconName(key), Distance(distance) + " · " + LabelStatus(key), out var buttons);
        LabelAction(buttons, key);
        panel.Children.Add(Note(Local("仅调整前置部署距离。图标独立，不启用空投。", "Changes forward deployment distance. The label is independent. No airdrop.")));
        if (State.Deployment != null) AddButton(buttons, Local("恢复距离", "Reset distance"), () =>
        {
            _distanceInput = null;
            State = State with { Deployment = null };
            Refresh();
        });
        if (CanChange(panel, "deployment.shift", _shiftIssue) && _unit.Field("deployment.shift") is {} field)
        {
            var input = new TextBox { Name = "ShiftValue", Text = distance ?? "", MinWidth = 145, Margin = new(0,3,4,3) };
            var choices = _catalog.Shifts.OrderByDescending(p => p.Value.Count(name => _catalog.Icons.GetValueOrDefault(key)?.Contains(name) == true))
                .Select(p => new UnitChoice(Distance(p.Key) + " · " + p.Value.Count + Local(" 个单位", p.Value.Count == 1 ? " unit" : " units") +
                    " · " + Local("伞兵图标 ", "Airborne labels ") + p.Value.Count(name => _catalog.Icons.GetValueOrDefault(key)?.Contains(name) == true), p.Key)).ToArray();
            if (choices.Length > 0)
            {
                var selector = new ComboBox { Name = "ShiftPicker", ItemsSource = choices, DisplayMemberPath = "Display", Margin = new(0,5,0,4) };
                selector.SelectedItem = choices.FirstOrDefault(c => c.RawValue == distance) ?? choices[0];
                var example = Note(string.Join(", ", _catalog.Shifts[((UnitChoice)selector.SelectedItem).RawValue].Take(3)));
                example.SetResourceReference(TextBlock.ForegroundProperty, "MutedTextBrush");
                selector.SelectionChanged += (_, _) =>
                {
                    if (selector.SelectedItem is not UnitChoice choice) return;
                    example.Text = string.Join(", ", _catalog.Shifts[choice.RawValue].Take(3));
                };
                panel.Children.Add(Note(Local("参考当前 Mod 的偏移", "Distances used in this mod")));
                panel.Children.Add(selector);
                panel.Children.Add(example);
                var use = new WrapPanel();
                AddButton(use, Local("使用所选距离", "Use selected distance"), () =>
                {
                    input.Text = ((UnitChoice)selector.SelectedItem).RawValue;
                    SetDistance();
                });
                panel.Children.Add(use);
            }
            var line = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
            line.Children.Add(input);
            line.Children.Add(new TextBlock { Text = "GRU", VerticalAlignment = VerticalAlignment.Center });
            void SetDistance()
            {
                if (!UnitValueConverter.TryFormatTarget(field, input.Text, out _, out var raw, out _))
                    throw new InvalidOperationException(Local("请输入有限非负距离。", "Enter a finite non-negative distance."));
                _distanceInput = null;
                State = State with { Version = 3, Deployment = raw == _fields.Deployment ? null : new(_fields.Deployment, raw) };
                Refresh();
            }
            AddButton(line, Local("设置距离", "Set distance"), SetDistance);
            panel.Children.Add(line);
        }
        Source(panel, key);
    }

    private string LabelStatus(string key) => State.Specialties.Contains(key) ? Local("有图标", "Labeled") : Local("无图标", "No label");

    private void ExperienceRow(string? xp)
    {
        const string key = "_sf";
        var route = xp?.Contains("XP_pack_SF") == true ? Local("特种经验 · ", "SF route · ") : "";
        var panel = Row(key, IconName(key), route + LabelStatus(key) + " · noSIGINT " + TagStatus("noSIGINT"), out var buttons);
        LabelAction(buttons, key);
        panel.Children.Add(Note(Local("经验路线", "Experience route") + " · " + (xp ?? "—") + "\nUnitRole · " + (_fields.Role ?? "—")));
        panel.Children.Add(Note(Local("切换经验路线保留图标、购买经验、职业和信号侦察标签。", "Switching routes preserves the label, starting veterancy, role and signal detection tags.")));
        if (State.Experience != null) AddButton(buttons, Local("恢复路线", "Reset route"), () =>
        {
            State = State with { Experience = null };
            Refresh();
        });
        if (CanChange(panel, "experience.type", _xpIssue) && _unit.Field("experience.type") is {} field)
        {
            var routes = field.Choices.Where(c => c.RawValue.StartsWith("~/")).OrderByDescending(c => c.RawValue.Contains("XP_pack_SF")).ToArray();
            if (routes.Length == 0) panel.Children.Add(Note(Local("无可验证的经验路线。", "No verified routes.")));
            else
            {
                var picker = new ComboBox { Name = "ExperiencePicker", ItemsSource = routes, DisplayMemberPath = "RawValue",
                    SelectedItem = routes.FirstOrDefault(c => c.RawValue == xp), Margin = new(0,5,0,4) };
                var line = new WrapPanel();
                var apply = AddButton(line, Local("切换经验路线", "Switch route"), () =>
                {
                    if (picker.SelectedItem is not UnitChoice selected) return;
                    var next = selected.RawValue;
                    State = State with { Version = 3, Experience = next == _fields.Experience ? null : new(_fields.Experience, next) };
                    Refresh();
                });
                apply.IsEnabled = false;
                picker.SelectionChanged += (_, _) => apply.IsEnabled = picker.SelectedItem is UnitChoice next && next.RawValue != xp;
                panel.Children.Add(picker);
                panel.Children.Add(line);
            }
        }
        Source(panel, key);
    }
}
