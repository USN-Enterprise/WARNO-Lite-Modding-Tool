using System.Windows;
using System.Windows.Controls;
using WarnoLiteModdingTool.Core.Units;
using WarnoLiteModdingTool.Core.Weapons;
using static WarnoLiteModdingTool.App.Controls.CapabilityNames;

namespace WarnoLiteModdingTool.App.Controls;

public sealed partial class UnitCapabilitiesWindow
{
    private static readonly string[] SystemIcons = ["_transport1","_transport2","_airlift","_canBeAirlifted","_leader","_dive_bomber","_level_bomber","_smoke_launcher"];
    private readonly UnitSystems _systems;
    private readonly WeaponWorkspaceData? _weapons;
    private readonly Action<Window>? _openSlots;
    private readonly IReadOnlyList<SystemMount> _loadout = [];
    private readonly string? _loadoutIssue;
    private UnitSystemIndex Index => _catalog.Systems;
    private bool Label(string key) => State.Specialties.Contains(key);
    private static string Yes(bool value) => value ? Local("有","Yes") : Local("无","No");

    private void SystemRows()
    {
        var start = _traits.Children.Count;
        void Add(int category, string key, string title, string status, bool active, string extra, Action<StackPanel> open, params string[] keys)
        {
            var icons = keys.Prepend(key).ToArray();
            if (!Visible(category,active || icons.Any(Label),extra,title,string.Join(" ", icons.Select(k =>
                k+" "+Specialties[k].Chinese+" "+Specialties[k].English+" "+Specialties[k].Path)))) return;
            if (_traits.Children.Count == start)
                _traits.Children.Add(Heading(category == 8 ? Local("运输与指挥","Transport & command") : Local("轰炸与烟幕","Bombing & smoke")));
            var labels = icons.Where(Label).Select(IconName).ToArray();
            if (labels.Length > 0) status += " · " + string.Join(", ",labels);
            Row(key,title,status,out _,onOpen:open);
        }
        var carrier = State.Carrier?.After ?? _systems.Whitelist;
        Add(8,"_transport1", Local("载具 · 可装载的对象","Carrier · permitted passengers"),
            carrier == null ? "—" : string.Join(", ",carrier), _systems.HasTransport || carrier != null,
            "载具 白名单 运输 空运 NbSeatsAvailable " + string.Join(" ",carrier ?? []), CarrierRow,"_transport2","_airlift");
        Add(8,"_canBeAirlifted", Local("乘员 · 可搭乘的载具","Passenger · compatible carriers"),
            _systems.HasPassenger ? Local("占座 ","Seats used ") + _systems.Occupied + " · " + Local("可空运 ","Airlift ") + Yes(State.Tags.Contains(UnitSystems.Air)) : "—",
            _systems.HasPassenger || State.Tags.Contains(UnitSystems.Air),"乘员 运输 NbSeatsOccupied IsTowable",PassengerRow);
        Add(8,"_leader",IconName("_leader"), State.Command != null ? Local("已补齐","Completed") :
            _systems.CommandComplete ? Local("已配套","Configured") : _systems.HasCommandPart ? Local("配置不完整","Incomplete") : "—",
            _systems.HasCommandPart || State.Command != null,"Helo_CMD Vehicule_CMD Infanterie_CMD Char_CMD Commandant TInfluenceScoutModuleDescriptor",CommandRow);
        start = _traits.Children.Count;
        var bomb = State.Bombing?.After ?? _systems.Strategies.FirstOrDefault(s => s is UnitSystems.Dive or UnitSystems.Level);
        Add(9,"_dive_bomber",Local("投弹策略","Bombing strategy"),bomb ?? "—",bomb != null,"AirplaneAttack AirplaneShoot 投弹 " +
            string.Join(" ",_systems.Strategies),BombRow,"_level_bomber");
        Add(9,"_smoke_launcher",IconName("_smoke_launcher"),_loadoutIssue != null ? Local("结构受限","Limited") :
            Local("车载挂载 ","Vehicle mounts ") + (_loadout.Count(m => m.Smoke) + (State.Smoke == null ? 0 : State.Smoke.Add ? 1 : -1)),
            _loadout.Any(m=>m.Smoke) || State.Smoke != null,"烟雾 " + UnitSystems.SmokeAmmo,SmokeRow);
    }

