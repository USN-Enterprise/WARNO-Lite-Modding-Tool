using System.Windows;
using System.Windows.Controls;
using WarnoLiteModdingTool.Core.Units;
using static WarnoLiteModdingTool.App.Controls.CapabilityNames;

namespace WarnoLiteModdingTool.App.Controls;

public sealed partial class UnitCapabilitiesWindow
{
    private ReconRules? _rules;
    private SystemUnit[]? _peers;
    private string? _radarInput, _distanceInput;
    private string? _lastPeer;
    private string? Platform => CapabilityFields.ReconPlatform(_systems);

    private SystemUnit[] ReconPeers => _peers ??= Platform is not {} platform ? [] :
        Index.Units.Where(u => u.Name != _unit.Name && CapabilityFields.ReconPlatform(u.Systems) == platform &&
            (u.Systems.Tags.Contains("Reco") || u.Systems.Tags.Contains(platform + "_Reco") ||
             u.Systems.Value("TUnitUIModuleDescriptor","UnitRole")?.Trim('\'', '"') == "reco"))
            .OrderBy(u => u.Name).ToArray();

    private string ThreatStatus()
    {
        if (ReconIssue(UnitSystems.Threat) != null) return Local("共享或未解析","Shared or unresolved");
        if (_systems.MissingThreat) return Local("无直接模块","No direct module");
        return _systems.Dangerousness ?? Local("结构多义或非常量","Ambiguous or nonliteral");
    }

    private void ThreatEvidence(Panel panel)
    {
        var value = ThreatStatus();
        panel.Children.Add(Note(Local("自动选靶 · 威胁值  ","Auto-targeting · threat  ") + value));
        panel.Children.Add(Note(Local("假旗的设计效果是在多个目标中最后被选中。原版假旗步兵均缺少威胁模块，载具也可能天然缺少。缺失不按 0 处理。",
            "False flag units are intended to be targeted last. Stock false flag infantry lack the threat module, as do many vehicles. Missing values are not treated as zero.")));
        panel.Children.Add(Note(Local("图标和信号情报过滤分别设置。保留原威胁配置，选靶效果仍待实测。",
            "Set the label and SIGINT filter separately. Threat settings are preserved pending in-game tests.")));
        Details(panel, Local("威胁模块与同平台对照","Threat module and platform comparison"), () =>
        {
            var labels = _catalog.Icons.GetValueOrDefault("_falseflag") ?? [];
            var peers = Index.Units.Where(u => Platform != null && CapabilityFields.ReconPlatform(u.Systems) == Platform).ToArray();
            string Stats(bool flag)
            {
                var units = peers.Where(u => labels.Contains(u.Name) == flag).ToArray();
                return (flag ? Local("有假旗图标","Labeled") : Local("无假旗图标","Unlabeled")) +
                    $"  {units.Length}   ·   " + Local("无直接模块 ","No direct module ") + units.Count(u => u.Systems.MissingThreat);
            }
            return UnitSystems.Threat + " · " + value + "\n" + (ReconIssue(UnitSystems.Threat) ?? _systems.Summary(UnitSystems.Threat)) +
                "\n" + (Platform == null ? Local("平台未确认","Unknown platform") : Platform + "\n" + Stats(true) + "\n" + Stats(false));
        });
    }

