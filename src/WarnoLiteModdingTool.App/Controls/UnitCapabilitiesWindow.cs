using System.IO;
using System.Windows;
using System.Windows.Controls;
using WarnoLiteModdingTool.App.Localisation;
using WarnoLiteModdingTool.Core.Ndf;
using WarnoLiteModdingTool.Core.Units;
using static WarnoLiteModdingTool.App.Controls.CapabilityNames;

namespace WarnoLiteModdingTool.App.Controls;

public sealed partial class UnitCapabilitiesWindow : Window
{
    public UnitCapabilityState State { get; private set; }
    public string? TargetField { get; private set; }
    private readonly bool _showFieldLinks;
    public bool HasChanges => UnitCapabilities.HasChanges(_baseline, State);
    private readonly UnitProjectGraph _graph;
    private readonly UnitRecord _unit;
    private readonly UnitCapabilityState _baseline;
    private readonly CapabilityFields _fields;
    private readonly CapabilityCatalog _catalog;
    private readonly TerrainOption[] _tables;
    private readonly TerrainOption? _original;
    private readonly string _displayName;
    private readonly string[] _issues;
    private readonly IReadOnlyList<UnitCapabilityChoice> _choices;
    private readonly StackPanel _traits = new();
    private readonly ListBox _skills = new() { MinHeight = 64, MaxHeight = 170 };
    private readonly TextBlock _icons = Note();
    private readonly TextBlock _details = Note();
    private readonly TextBlock _error = Note();
    private readonly TextBlock _preview = Note();
    private readonly TextBox _search = new() { Name = "TraitSearch", MinWidth = 110 };
    private readonly ComboBox _category = new() { Name = "TraitCategory", MinWidth = 156 };
    private readonly ScrollViewer _scroll = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    private readonly HashSet<string> _expanded = [];
    private readonly bool _advanced = Advanced.EditorMode.IsAdvanced;
    private string FileName => _unit.Source.RelativeSourceFile;
    private bool CanEditIcons => !_issues.Contains("SpecialtiesList") && _unit.Field("structure.specialties")?.Availability
        is UnitFieldAvailability.Editable or UnitFieldAvailability.Missing;
    private bool CanEditSkills => !_issues.Contains("DefaultSkillList");
    private readonly string? _eraError, _terrainError;

    public UnitCapabilitiesWindow(UnitRecord unit, UnitProjectGraph graph, UnitCapabilityState state, string? displayName = null,
        IReadOnlyDictionary<string,string>? pending = null, Core.Weapons.WeaponWorkspaceData? weapons = null,
        Action<Window>? openSlots = null, bool showFieldLinks = false)
    {
        _showFieldLinks = showFieldLinks;
        _pending = pending ?? new Dictionary<string,string>();
        _unit = unit;
        _weapons = weapons;
        _openSlots = openSlots;
        _displayName = displayName ?? unit.DisplayName;
        _graph = graph;
        State = state;
        var body = UnitCreation.Source(unit);
        _baseline = UnitCapabilities.Inspect(body, out _issues);
        _fields = new(body);
        _systems = new(body);
        try { _loadout = _systems.Loadout(graph,FileName); }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or InvalidDataException) { _loadoutIssue = ex.Message; }
        _catalog = CapabilityCatalog.For(graph);
        _choices = UnitCapabilities.Choices(graph, FileName);
        _tables = CapabilityFields.Tables(graph, FileName).OrderBy(t => t.Label).ToArray();
        _original = _fields.Terrain is {} reference ? CapabilityFields.Table(graph, FileName, reference) : null;
        string? ScopeError(string module)
        {
            try { UnitCapabilities.ValidateModuleScope(body, graph, FileName, module); return null; }
            catch (Exception ex) when (ex is IOException or InvalidOperationException or InvalidDataException) { return ex.Message; }
        }
        _eraError = _fields.Era is null ? Local("缺少唯一的反应装甲布尔字段", "Missing or ambiguous ERA boolean")
            : ScopeError("TDamageModuleDescriptor");
        _terrainError = _original is null ? Local("当前地形表缺失、引用多义或结构不支持", "Missing, ambiguous or unsupported terrain table")
            : ScopeError("TLandMovementModuleDescriptor");