    private void Details(Panel panel,string title,Func<string> build)
    {
        var more = new Expander { Header = title, Margin = new(0,5,0,2) };
        more.Expanded += (_,_) => more.Content ??= Note(build());
        panel.Children.Add(more);
    }

    private void DisplayOptions(Panel panel,params string[] keys)
    {
        var line = new WrapPanel { Margin = new(0,4,0,2) };
        panel.Children.Add(Note(Local("仅修改显示","Display only")));
        foreach (var key in keys)
        {
            bool present = Label(key);
            AddButton(line,(present ? "− " : "+ ") + IconName(key),() =>
            {
                SetIcon(key,!present);
                Refresh();
            }).IsEnabled = KnownIcon(key);
        }
        panel.Children.Add(line);
        Details(panel,Local("图标来源","Display sources"),()=>string.Join("\n",keys.Select(IconDetails)));
    }

    private void OrderCheck(Panel panel,params string[] keys)
    {
        var note = Note(string.Join("   ",keys.Select(k => (_systems.HasOrders(_catalog,k) ? "✓ " :
            State.Carrier?.Orders?.Added.Contains(k) == true ? "+ " : "— ") + k)));
        panel.Children.Add(note);
        Details(panel,Local("命令表与使用单位","Orders and users"),OrderDetails);
    }

    private void Impacts(Panel panel,IEnumerable<string> tags)
    {
        var decks = Index.Decks(_unit.Name);
        var filters = Index.Filters(tags);
        Details(panel, Local("相关师和卡组引用 ","Division and deck references ") + decks.Length +
            Local(" · 能力目标过滤 "," · Target filters ") + filters.Length, () => string.Join("\n",decks.Concat(filters)));
        panel.Children.Add(Note(Local("仅提示潜在影响，不改变师、卡组和战略编组。","Review potential impacts. Divisions, decks and strategic packs stay unchanged.")));
    }

    private void MatchList(Panel panel,bool carrier,string[] initial,string[] desired,int seats)
    {
        var before = Index.Matches(_unit.Name,carrier,initial,carrier ? _systems.Seats : seats);
        var after = Index.Matches(_unit.Name,carrier,desired,seats);
        var added = after.Except(before).ToArray();
        var removed = before.Except(after).ToArray();
        var rules = Index.AffectedRules(_unit.Name,carrier,added.Concat(removed));
        if (rules.Length > 0)
            Details(panel, Local("需复核的运输分配 · ","Review transport assignments · ") + rules.Length,()=>string.Join("\n",rules));
        Details(panel,Local("按座位与标签匹配的候选 ","Candidates by seat count and tags ") + after.Length +
            $"  ·  +{added.Length}  −{removed.Length}",() => string.Join("\n",added.Select(x=>"+ "+x).Concat(removed.Select(x=>"− "+x)).Concat(after.Except(added))));
    }