    private void Ratings(Panel panel)
    {
        var rules = _rules ??= ReconRules.Read(_graph);
        var plane = State.Tags.Contains("Avion_Reco");
        var general = State.Tags.Contains("Reco");
        var air = plane || !general && Platform == "Avion";
        var tag = air ? "Avion_Reco" : "Reco";
        var axis = air ? "high" : "standard";
        var raw = ReconValue("recon.optics." + axis);
        var markers = air ? rules.Air : rules.Ground;
        var armory = air ? rules.AirArmory : rules.GroundArmory;
        var unavailable = Local("规则缺失或不支持","Unavailable rules");
        string result;
        if (plane && general || !_systems.HasTags || _issues.Contains("TagSet"))
            result = Local("标签缺失或分支多义","Missing or ambiguous tags");
        else if (!State.Tags.Contains(tag)) result = Local("缺少 ","Missing ") + tag;
        else if (!CapabilityFields.Number(raw,out _)) result = Local("观察值不可读","Optics unavailable");
        else if (markers == null) result = unavailable;
        else result = markers.Match(raw) switch
        {
            "#RECO1" => Local("良好","Good") + " #RECO1",
            "#RECO2" => Local("极佳","Very good") + " #RECO2",
            "#RECO3" => Local("非凡","Exceptional") + " #RECO3",
            _ => Local("未达最低门槛","Below threshold")
        };
        var tier = armory == null ? unavailable : armory.Match(raw) ?? "—";
        var summary = Note(Local("战场标记  ","Battlefield marker  ") + result + Local("   ·   军械库档位  ","   ·   Armory band  ") + tier);
        summary.Name = "ReconRating";
        panel.Children.Add(summary);
        Details(panel, Local("评级条件与项目来源","Rating criteria and project sources"), () =>
        {
            string Table(ReconScale? scale) => scale == null ? unavailable : scale.File + "\n" + string.Join("   ",scale.Bands.Select(b=>b.ToString()));
            return tag + " + " + (air ? "HighAltitude" : "Standard") + "  " + (raw ?? "—") +
                "\n" + Table(markers) + "\n" + Table(armory) + "\n" +
                Local("按静态值计算。开局部署、临时效果和实际探测距离分别判断。",
                    "Static values only. Deployment, temporary effects and actual spotting range are separate.");
        });
    }

    private void AcceptReconInputs()
    {
        AcceptIdentification();
        if (_radarInput != null)
        {
            if (!UnitSystems.OpticalNumber(_radarInput))
                throw new InvalidOperationException(Local("反雷达观察须为非负数字。","Enter non-negative anti-radar optics."));
            SetOptic(UnitSystems.AntiRadar,_radarInput);
        }
        AcceptDistance();
    }

    private void AcceptDistance()
    {
        if (_distanceInput != null)
        {
            if (_unit.Field("deployment.shift") is not {} field ||
                !UnitValueConverter.TryFormatTarget(field,_distanceInput,out _,out var raw,out _) || !UnitSystems.OpticalNumber(raw))
                throw new InvalidOperationException(Local("请输入非负的部署距离。","Enter a non-negative deployment distance."));
            State = State with { Deployment = raw == _fields.Deployment ? null : new(_fields.Deployment,raw) };
        }
    }

    private void SetOptic(string key, string target)
    {
        if (_pending.ContainsKey(key) || _systems.Optic(key) is not {} before || !UnitSystems.OpticalNumber(target))
            throw new InvalidOperationException(Local("观察字段不可写或已有独立草稿。","Optics unavailable or edited in another draft."));
        var values = new Dictionary<string,CapabilityValue>(State.Optics ?? []);
        if (target == before) values.Remove(key);
        else values[key] = new(before,target);
        State = State with { Version = 6, Optics = values.Count == 0 ? null : values };
    }

    private void Radar(Panel panel)
    {
        if (_systems.Optic(UnitSystems.AntiRadar) is not {} original)
        {
            if (_systems.HasRadarEntry) panel.Children.Add(Note(Local("反雷达观察多义或非常量，保留原值。",
                "Ambiguous or nonliteral anti-radar optics. Keeping the original value.")));
            return;
        }
        var line = new WrapPanel();
        var label = Note(Local("反雷达观察","Anti-radar optics"));
        label.VerticalAlignment = VerticalAlignment.Center;
        line.Children.Add(label);
        var input = new TextBox { Name = "AntiRadar", Width=105, Margin=new(8,2,6,2),
            Text = _radarInput ?? State.ChangeFor(UnitSystems.AntiRadar)?.After ?? original, ToolTip = "EOpticalStrength/AntiRadar" };
        input.TextChanged += (_,_) => _radarInput = input.Text;
        line.Children.Add(input);
        var set = AddButton(line,Local("设置反雷达观察","Set anti-radar optics"),() =>
        {
            if (!UnitSystems.OpticalNumber(input.Text))
                throw new InvalidOperationException(Local("请输入非负观察强度。","Enter non-negative optics."));
            SetOptic(UnitSystems.AntiRadar,input.Text);
            _radarInput = null;
            Refresh();
        });
        if (State.Edits(UnitSystems.AntiRadar)) AddButton(line,Local("还原反雷达","Reset anti-radar"),() =>
        {
            _radarInput = null;
            SetOptic(UnitSystems.AntiRadar, original);
            Refresh();
        });
        panel.Children.Add(line);
        if (ReconIssue(UnitSystems.Scanner) is {} issue)
        {
            set.IsEnabled = input.IsEnabled = false;
            panel.Children.Add(Note(issue));
        }
    }