        _movementIssue = _fields.Movement?.Opposite() == null || !MovementPair.HasPathTypes(graph)
            ? Local("需要唯一的寻路枚举和匹配的履带或轮式移动类型。", "Requires unambiguous path types and matching track or wheel movement.")
            : ScopeError("TGenericMovementModuleDescriptor") ?? ScopeError("TLandMovementModuleDescriptor");
        _shiftIssue = _fields.CanShift ? ScopeError("TDeploymentShiftModuleDescriptor")
            : Local("缺少可编辑的偏移或安全插入位置。", "No editable distance or safe insertion point.");
        _xpIssue = _fields.Experience == null ? Local("缺少唯一经验字段。", "No unique experience field.")
            : ScopeError("TExperienceModuleDescriptor");

        Title = UiText.T("特性与实际能力") + " · " + _displayName;
        Width = 920; Height = 780; MinWidth = 660; MinHeight = 480; WindowStartupLocation = WindowStartupLocation.CenterOwner;
        SetResourceReference(BackgroundProperty, "SurfaceBrush"); SetResourceReference(ForegroundProperty, "TextBrush");
        _error.SetResourceReference(TextBlock.ForegroundProperty, "ErrorBrush");
        _preview.Margin = new(0,4,0,4);
        var root = new DockPanel { Margin = new(18) }; Content = root;
        var bottom = new StackPanel { Margin = new(0,8,0,0) };
        DockPanel.SetDock(bottom, Dock.Bottom); root.Children.Add(bottom);
        bottom.Children.Add(new ScrollViewer { MaxHeight = 86, Content = _preview, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        bottom.Children.Add(_error);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        bottom.Children.Add(actions);
        AddButton(actions, Local("还原全部", "Reset all"), () => { _distanceInput = _radarInput = _probabilityInput = _intervalInput = null; State = _baseline; Refresh(); });
        AddButton(actions, "取消", Close).IsCancel = true;
        var save = AddButton(actions, "保存草稿", () => { Validate(); DialogResult = true; });
        save.SetResourceReference(StyleProperty, "PrimaryButton");
        var top = new StackPanel();
        DockPanel.SetDock(top, Dock.Top); root.Children.Add(top);
        top.Children.Add(Note(Local("仅修改当前单位。状态按配置判断，共享能力和地形表保留原值。",
            "Edits affect this unit only. Status reflects configuration. Shared definitions stay unchanged.")));
        if (_issues.Length > 0) top.Children.Add(Note(Local("只读列表", "Read-only lists") + " · " + string.Join(", ", _issues)));
        var bar = new DockPanel { Margin = new(0,9,0,8) }; top.Children.Add(bar);
        _category.ItemsSource = new[] { Local("全部", "All"), Local("当前单位", "On this unit"), Local("防护与机动", "Armor & movement"),
            Local("能力配套", "Trait sets"), Local("其他特性", "Other traits"), Local("能力定义", "Definitions"), Local("显示与引用", "Labels & references"),
            Local("部署、经验与特殊能力", "Deployment, XP & special abilities"),
            Local("运输与指挥", "Transport & command"), Local("轰炸与烟幕", "Bombing & smoke"), Local("假旗与侦察", "False flag & recon") };
        _category.SelectedIndex = 0;
        DockPanel.SetDock(_category, Dock.Left); bar.Children.Add(_category);
        var caption = Note(Local("搜索", "Search")); caption.VerticalAlignment = VerticalAlignment.Center;
        caption.Margin = new(12,0,8,0); DockPanel.SetDock(caption, Dock.Left); bar.Children.Add(caption);
        _search.ToolTip = Local("名称、缩写、显示标识或完整引用", "Name, abbreviation, key or full reference");
        bar.Children.Add(_search);
        root.Children.Add(_scroll);
        var content = new StackPanel { Margin = new(0,0,8,0) }; _scroll.Content = content;
        content.Children.Add(_traits);
        content.Children.Add(Heading(UiText.T("显示标签")));
        content.Children.Add(_icons);
        AddButton(content, "仅修改显示标签", () =>
        {
            var choices = _catalog.Icons.Keys.Concat(_catalog.Declarations.Keys.Where(x => !_catalog.Roles.Contains(x)))
                .Concat(State.Specialties).Distinct().Order().Select(x => (x, IconName(x) == x ? x : IconName(x) + " · " + x));
            var picker = new UnitSelectionWindow(choices, State.Specialties) { Owner = this, Title = UiText.T("显示标签") };
            if (picker.ShowDialog() == true)
            {
                var selected = picker.SelectedIds;
                State = State with { Specialties = State.Specialties.Where(selected.Contains).Concat(selected.Except(State.Specialties)).ToArray() };
                Refresh();
            }
        }).IsEnabled = CanEditIcons;
        if (_advanced && CanEditSkills)
        {
            content.Children.Add(Heading(UiText.T("实际能力")));
            var picker = new SearchPicker { ItemsSource = _choices, DisplayMemberPath = "Name", SecondaryMemberPath = "Reference", Placeholder = UiText.T("搜索能力或完整引用") }; content.Children.Add(picker);
            var skillActions = new WrapPanel(); content.Children.Add(skillActions);
            void RequireValid(UnitCapabilityChoice choice)
            {
                if (choice.Error != null) throw new InvalidOperationException(choice.Error);
                UnitCapabilities.ValidateReference(graph, FileName, choice.Reference);
            }
            AddButton(skillActions, "添加能力", () =>
            {
                if (picker.SelectedItem is not UnitCapabilityChoice choice) throw new InvalidOperationException(UiText.T("请选择能力"));
                RequireValid(choice);
                if (!State.Skills.Any(s => UnitProjectGraph.Same(graph.Resolve(unit.Source.RelativeSourceFile, s), graph.Resolve(unit.Source.RelativeSourceFile, choice.Reference)!)))
                    State = State with { Skills = State.Skills.Append(choice.Reference).ToArray() };
                Refresh();
            });
            AddButton(skillActions, "替换能力", () =>
            {
                if (_skills.SelectedItem is not string old || picker.SelectedItem is not UnitCapabilityChoice choice) throw new InvalidOperationException(UiText.T("请选择已有能力和替代能力"));
                RequireValid(choice);
                if (State.Skills.Any(s => s != old && UnitProjectGraph.Same(graph.Resolve(FileName,s), graph.Resolve(FileName,choice.Reference)!))) throw new InvalidOperationException(UiText.T("目标能力已存在"));
                State = State with { Skills = State.Skills.Select(s => s == old ? choice.Reference : s).ToArray() }; Refresh();
            });
            AddButton(skillActions, "移除能力", () => { if (_skills.SelectedItem is string value) { State = State with { Skills = State.Skills.Where(s => s != value).ToArray() }; Refresh(); } });
            AddButton(skillActions, "清空能力", () => { State = State with { Skills = [] }; Refresh(); });
            content.Children.Add(_skills);
            _skills.SelectionChanged += (_, _) => ShowDetail(_skills.SelectedItem as string);
            picker.SelectedItemChanged += (_, _) => { if (picker.SelectedItem is UnitCapabilityChoice choice) ShowDetail(choice.Reference); };
            content.Children.Add(new Expander { Header = UiText.T("当前Mod能力参数与条件"), Content = _details, Margin = new(0, 10, 0, 0) });
        }
        else content.Children.Add(new Expander { Header = UiText.T("实际能力摘要"), Content = _skills, Margin = new(0, 12, 0, 0) });
        _search.TextChanged += (_, _) => { Refresh(); _scroll.ScrollToTop(); };
        _category.SelectionChanged += (_, _) => { Refresh(); _scroll.ScrollToTop(); };
        Refresh();
    }

    private static TextBlock Note(string text = "") => new() { Text = text, TextWrapping = TextWrapping.Wrap };
    private static TextBlock Heading(string title)
    {
        var header = Note(title);
        header.SetResourceReference(StyleProperty, "EditorSectionHeading");
        return header;
    }

    private Button AddButton(Panel parent, string label, Action action)
    {
        var button = new Button { Content = UiText.T(label), Margin = new(4,2,0,2), Padding = new(10,6,10,6) };
        button.Click += (_, _) =>
        {
            var previous = State;
            try { _error.Text = ""; action(); }
            catch (Exception ex) when (ex is IOException or InvalidDataException or InvalidOperationException or ArgumentException)
            {
                State = previous;
                _error.Text = UiText.T(ex.Message);
            }
        };
        parent.Children.Add(button);
        return button;
    }

    private void ShowDetail(string? reference)
    {
        var choice = _choices.FirstOrDefault(c => c.Reference == reference);
        _details.Text = choice is null ? reference : Detail(choice);
    }

    private static string Detail(UnitCapabilityChoice choice) =>
        string.Join("\n", new[] { choice.Reference, choice.Source, choice.Error,
            Local("使用对象", "Users") + " · " + choice.Users.Length + "  " + string.Join(", ", choice.Users), choice.Summary }
            .Where(s => !string.IsNullOrWhiteSpace(s)));

    private string IconName(string key) => Specialties.TryGetValue(key, out var info)
        ? Local(info.Chinese, info.English) : UiText.T(UnitCapabilities.Traits.FirstOrDefault(t => t.Specialty == key)?.Label ?? key);

    private string IconDetails(string key) => key + " · " + Local("使用单位", "Units") + " " +
        (_catalog.Icons.GetValueOrDefault(key)?.Count ?? 0) + "\n" +
        (_catalog.Declarations.TryGetValue(key, out var source) ? string.Join("\n", source)
            : Local("未找到图标声明", "No display declaration found"));

    private bool Visible(int category, bool active, params string?[] names)
    {
        int filter = _category.SelectedIndex;
        if (filter == 1 && !active || filter >= 2 && filter != category) return false;
        var search = _search.Text.Trim();
        return search.Length == 0 || names.Any(s => s?.Contains(search, StringComparison.OrdinalIgnoreCase) == true);
    }

    private StackPanel Row(string id, string label, string status, out WrapPanel buttons, Func<string>? detail = null, Action<StackPanel>? onOpen = null)
    {
        var row = new DockPanel { LastChildFill = true };
        var block = new StackPanel();
        block.Children.Add(row);
        var border = new Border { Child = block, BorderThickness = new(0,0,0,1), Padding = new(0,4,0,4) };
        border.SetResourceReference(Border.BorderBrushProperty, "BorderBrush");
        _traits.Children.Add(border);
        buttons = new WrapPanel { VerticalAlignment = VerticalAlignment.Top };
        DockPanel.SetDock(buttons, Dock.Right); row.Children.Add(buttons);
        var body = new StackPanel { Margin = new(24,6,6,8), Visibility = Visibility.Collapsed };
        block.Children.Add(body);
        var header = Note(label);
        var value = new System.Windows.Documents.Run("   ·   " + status);
        value.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty, "MutedTextBrush");
        header.Inlines.Add(value);
        var expander = new Expander { Header = header, VerticalAlignment = VerticalAlignment.Center,
            HorizontalContentAlignment = HorizontalAlignment.Stretch, Tag = id };
        expander.Expanded += (_, _) =>
        {
            body.Visibility = Visibility.Visible;
            _expanded.Add(id);
            if (detail != null) { body.Children.Add(Note(detail())); detail = null; }
            if (onOpen != null)
            {
                try { onOpen(body); }
                catch (Exception ex) when (ex is InvalidOperationException or IOException or InvalidDataException or ArgumentException)
                { body.Children.Add(Note(ex.Message)); }
                onOpen = null;
            }
        };
        expander.Collapsed += (_, _) => { body.Visibility = Visibility.Collapsed; _expanded.Remove(id); };
        row.Children.Add(expander);
        expander.IsExpanded = _expanded.Contains(id);
        return body;
    }