    private sealed record TemplateChoice(string Name,ModuleTemplate Template,UnitSystems Systems);
    private void Templates(Panel panel,bool command)
    {
        var choices = (command ? Index.Commanders : Index.Carriers).Where(u => u.Name != _unit.Name)
            .Select(u => (Unit:u, Template:_systems.Template(u.Source,u.Systems,command,_catalog)))
            .Where(p=>p.Template != null).Select(p=>new TemplateChoice(p.Unit.Name,p.Template!,p.Unit.Systems)).ToArray();
        if (choices.Length == 0)
        {
            panel.Children.Add(Note(Local("没有可安全使用的同平台参照，请核对模块和命令。","No compatible template. Check platform, modules and orders.")));
            return;
        }
        var orders = command ? null : CarrierOrders.Create(_systems,_catalog);
        if (orders != null) panel.Children.Add(Note(Local("复制命令表，仅给本单位增加","Copy orders for this unit only and add") +
            " · " + string.Join(", ",orders.Added)));
        var picker = new SearchPicker { Name = command ? "CommanderTemplate" : "TransportTemplate", ItemsSource = choices,
            DisplayMemberPath="Name", Placeholder=Local("选择同平台参照单位","Choose a reference unit on this platform"),Margin=new(0,5,0,4) };
        panel.Children.Add(picker);
        var preview = Note();
        panel.Children.Add(preview);
        var line = new WrapPanel();
        panel.Children.Add(line);
        var apply = AddButton(line, command ? Local("补齐指挥模块和标签","Complete command modules and tags") :
            orders == null ? Local("添加运输模块","Add carrier module") : Local("添加运输模块并复制命令表","Add carrier and copy orders"),() =>
        {
            if (picker.SelectedItem is not TemplateChoice chosen) return;
            if (command)
                State = State with { Version=4, Command=chosen.Template, Tags=[..State.Tags, .._systems.CommandTags.Except(State.Tags)] };
            else State = State with { Version=4, Carrier=new([],chosen.Systems.Whitelist!,chosen.Template,orders) };
            Refresh();
        });
        apply.IsEnabled=false;
        picker.SelectedItemChanged += (_,_) =>
        {
            if (picker.SelectedItem is not TemplateChoice selected) return;
            preview.Text = command ? selected.Systems.CommandDetail + "\n+ " + string.Join(", ",_systems.CommandTags.Except(State.Tags)) :
                selected.Systems.Summary(UnitSystems.Transport);
            apply.IsEnabled=true;
        };
    }

    private void CarrierRow(StackPanel panel)
    {
        var change = State.Carrier;
        var allowed = change?.After ?? _systems.Whitelist;
        var source = change?.Template is {} t ? new UnitSystems(_graph.Document(_graph.RequireObject(t.File,t.Unit))) : _systems;
        OrderCheck(panel,_systems.Helo ? ["Load","UnloadFromTransport","UnloadAtPosition","Land"] : ["Load","UnloadFromTransport","UnloadAtPosition"]);
        panel.Children.Add(Note(Local("白名单控制可装载的对象。运输图标编号不代表座位数。","The whitelist controls boarding. Transport label numbers do not indicate seats.")));
        if (change?.Orders is {} orders)
            panel.Children.Add(Note(Local("独立命令表","Private order table") + " · " + orders.Reference));
        if (allowed != null && source.Seats > 0)
        {
            panel.Children.Add(Note("NbSeatsAvailable · " + source.Seats + "    LoadRadiusGRU · " + (source.Value(UnitSystems.Transport,"LoadRadiusGRU") ?? "—")));
            Details(panel,Local("原始装卸参数","Original loading and unloading parameters"),()=>source.Summary(UnitSystems.Transport));
            var line = new WrapPanel();
            panel.Children.Add(line);
            void Select(string[] next)
            {
                if (next.Length == 0) throw new InvalidOperationException(Local("至少保留一个允许标签。","Keep at least one permitted tag."));
                if (next.Except(_systems.Whitelist ?? []).Any() && !_systems.CanLoad(_catalog) && change?.Orders == null) throw UnitSystems.Invalid("Load / Unload");
                State = State with { Version=4, Carrier=_systems.Whitelist?.SequenceEqual(next)==true ? null :
                    new(_systems.Whitelist ?? [],next,change?.Template,change?.Orders) };
                Refresh();
            }
            AddButton(line,Local("编辑白名单","Edit whitelist"),() =>
            {
                var dlg = new UnitSelectionWindow(_catalog.TransportTags.Order().Select(k=>(k,k)),allowed)
                    { Owner=this,Title=Local("可装载的标签","Permitted passenger tags") };
                if (dlg.ShowDialog()==true) Select(allowed.Where(dlg.SelectedIds.Contains).Concat(dlg.SelectedIds.Except(allowed)).ToArray());
            });
            bool air = allowed.Contains(UnitSystems.Air);
            if (air || _systems.Helo && _catalog.TransportTags.Contains(UnitSystems.Air))
                AddButton(line,air ? Local("关闭空运","Disable airlift") : Local("允许空运","Allow airlift"),
                    () => Select(air ? allowed.Where(x=>x!=UnitSystems.Air).ToArray() : [..allowed,UnitSystems.Air]))
                    .IsEnabled=air ? allowed.Length>1 : _systems.CanLoad(_catalog) || change?.Orders != null;
            MatchList(panel,true,_systems.Whitelist ?? [],allowed,source.Seats);
        }
        else if (_systems.CanReceiveCarrier) Templates(panel,false);
        else panel.Children.Add(Note(Local("未找到可编辑的载具白名单和座位数。","No editable carrier list and seat count.")));
        if (change != null) AddButton(panel,Local("撤回载具修改","Undo carrier changes"),()=>
        {
            if (change.Orders?.Added.Contains("Load") == true && State.AirCargo == true)
                throw new InvalidOperationException(Local("请先撤回依赖装载命令的乘员修改。","Undo the passenger change that requires Load first."));
            State=State with { Carrier=null }; Refresh();
        });
        Impacts(panel,(allowed ?? []).Concat(_systems.Whitelist ?? []));
        DisplayOptions(panel,"_transport1","_transport2","_airlift");
    }