    private void DeploymentOptions(Panel panel)
    {
        bool airborne = Label("_para");
        var title = Local("前置部署","Forward deployment") + " · " +
            (airborne ? Local("已有伞兵图标","Airborne label present") : Local("初始部署距离","Initial deployment distance"));
        var content = new StackPanel();
        var expander = new Expander { Name="ReconDeployment", Header=title, Content=content, Margin=new(0,5,0,2) };
        panel.Children.Add(expander);
        if (State.Deployment != null)
        {
            var reset = new WrapPanel();
            AddButton(reset,Local("撤回部署距离","Reset recon distance"), () =>
            {
                _distanceInput = null;
                State = State with { Deployment = null };
                Refresh();
            });
            content.Children.Add(reset);
        }
        if (Platform is null or "Avion")
        {
            content.Children.Add(Note(Local("固定翼或平台未确认，保留现有部署配置。","Existing deployment is preserved for aircraft or unknown platforms.")));
            return;
        }
        if (!CanChange(content,"deployment.shift",_shiftIssue) || _unit.Field("deployment.shift") == null) return;
        content.Children.Add(Note(Local("侦察和伞兵共用一个偏移值。只替换初始部署距离，保留图标和角色。",
            "Shared with airborne deployment. This replaces the distance without stacking or changing labels and role.")));
        var groups = ReconPeers.Select(u => (Unit:u, Raw:u.Systems.Value("TDeploymentShiftModuleDescriptor","DeploymentShiftGRU"),
                Para:_catalog.Icons.GetValueOrDefault("_para")?.Contains(u.Name) == true))
            .Where(x => UnitSystems.OpticalNumber(x.Raw)).GroupBy(x => (x.Raw,x.Para))
            .OrderByDescending(g => g.Key.Para == airborne).ThenByDescending(g => g.Count()).ToArray();
        var presets = groups.Select(g => new UnitChoice((g.Key.Para ? Local("伞兵侦察","Airborne recon") : Local("普通侦察","Recon")) +
            " · " + Distance(g.Key.Raw) + "  × " + g.Count(), g.Key.Raw!)).ToArray();
        var line = new WrapPanel();
        var input = new TextBox { Name="ReconDistance", Text=_distanceInput ?? State.Deployment?.After ?? _fields.Deployment ?? "",
            Width=155, Margin=new(0,2,6,2) };
        input.TextChanged += (_,_) => _distanceInput = input.Text;
        if (presets.Length != 0)
        {
            var picker = new ComboBox { Name="ReconShiftPicker", ItemsSource=presets, DisplayMemberPath="Display", Margin=new(0,4,0,4) };
            var examples = Note(Local("选择同平台距离或直接输入 GRU。","Pick a distance on this platform or enter GRU."));
            picker.SelectionChanged += (_,_) =>
            {
                if (picker.SelectedItem is not UnitChoice selected) return;
                input.Text = selected.RawValue;
                examples.Text = string.Join(", ", groups[picker.SelectedIndex].Take(3).Select(x=>x.Unit.Name));
            };
            content.Children.Add(picker);
            content.Children.Add(examples);
        }
        else content.Children.Add(Note(Local("无同平台距离样本，可自定义。","No same-platform distances. Enter a custom value.")));
        line.Children.Add(input);
        line.Children.Add(new TextBlock { Text="GRU", VerticalAlignment=VerticalAlignment.Center });
        AddButton(line,Local("设置部署距离","Set recon distance"),() =>
        {
            _distanceInput = input.Text;
            AcceptDistance();
            _distanceInput = null;
            Refresh();
        });
        content.Children.Add(line);
    }