    private void Refresh()
    {
        _traits.Children.Clear();
        var changes = UnitCapabilities.Differences(_baseline, State)
            .Select(s => s.Replace("TerrainSpeedFactors   ", Local("地形速度表   ", "Terrain table   "))
                .Replace("OpticalStrengths/AntiRadar   ", Local("反雷达观察   ", "Anti-radar optics   "))
                .Replace("OpticalStrengths/Standard   ", Local("标准观察   ", "Standard optics   "))
                .Replace("OpticalStrengths/LowAltitude   ", Local("低空观察   ", "Low optics   "))
                .Replace("OpticalStrengths/HighAltitude   ", Local("高空观察   ", "High optics   "))
                .Replace("DeploymentShiftGRU   ", Local("部署偏移   ", "Deployment shift   "))
                .Replace("IdentifyBaseProbability   ", Local("识别基础概率   ", "Identification probability   "))
                .Replace("TimeBetweenEachIdentifyRoll   ", Local("判定间隔   ", "Roll interval   "))
                .Replace("SpecialtiesList   ", Local("显示特性   ", "Labels   "))
                .Replace("DefaultSkillList   ", Local("实际能力   ", "Abilities   "))).ToArray();
        _preview.Text = changes.Length == 0 ? Local("与正式配置一致", "No changes from source")
            : Local("当前单位的改动", "Changes to this unit") + " · " + _displayName + "\n" + string.Join("\n", changes);
        if ((_baseline.Skills.Length == 0) != (State.Skills.Length == 0))
            _preview.Text = OrderNotice() + "\n" + _preview.Text;
        _skills.ItemsSource = State.Skills;
        _icons.Text = State.Specialties.Length == 0 ? "—" : string.Join(", ", State.Specialties);
        FieldRows();
        SpecialRows();
        SystemRows();
        ReconRows();
        void Section(string title, int count)
        {
            if (_traits.Children.Count == count)
                _traits.Children.Insert(count, Heading(title));
        }

        var start = _traits.Children.Count;
        foreach (var trait in UnitCapabilities.Traits.OrderByDescending(t => State.Specialties.Contains(t.Specialty)))
        {
            var status = UnitCapabilities.Status(State, trait, _graph, FileName);
            var definitions = _choices.Where(c => trait.Skills.Any(s => "Capacite_" + s == c.Name)).ToArray();
            if (!Visible(3, status != "未添加", trait.Label, UiText.EnglishLabel(trait.Label), trait.Key, trait.Specialty,
                string.Join(" ", definitions.Select(c => c.Reference)), string.Join(" ", trait.Skills), trait.Tag, trait.Key == "gsr" ? "jammer_gsr" : null)) continue;
            Section(Local("能力配套", "Trait sets"), start);
            var unavailable = trait.Skills.Where(s => trait.Key != "sigint" || s != "sigint_feedback")
                .Where(s => definitions.Count(c => c.Name == "Capacite_" + s && c.Error == null) != 1).ToArray();
            var ok = unavailable.Length == 0 && CanEditSkills && CanEditIcons && (trait.Tag == null || !_issues.Contains("TagSet"));
            var feedback = trait.Key == "sigint" && HasAbility("sigint_feedback");
            var summary = UiText.T(status);
            if (trait.Key == "sigint" && status != "未添加")
                summary += feedback ? Local(" · 有反馈", " · With feedback") : Local(" · 无反馈", " · No feedback");
            if (trait.Key == "gsr") summary += Local(" · isGSR 会受 jammer_gsr 干扰", " · isGSR is targeted by jammer_gsr");
            if (trait.Key == "militia") summary += Local(" · 含惩罚", " · Includes penalties");
            if (definitions.Any(c => c.Error != null && State.Skills.Contains(c.Reference)))
                summary = Local("引用异常", "Reference error");
            var panel = Row(trait.Key, UiText.T(trait.Label), summary + (ok ? "" : Local(" · 受限", " · Limited")), out var buttons);
            if (trait.Key == "sigint")
            {
                var options = new WrapPanel();
                panel.Children.Add(options);
                AddButton(options, feedback ? Local("移除反馈", "Remove feedback") : Local("添加反馈", "Add feedback"),
                    () => ChangeAbility(UnitCapabilities.SignalFeedback, !feedback)).IsEnabled =
                    CanEditSkills && (feedback || HasAbility("sigint_close") && HasAbility("sigint_far") && Available("sigint_feedback"));
            }
            if (trait.Tag != null && State.Tags.Contains(trait.Tag))
            {
                var options = new WrapPanel();
                panel.Children.Add(options);
                AddButton(options, Local("移除配套并保留标签", "Remove set and keep tag"), () =>
                {
                    var tags = State.Tags;
                    State = UnitCapabilities.Toggle(State, trait, false, _graph, FileName, _choices) with { Tags = tags };
                    Refresh();
                }).IsEnabled = CanEditSkills && CanEditIcons;
            }
            DescribeTrait(panel, trait, definitions, unavailable);
            void Change(bool add)
            {
                State = UnitCapabilities.Toggle(State, trait, add, _graph, FileName, _choices);
                Refresh();
            }
            AddButton(buttons, "添加/补齐", () => Change(true)).IsEnabled = ok && status != "已配套";
            AddButton(buttons, "移除", () => Change(false)).IsEnabled = CanEditSkills && CanEditIcons && status != "未添加";
        }

        start = _traits.Children.Count;
        var keys = _catalog.Icons.Keys.Concat(_catalog.Declarations.Keys).Concat(State.Specialties)
            .Except(UnitCapabilities.Traits.Select(t => t.Specialty)).Except(["_era", "_mountaineer", "_amphibie", "_para", "_sf", "_gunship_plane", "_falseflag", "_reco"]).Except(SystemIcons)
            .OrderByDescending(State.Specialties.Contains).ThenBy(k => k);
        foreach (var key in keys)
        {
            bool active = State.Specialties.Contains(key);
            var known = Specialties.TryGetValue(key, out var info);
            if (!Visible(4, active, key, info.Chinese, info.English, info.Path)) continue;
            Section(Local("其他特性与界面声明", "Other traits and UI declarations"), start);
            bool role = _catalog.Roles.Contains(key) && !_catalog.Icons.ContainsKey(key) && !active;
            var status = role ? "UnitRole / PriceCategory" : active ? UiText.T("仅显示") :
                _catalog.Icons.ContainsKey(key) ? Local("仅可编辑显示", "Display edit only") : Local("未使用的声明", "Unused declaration");
            var hint = known && info.Path != "?" ? Local("关联配置（请单独核对）", "Related settings to check") + " · " + info.Path
                : Local("实际机制未确认，保留原值。", "Behavior unverified. Existing values are preserved.");
            Row("ui:" + key, IconName(key), status, out var buttons, () => hint + "\n" + IconDetails(key));
            if (!role && CanEditIcons)
                AddButton(buttons, active ? Local("移除图标", "Remove label") : Local("仅加图标", "Label only"),
                    () => { SetIcon(key, !active); Refresh(); });
        }

        start = _traits.Children.Count;
        foreach (var choice in _choices.OrderByDescending(c => State.Skills.Contains(c.Reference)))
        {
            var key = choice.Name.StartsWith("Capacite_", StringComparison.Ordinal) ? choice.Name[9..] : choice.Name;
            var trait = UnitCapabilities.Traits.FirstOrDefault(t => t.Skills.Contains(key));
            var cn = trait?.Label ?? Internal.GetValueOrDefault(key).Chinese ?? choice.Name;
            var en = trait != null ? UiText.EnglishLabel(cn) : Internal.GetValueOrDefault(key).English ?? choice.Name;
            bool active = State.Skills.Any(r => r == choice.Reference ||
                _graph.Resolve(FileName, choice.Reference) is {} target && UnitProjectGraph.Same(_graph.Resolve(FileName, r), target));
            if (!Visible(5, active, choice.Name, choice.Reference, cn, en, trait?.Specialty)) continue;
            Section(Local("能力定义与使用对象", "Ability definitions and users"), start);
            string label = cn == choice.Name ? cn : Local(cn, en) + " · " + key;
            var status = choice.Error != null ? Local("引用异常", "Reference error") :
                (active ? Local("已挂载 · ", "Assigned · ") : "") + Local("使用对象 ", "Users ") + choice.Users.Length;
            Row("skill:" + choice.Source + choice.Name, label, status, out var buttons, () => Detail(choice));
            if (_advanced && CanEditSkills && !active && choice.Error == null)
                AddButton(buttons, Local("挂载", "Assign"), () =>
                {
                    State = State with { Skills = [.. State.Skills, choice.Reference] };
                    Refresh();
                });
        }
        foreach (var missing in State.Skills.Where(r => _graph.Resolve(FileName, r)?.TypeName != "TCapaciteDescriptor"))
            if (Visible(5, true, missing)) _traits.Children.Add(Note(Local("未解析，保留原值", "Unresolved, preserved") + " · " + missing));
        if (_traits.Children.Count == 0 && _category.SelectedIndex != 6)
            _traits.Children.Add(Note(Local("没有匹配项", "No matches")));
    }

    private void Validate()
    {
        var body = UnitCreation.Source(_unit);
        foreach (var reference in State.Skills.Except(_baseline.Skills)) UnitCapabilities.ValidateReference(_graph, FileName, reference);
        if (!State.Skills.SequenceEqual(_baseline.Skills)) UnitCapabilities.ValidateModuleScope(body, _graph, FileName);
        AcceptReconInputs();
        State = State with { Version = State.Optics != null ? 6 : State.HasIdentification || CapabilityFields.ReconTagsChanged(_baseline.Tags, State.Tags) ? 5 :
            State.HasSystems ? 4 : State.HasSpecialFields ? 3 : State.Era != null || State.Terrain != null || _issues.Length != 0 ||
            new[] { "_era", "_mountaineer", "_falseflag", "_reco" }.Any(k => State.Specialties.Contains(k) != _baseline.Specialties.Contains(k)) ? 2 : Math.Min(5, State.Version) };
        CapabilityFields.ValidateDependencies(_graph, FileName, body, State);
        _ = UnitCapabilities.Apply(body, _baseline, State);
    }
}