    private void PassengerRow(StackPanel panel)
    {
        OrderCheck(panel,"Load");
        if (_systems.HasPassenger && _systems.Occupied > 0 && _systems.HasTags && !_issues.Contains("TagSet"))
        {
            panel.Children.Add(Note(_systems.Summary(UnitSystems.Passenger)));
            bool air = State.Tags.Contains(UnitSystems.Air);
            var line = new WrapPanel(); panel.Children.Add(line);
            AddButton(line,air ? Local("取消可被空运","Disable airlift eligibility") : Local("允许被空运","Allow airlift as cargo"),() =>
            {
                var tags = State.Tags.Where(t=>t!=UnitSystems.Air).ToList();
                if (!air)
                {
                    int at = Array.IndexOf(_baseline.Tags,UnitSystems.Air);
                    tags.Insert(at < 0 ? tags.Count : Math.Min(tags.Count,at),UnitSystems.Air);
                }
                State=State with { Version=4,AirCargo=_baseline.Tags.Contains(UnitSystems.Air)==!air ? null : !air,Tags=tags.ToArray() };
                Refresh();
            }).IsEnabled = air || (_systems.HasOrders(_catalog,"Load") || State.Carrier?.Orders?.Added.Contains("Load")==true) && _catalog.TransportTags.Contains(UnitSystems.Air);
            MatchList(panel,false,_baseline.Tags,State.Tags,_systems.Occupied);
            Impacts(panel,[UnitSystems.Air]);
        }
        else panel.Children.Add(Note(Local("缺少可确认的乘员模块、占座数或标签。","Requires a passenger module, seat usage and tags.")));
        DisplayOptions(panel,"_canBeAirlifted");
    }

    private void CommandRow(StackPanel panel)
    {
        var projected = State.Command == null ? _systems : new UnitSystems(_systems.Patch(UnitCreation.Source(_unit),State));
        panel.Children.Add(Note(projected.CommandDetail));
        panel.Children.Add(Note("TagSet · " + string.Join("  ",_systems.CommandTags.Select(t=>(State.Tags.Contains(t)?"✓ ":"— ")+t))));
        Impacts(panel,_systems.CommandTags);
        if (State.Command is {} change)
        {
            panel.Children.Add(Note(Local("参照单位","Reference unit") + " · " + change.Unit));
            AddButton(panel,Local("撤回指挥补齐","Undo commander changes"),() =>
            {
                var extra = _systems.CommandTags.Except(_baseline.Tags).ToHashSet();
                State=State with { Command=null,Tags=State.Tags.Where(t=>!extra.Contains(t)).ToArray() };
                Refresh();
            });
        }
        else if (_systems.CommandComplete) panel.Children.Add(Note(Local("保留原有指挥模块和标签。仅移除图标不会取消指挥。","Existing command modules and tags are preserved. Removing the label retains command.")));
        else if (_systems.CommandCompatible && !_issues.Contains("TagSet")) Templates(panel,true);
        else panel.Children.Add(Note(Local("平台或现有指挥分支不明确，请核对移动模块和标签。","Check movement and tags. No unique compatible command branch.")));
        DisplayOptions(panel,"_leader");
    }