    private void ProfileOptions(Panel panel)
    {
        var content = new StackPanel();
        var expander = new Expander { Header=Local("选用同平台侦察参数","Use a recon profile from this platform"),
            Name="ReconProfiles", Content=content, Margin=new(0,5,0,2) };
        panel.Children.Add(expander);
        if (ReconPeers.Length == 0)
        {
            content.Children.Add(Note(Local("未找到其他同平台侦察单位。","No other recon units on this platform.")));
            return;
        }
        var picker = new SearchPicker { Name="ReconPeer", ItemsSource=ReconPeers, DisplayMemberPath="Name",
            Placeholder=Local("按单位名搜索参照","Search reference units"), Margin=new(0,4,0,4) };
        content.Children.Add(picker);
        content.Children.Add(Note(Local("勾选需要的参数。只复制所选数值，保留反雷达观察、视野、隐蔽、部署及标签。",
            "Select values to copy. Anti-radar, vision, concealment, deployment and tags stay unchanged.")));
        var opticsIssue = ReconIssue(UnitSystems.Scanner);
        var idIssue = ReconIssue(CapabilityFields.IdentificationModule);
        bool separate = _pending.Keys.Any(k => k.StartsWith("recon.optics.",StringComparison.Ordinal));
        if (separate) content.Children.Add(Note(Local("已有观察强度草稿，请在单位页调整。","Edit pending optics on the unit page.")));
        if (opticsIssue != null) content.Children.Add(Note(opticsIssue));
        var options = new WrapPanel();
        content.Children.Add(options);
        var choices = new List<(CheckBox Box, Action<string> Set, Func<UnitSystems,string?> Source, string Label, string? Current, bool Allowed)>();
        void Option(string label, string? current, bool allowed, Func<UnitSystems,string?> source, Action<string> set)
        {
            var box = new CheckBox { Content=label, Margin=new(0,5,15,4), IsEnabled=false };
            choices.Add((box,set,source,label,current,allowed));
            options.Children.Add(box);
        }
        foreach (var (key,label) in new[] { ("recon.optics.standard",Local("标准观察","Standard optics")),
                     ("recon.optics.low",Local("低空观察","Low optics")), ("recon.optics.high",Local("高空观察","High optics")) })
            Option(label,ReconValue(key),!separate && opticsIssue == null && _systems.Optic(key) != null,
                s=>s.Optic(key),raw=>SetOptic(key,raw));
        string? Roll(UnitSystems s, bool probability)
        {
            var raw = s.Value(CapabilityFields.IdentificationModule,probability ? "IdentifyBaseProbability" : "TimeBetweenEachIdentifyRoll");
            return CapabilityFields.ValidIdentification(raw,probability) ? raw : null;
        }
        Option(Local("识别概率","Probability"),_probabilityInput ?? Probability,idIssue == null && Roll(_systems,true) != null,
            s=>Roll(s,true), raw=>_probabilityInput=raw);
        Option(Local("判定间隔","Interval"),_intervalInput ?? Interval,idIssue == null && Roll(_systems,false) != null,
            s=>Roll(s,false), raw=>_intervalInput=raw);
        var line = new WrapPanel();
        content.Children.Add(line);
        var use = AddButton(line,Local("采用勾选参数","Use checked values"),() =>
        {
            if (picker.SelectedItem is not SystemUnit peer) return;
            foreach (var choice in choices.Where(x => x.Box.IsChecked == true && x.Box.IsEnabled))
                choice.Set(choice.Source(peer.Systems)!);
            AcceptIdentification();
            _probabilityInput = _intervalInput = null;
            Refresh();
        });
        use.IsEnabled = false;
        foreach (var item in choices)
            item.Box.Click += (_,_) => use.IsEnabled = choices.Any(x => x.Box.IsEnabled && x.Box.IsChecked == true);
        picker.SelectedItemChanged += (_,_) =>
        {
            use.IsEnabled = false;
            var peer = picker.SelectedItem as SystemUnit;
            _lastPeer = peer?.Name;
            foreach (var item in choices)
            {
                var target = peer == null ? null : item.Source(peer.Systems);
                item.Box.IsChecked = false;
                item.Box.IsEnabled = item.Allowed && target != null && target != item.Current;
                item.Box.Content = item.Label + "   " + (item.Current ?? "—") + " → " + (target ?? "—");
            }
        };
        if (_lastPeer != null) picker.SelectedItem = ReconPeers.FirstOrDefault(u => u.Name == _lastPeer);
    }
}