    private void BombRow(StackPanel panel)
    {
        OrderCheck(panel,"AirplaneAttack","AirplaneShoot");
        var bomb = State.Bombing;
        panel.Children.Add(Note(string.Join("\n",_systems.Strategies.Select((s,i) => $"{i+1}. " + (bomb?.Index==i ? bomb.After : s)))));
        panel.Children.Add(Note(Local("只替换投弹项，保留顺序。普通 Dive 不代表可投弹。","Only the bombing entry changes. Dive alone does not enable bombing.")));
        foreach (var m in _loadout.Where(m=>m.Bomb)) panel.Children.Add(Note(m.Label));
        Details(panel,Local("策略定义与全部挂载","Strategy definitions and mounts"),()=>string.Join("\n",_systems.Strategies
            .Concat([UnitSystems.Dive,UnitSystems.Level]).Distinct().Select(s=>UnitSystems.Strategy(_graph,s) is {} o
                ? o.RelativeSourceFile + "\n" + _graph.Body(o) : s).Concat(_loadout.Select(m=>m.Label))));
        if (bomb != null)
            AddButton(panel,Local("撤回策略切换","Undo strategy switch"),()=>{State=State with { Bombing=null };Refresh();});
        else if (_systems.SwitchBomb() is {} choice)
        {
            try
            {
                _systems.RequireBomb(_graph,FileName,_catalog);
                var line = new WrapPanel(); panel.Children.Add(line);
                AddButton(line,choice.After==UnitSystems.Dive ? Local("切换为俯冲轰炸","Switch to dive bombing") :
                    Local("切换为水平轰炸","Switch to level bombing"),() =>
                {
                    State=State with { Version=4, Bombing=choice };
                    Refresh();
                });
            }
            catch (InvalidOperationException ex) { panel.Children.Add(Note(_loadoutIssue ?? ex.Message)); }
        }
        else panel.Children.Add(Note(Local("需要明确的固定翼和单一已知投弹策略。保留自定义优先级。","Requires a fixed-wing aircraft with one known bombing strategy. Custom priorities are preserved.")));
        DisplayOptions(panel,"_dive_bomber","_level_bomber");
    }

    private sealed record SmokeSource(SystemUnit Unit,SystemMount Mount)
    {
        public string Name => Unit.Name;
        public string Detail => Mount.Label;
    }

    private SmokeSource[]? _smokeSources;
    private IEnumerable<SmokeSource> SmokeSources()
    {
        foreach (var u in Index.Units.Where(u=>u.Name!=_unit.Name && u.Systems.Land && u.Systems.SmokeOrders(_catalog)))
        {
            IReadOnlyList<SystemMount> mounts;
            try { mounts = u.Systems.Loadout(_graph,u.Source.RelativeSourceFile); }
            catch (InvalidOperationException) { continue; }
            foreach (var m in mounts.Where(m=>m.Smoke && m.Salves>0)) yield return new(u,m);
        }
    }

    private void SmokeRow(StackPanel panel)
    {
        OrderCheck(panel,"ShootDefensiveSmoke","ShootOnPositionSmoke","ShootOnPositionWithoutCorrectionSmoke");
        panel.Children.Add(Note(Local("只修改本单位的烟幕槽。保留命令、共享弹药和其他烟雾武器。","Only this unit’s launcher slot changes. Orders, shared ammo and other smoke weapons stay intact.")));
        var smoke = _loadout.Where(m=>m.Smoke).ToArray();
        foreach (var m in smoke) panel.Children.Add(Note(m.Label+"\n"+m.Entity+"\nEffectTag · "+(m.Effect??"—")+"    HideInInterface · "+(m.Hidden??"—")));
        if (_loadoutIssue!=null) panel.Children.Add(Note(_loadoutIssue));
        if (_loadout.Any(m=>m.Ammo==UnitSystems.SmokeAmmo && !m.Smoke))
            panel.Children.Add(Note(Local("车载烟幕弹药的烟雾实体无法唯一确认。","Vehicle smoke ammo has no verified smoke entity.")));
        if (_loadout.Count>0)
            Details(panel,Local("全部挂载与烟雾引用","All mounts and smoke references"),
                ()=>string.Join("\n",_loadout.Select(m=>m.Label+" · "+(m.Entity??"—"))));
        if (State.Smoke is {} change)
        {
            panel.Children.Add(Note(change.Add ? "+ " + change.Plan.Added.Single().SourceUnit + " → " + change.Plan.Added.Single().VisualMount :
                "− " + change.Plan.Removed.Single()));
            AddButton(panel,Local("撤回烟幕修改","Undo smoke changes"),()=>{ State=State with {Smoke=null}; Refresh(); });
        }
        else
        {
            if (_weapons != null && _systems.Land && smoke is [var mount])
                AddButton(panel,Local("移除车载烟幕槽","Remove vehicle smoke slot"),() =>
                {
                    State=State with { Version=4,Smoke=UnitSystems.PrepareSmoke(_graph,_weapons,_unit,mount) };
                    Refresh();
                });
            else if (_weapons != null && _systems.Land && _loadout.Count>0 && _systems.SmokeOrders(_catalog) &&
                !_loadout.Any(m=>m.Ammo==UnitSystems.SmokeAmmo))
            {
                var sources = (_smokeSources ??= SmokeSources().ToArray()).Where(s=>_loadout.Any(t=>t.Type==s.Mount.Type)).ToArray();
                var picker = new SearchPicker { Name="SmokeSource", ItemsSource=sources,DisplayMemberPath="Name",SecondaryMemberPath="Detail",
                    Placeholder=Local("选择烟幕挂载来源","Choose a launcher source"),Margin=new(0,5,0,4) };
                var target = new ComboBox { Name="SmokeTarget",DisplayMemberPath="MountLabel",Margin=new(0,4,0,4) };
                panel.Children.Add(picker);
                panel.Children.Add(Note(Local("复用本单位已有的表现挂点","Reuse a visual mount on this unit")));
                panel.Children.Add(target);
                var info = Note();
                panel.Children.Add(info);
                var apply=AddButton(panel,Local("添加车载烟幕槽","Add vehicle smoke slot"),() =>
                {
                    if (picker.SelectedItem is not SmokeSource donor || target.SelectedItem is not SystemMount visual) return;
                    State=State with { Version=4,Smoke=UnitSystems.PrepareSmoke(_graph,_weapons,_unit,visual,donor.Unit,donor.Mount) };
                    Refresh();
                });
                apply.IsEnabled=false;
                picker.SelectedItemChanged+=(_,_)=>target.ItemsSource=picker.SelectedItem is SmokeSource choice ?
                    _loadout.Where(m=>m.Type==choice.Mount.Type).ToArray() : null;
                target.SelectionChanged+=(_,_) =>
                {
                    apply.IsEnabled=target.SelectedItem!=null;
                    info.Text=target.SelectedItem is SystemMount selected ? selected.Label : "";
                };
                if (sources.Length==0) panel.Children.Add(Note(Local("没有同类炮塔的烟幕来源。","No matching turret has a launcher source.")));
            }
            else panel.Children.Add(Note(Local("请先核对地面平台、唯一烟幕槽、命令及表现挂点。","Check ground movement, slot identity, orders and visual mounts.")));
            if (_openSlots!=null)
            {
                panel.Children.Add(Note(Local("武器槽编辑器的修改单独保存。","The slot editor saves changes separately.")));
                AddButton(panel,Local("打开武器槽编辑器","Open weapon slot editor"),()=>_openSlots(this));
            }
        }
        DisplayOptions(panel,"_smoke_launcher");
    }
}
