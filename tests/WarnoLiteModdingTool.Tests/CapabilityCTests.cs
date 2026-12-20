using System.IO;
using System.Windows;
using System.Windows.Controls;
using WarnoLiteModdingTool.App.Controls;
using WarnoLiteModdingTool.Core.Drafts;
using WarnoLiteModdingTool.Core.Transactions;
using WarnoLiteModdingTool.Core.Units;
using WarnoLiteModdingTool.Core.Weapons;

namespace WarnoLiteModdingTool.Tests;

internal static partial class Program
{
    private static void CapabilityCWindow(UnitCapabilitiesWindow window,TextBox search,string lang,bool advanced,
        Action layout,Action<string,string> click)
    {
        void Expand(string key)
        {
            search.Text=key;layout();
            Descendants198(window).OfType<Expander>().Single(x=>Equals(x.Tag,key)).IsExpanded=true;
            layout();
        }
        void Pick(string name)
        {
            var picker = Descendants198(window).OfType<SearchPicker>().Single(x=>x.Name==name);
            picker.SelectedItem = picker.ItemsSource!.Cast<object>().First();layout();
        }
        void Snap(string step) => Snapshot199(window,$"c-{step}-{lang}-{advanced}.png");
        var category=Descendants198(window).OfType<ComboBox>().Single(x=>x.Name=="TraitCategory");
        category.SelectedIndex=8; layout();
        Expand("_transport1");
        Pick("TransportTemplate");Snap("donor");
        click("添加运输模块","Add carrier module");
        click("关闭空运","Disable airlift");
        Assert(window.State.Carrier?.After is ["Crew"],"preserve carrier");
        search.Text="";layout();Snap("carrier");
        Expand("_canBeAirlifted");
        click("允许被空运","Allow airlift as cargo");
        Assert(window.State.AirCargo==true && window.State.Carrier!=null,"dual roles");
        Snap("passenger");
        Expand("_leader");Pick("CommanderTemplate");
        click("补齐指挥模块和标签","Complete command modules and tags");
        Assert(window.State.Command!=null && window.State.Tags.Contains("Char_CMD"),"command pairing");
        Snap("command");
        click("撤回指挥补齐","Undo commander changes");
        Assert(window.State.Command==null && window.State.Tags.Contains(UnitSystems.Air),"undo one");
        foreach (var bomb in new[]{false,true})
        {
            var root=CapabilityWeaponFixture(bomb);
            try
            {
                var (_,units,weapons)=LoadP4Async(root).GetAwaiter().GetResult();
                var unit=units.Units.Single(x=>x.Name==U1911);
                var graph=new UnitProjectGraph(root);
                var more=new UnitCapabilitiesWindow(unit,graph,UnitCapabilities.FromBody(UnitCreation.Source(unit)),weapons:weapons)
                    { Width=window.Width,Height=window.Height,ShowInTaskbar=false };
                try
                {
                    if (advanced) ((FrameworkElement)more.Content).LayoutTransform=new System.Windows.Media.ScaleTransform(1.12,1.12);
                    more.Show();
                    void Update() { more.UpdateLayout();DrainDispatcher(more.Dispatcher); }
                    Update();
                    Descendants198(more).OfType<ComboBox>().Single(x=>x.Name=="TraitCategory").SelectedIndex=9;Update();
                    Descendants198(more).OfType<Expander>().Single(x=>Equals(x.Tag,bomb?"_dive_bomber":"_smoke_launcher")).IsExpanded=true;Update();
                    if (!bomb)
                    {
                        var source=Descendants198(more).OfType<SearchPicker>().Single(x=>x.Name=="SmokeSource");
                        source.SelectedItem=source.ItemsSource!.Cast<object>().Single();Update();
                        Descendants198(more).OfType<ComboBox>().Single(x=>x.Name=="SmokeTarget").SelectedIndex=0;Update();
                    }
                    var label=bomb ? lang=="en"?"Switch to dive bombing":"切换为俯冲轰炸" : lang=="en"?"Add vehicle smoke slot":"添加车载烟幕槽";
                    var action=Descendants198(more).OfType<Button>().Single(x=>Equals(x.Content,label));
                    Assert(action.IsEnabled,"eligible weapon");
                    Snapshot199(more,$"c-{(bomb?"bomb":"smoke")}-{lang}-{advanced}.png");
                    action.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Update();
                    Assert(bomb ? more.State.Bombing!=null : more.State.Smoke!=null,"weapon UI");
                }
                finally {more.Close();}
            }
            finally {DeleteTemporaryFixture(root);}
        }
    }

    private const string Gfx = "GameData/Generated/Gameplay/Gfx/";
    private const string CModules = """
        TCommanderModuleDescriptor(),
        TInfluenceMapModuleDescriptor(InfluenceStrength = 1.0 MinimumInfluenceStrength = 1.0 StrengthDecayPerSecond = 0.01 PreventsDecayInZone = True),
        TInfluenceScoutModuleDescriptor(),
        TTransporterModuleDescriptor(TransportableTagSet = ["Crew","CanBeAirlifted"] NbSeatsAvailable = 2 LoadRadiusGRU = 70),
        """;
    private static string CapabilityCFixture(string nl = "\n")
    {
        var root = CapabilityBFixture(nl);
        var path = Path.Combine(root, Unit199Path);
        var text = File.ReadAllText(path).Replace("\"Char\",", "\"GroundUnits\", \"Char\", \"Crew\",")
            .Replace("\"Reco\",", "\"Reco\", \"Char\", \"GroundUnits\", \"Commandant\", \"Char_CMD\", \"InfmapCommander\",")
            .Replace("TVisibilityModuleDescriptor(UnitConcealmentBonus = 1.25)",
                "TTransportableModuleDescriptor(NbSeatsOccupied = 1 IsTowable = False TransportedTexture = 'keep'), TVisibilityModuleDescriptor(UnitConcealmentBonus = 1.25)")
            .Replace("TVisibilityModuleDescriptor(UnitConcealmentBonus = 2.0)", CModules + "\n        TVisibilityModuleDescriptor(UnitConcealmentBonus = 2.0)");
        File.WriteAllText(path,text.Replace("\r\n","\n").Replace("\n",nl));
        var file = Path.Combine(root,SpecialFile);
        File.WriteAllText(file,File.ReadAllText(file).Replace("EOrderType/Stop, EOrderType/UseCapacite",
            "EOrderType/Load, EOrderType/UnloadFromTransport, EOrderType/UnloadAtPosition, EOrderType/UseCapacite"));
        var icons = Path.Combine(root,"GameData/Custom/Icons.ndf");
        File.WriteAllText(icons,File.ReadAllText(icons).Replace("Descriptors = MAP [","Descriptors = MAP [" +
            string.Concat(new[]{"_transport1","_transport2","_airlift","_canBeAirlifted","_leader"}.Select(k=>$"(\"{k}\",TUnitSpecialtyDescriptor()),"))));
        File.AppendAllText(file,"\nDeck_C is TDeckDivisionRule(UnitRuleList = [TDeckUniteRule(UnitDescriptor = $/GFX/Unit/Descriptor_Unit_Test_Tank_US AvailableTransportList = [$/GFX/Unit/Descriptor_Unit_Test_Recon_SOV])])\n");
        return root;
    }

    private static async Task CapabilityCTransport()
    {
        foreach (bool create in new[]{true,false})
        {
            var root=CapabilityCFixture(create ? "\n" : "\r\n");
            try
            {
                var tablePath=Path.Combine(root,SpecialFile);
                var unitPath=Path.Combine(root,Unit199Path);
                var cut=File.ReadAllText(unitPath).IndexOf("export Descriptor_Unit_Test_Recon",StringComparison.Ordinal);
                var sourceText=File.ReadAllText(unitPath);
                File.WriteAllText(unitPath,sourceText[..cut].Replace("~/SharedOrders","~/OtherOrders")+sourceText[cut..]);
                var originalTable=File.ReadAllText(tablePath);
                var (_,data,_) = await LoadP4Async(root);
                var graph = new UnitProjectGraph(root);
                var catalog = CapabilityCatalog.For(graph);
                var tank = data.Units.First();
                var body = UnitCreation.Source(tank);
                var initial = UnitCapabilities.FromBody(body);
                var target = new UnitSystems(body);
                var donor = catalog.Systems.Commanders.Single();
                Assert(catalog.Systems.AffectedRules(tank.Name,false,[donor.Name]).Contains("Deck_C"),"transport assignment warning");
                var command = target.Template(donor.Source,donor.Systems,true,catalog);
                var carrier = target.Template(donor.Source,donor.Systems,false,catalog);
                Assert(command?.Modules.Length==3 && carrier!=null && target.HasPassenger,"same chassis templates");
                var state = initial with { Version=4, Command=command, Carrier=new([],["Crew"],carrier,CarrierOrders.Create(target,catalog)), AirCargo=true,
                    Tags=[..initial.Tags,..target.CommandTags,UnitSystems.Air], Specialties=["_transport2","_canBeAirlifted","_leader"] };
                var created = UnitCreation.New(tank,data,[]) with { Capabilities=state };
                var op = create ? UnitCreation.Operation(tank,created) : UnitCapabilities.Operation(tank,state);
                var path = Path.Combine(root,Unit199Path);
                var original = File.ReadAllText(path);
                using var store = new DraftStore(root);await store.LoadAsync();await store.UpsertAsync(op);
                Assert((await store.LoadAsync()).Document.SchemaVersion==14,"v14 reopen");
                var service = new UnitTransactionService();
                var plan=await service.PrepareApplyAsync(root,store.Operations);
                Assert(File.ReadAllText(path)==original,"preview only");
                if (!create)
                {
                    File.AppendAllText(tablePath,"\n// stale\n");
                    await TestAssert.ThrowsAsync<TransactionValidationException>(()=>service.CommitApplyAsync(plan,store),"order table changed after preview");
                    Assert(File.ReadAllText(path)==original,"no partial carrier write");
                    File.WriteAllText(tablePath,originalTable);
                    plan=await service.PrepareApplyAsync(root,store.Operations);
                }
                var result=await service.CommitApplyAsync(plan,store);
                var (_,after,_) = await LoadP4Async(root);
                var current=UnitCreation.Source(after.Units.Single(u=>u.Name==op.ObjectName));
                var check=new UnitSystems(current);
                Assert(check.Valid==check.Unlock && check.Valid!=target.Valid && check.CanLoad(CapabilityCatalog.For(new(root))) &&
                    File.ReadAllText(tablePath).StartsWith(originalTable),"private command copy");
                Assert(check.CommandComplete && check.Platform=="Char" && check.HasPassenger && check.Seats==2 &&
                    check.Tags.Contains(UnitSystems.Air) && check.Whitelist is ["Crew"] && current.Contains("TransportedTexture = 'keep'") &&
                    current.Contains("UnitRole = 'armor'"),"command and dual transport");
                var before=UnitCapabilities.FromBody(current);
                var off=before with {Version=4,AirCargo=false,Tags=before.Tags.Where(t=>t!=UnitSystems.Air).ToArray()};
                var kept=new UnitSystems(UnitCapabilities.Apply(current,before,off));
                Assert(kept.HasPassenger && kept.HasTransport && !kept.Tags.Contains(UnitSystems.Air),"passenger only");
                var helo=new UnitSystems(current.Replace("TLandMovementModuleDescriptor","THelicopterMovementModuleDescriptor")
                    .Replace("\"Char\"","\"Helo\"").Replace("'Char_CMD'","'Helo_CMD'").Replace("'Commandant',",""));
                Assert(helo.CommandComplete && !helo.CommandTags.Contains("Commandant"),"heli command branch");
                Assert(UnitCreation.Source(after.Units.Single(u=>u.Name==donor.Name))==graph.Body(donor.Source),"donor intact");
                await service.CommitRestoreAsync(service.PrepareRestore(root,result.BackupId));
                Assert(File.ReadAllText(path)==original && File.ReadAllText(tablePath)==originalTable,"transport restore");
            }
            finally { DeleteTemporaryFixture(root); }
        }
    }

    private static string CapabilityWeaponFixture(bool bomb)
    {
        var root=StructureFixture();
        var weapons=Path.Combine(root,Gfx+"WeaponDescriptor.ndf");
        var ammo=Path.Combine(root,Gfx+"Ammunition.ndf");
        var path=Path.Combine(root,Unit199Path);
        const string orders="TOrderConfigModuleDescriptor(ValidOrders = ~/Orders), TOrderableModuleDescriptor(UnlockableOrders = ~/Orders), ";
        const string shared="TTagsModuleDescriptor(TagSet = ['GroundUnits','Vehicule']), TUnitUIModuleDescriptor(SpecialtiesList = []), ";
        var layout=bomb ? "TAirplaneModuleDescriptor(), TGenericMovementModuleDescriptor(PathfindType = $/Pathfind/PathfindTypes/Flying), AirplaneMovementDescriptor(AttackStrategiesDescriptorsSortedByPriority = [DogfightAttackStrategyDescriptor, /* keep */ BombAttackStrategyDescriptor, DiveAttackStrategyDescriptor]), " : "TLandMovementModuleDescriptor(), ";
        File.WriteAllText(path,File.ReadAllText(path).Replace("ModulesDescriptors = [ ","ModulesDescriptors = [ "+shared+orders+layout));
        File.WriteAllText(Path.Combine(root,Gfx+"TestCapabilities.ndf"),"""
            Orders is [EOrderType/AirplaneAttack, EOrderType/AirplaneShoot, EOrderType/ShootDefensiveSmoke,]
            BombAttackStrategyDescriptor is TBombAttackStrategyDescriptor()
            DiveBombAttackStrategyDescriptor is TDiveBombAttackStrategyDescriptor()
            UnitSpecialties is TUnitSpecialtiesContainer(Descriptors = MAP [
                ("_dive_bomber",TUnitSpecialtyDescriptor()),
                ("_level_bomber",TUnitSpecialtyDescriptor()),
                ("_smoke_launcher",TUnitSpecialtyDescriptor()),
            ])
            export Descriptor_Smoke_Fumi_smoke_grenade is TEntityDescriptor
            (
                ModulesDescriptors = [TSmokeModuleDescriptor(),]
            )
            """);
        if (bomb)
        {
            File.WriteAllText(weapons,File.ReadAllText(weapons).Replace("TTurretTwoAxisDescriptor","TTurretBombardierDescriptor"));
            File.WriteAllText(ammo,File.ReadAllText(ammo).Replace("PhysicalDamages = 10.0","ProjectileType = EProjectileType/Bombe PhysicalDamages = 10.0"));
        }
        else
        {
            var text=File.ReadAllText(weapons);
            int at=text.IndexOf("export WeaponDescriptor_P4_Other",StringComparison.Ordinal);
            File.WriteAllText(weapons,text[..at]+text[at..].Replace("TTurretUnitDescriptor","TTurretTwoAxisDescriptor")
                .Replace("Ammo_P4_Shared",UnitSystems.SmokeAmmo));
            File.AppendAllText(ammo,"\nexport "+UnitSystems.SmokeAmmo+" is TAmmunitionDescriptor\n(\n DescriptorId = GUID:{40000000-0000-0000-0000-000000000099}\n SmokeDescriptor = $/GFX/Weapon/Descriptor_Smoke_Fumi_smoke_grenade\n PhysicalDamages = 0.0\n ShotsCountPerSalvo = 1\n AffichageMunitionParSalve = 1\n)\n");
        }
        return root;
    }

    private static async Task CapabilityCBomb()
    {
        var root=CapabilityWeaponFixture(true);
        try
        {
            var (_,units,_) = await LoadP4Async(root);
            var unit=units.Units.Single(u=>u.Name==U1911);
            var body=UnitCreation.Source(unit);
            var systems=new UnitSystems(body);
            var initial=UnitCapabilities.FromBody(body);
            var choice=systems.SwitchBomb()!;
            var state=initial with { Version=4,Bombing=choice,Specialties=["_dive_bomber"] };
            var service=new UnitTransactionService();
            using var store=new DraftStore(root);await store.LoadAsync();await store.UpsertAsync(UnitCapabilities.Operation(unit,state));
            var plan=await service.PrepareApplyAsync(root,store.Operations);
            var applied=await service.CommitApplyAsync(plan,store);
            var (_,after,_)=await LoadP4Async(root);
            var actual=UnitCreation.Source(after.Units.Single(u=>u.Name==U1911));
            Assert(actual.Contains("/* keep */ DiveBombAttackStrategyDescriptor, DiveAttackStrategyDescriptor") &&
                actual.Contains("_dive_bomber"),"in-place replacement");
            await service.CommitRestoreAsync(service.PrepareRestore(root,applied.BackupId));
            const string dog="DogfightAttackStrategyDescriptor", dive="DiveAttackStrategyDescriptor", level=UnitSystems.Level;
            string old=dog+", /* keep */ "+level+", "+dive;
            foreach(var sequence in new[]{old,level+", "+dive,level+", "+dog+", "+dive,level})
            {
                var input=body.Replace(old,sequence);
                var bomb=new UnitSystems(input).SwitchBomb();
                Assert(bomb!=null && UnitCapabilities.Apply(input,initial,state with {Bombing=bomb,Specialties=[]})==
                    input.Replace(level,UnitSystems.Dive),"four level orders");
            }
            foreach(var sequence in new[]{dive,level+", "+UnitSystems.Dive,level+", Custom(Guid = 42)"})
                Assert(new UnitSystems(body.Replace(old,sequence)).SwitchBomb()==null,"custom or dual strategy");
            var file=Path.Combine(root,Gfx+"Ammunition.ndf");
            File.WriteAllText(file,File.ReadAllText(file).Replace("EProjectileType/Bombe","EProjectileType/Obus"));
            await TestAssert.ThrowsAsync<TransactionValidationException>(()=>service.PrepareApplyAsync(root,[UnitCapabilities.Operation(unit,state)]),"no suitable bomb");
        }
        finally {DeleteTemporaryFixture(root);}
    }

    private static async Task CapabilityCSmoke()
    {
        var root=CapabilityWeaponFixture(false);
        try
        {
            var (_,units,data)=await LoadP4Async(root);
            var unit=units.Units.Single(u=>u.Name==U1911);
            var graph=new UnitProjectGraph(root);
            var donor=CapabilityCatalog.For(graph).Systems.Units.Single(u=>u.Name=="Descriptor_Unit_P4_Three");
            var source=donor.Systems.Loadout(graph,Unit199Path).Single();
            var target=new UnitSystems(UnitCreation.Source(unit)).Loadout(graph,Unit199Path).First();
            Assert(source.Smoke && !target.Smoke,"validated smoke chain");
            var initial=UnitCapabilities.FromBody(UnitCreation.Source(unit));
            var smoke=UnitSystems.PrepareSmoke(graph,data,unit,target,donor,source);
            var invalid=WeaponStructure.Copy(smoke.Plan);
            invalid.Boxes["b:0"]++;
            await TestAssert.ThrowsAsync<TransactionValidationException>(()=>Task.Run(()=>UnitSystems.ValidateSmoke(graph,Unit199Path,new(true,invalid))),"unrelated box protected");
            var state=initial with {Version=4,Smoke=smoke,Specialties=["_smoke_launcher"]};
            using var store=new DraftStore(root);await store.LoadAsync();await store.UpsertAsync(UnitCapabilities.Operation(unit,state));
            var service=new UnitTransactionService();
            var plan=await service.PrepareApplyAsync(root,store.Operations);
            Assert(plan.Files.Count>=2,"one draft includes weapon and unit");
            var result=await service.CommitApplyAsync(plan,store);
            var (_,changed,weapons)=await LoadP4Async(root);
            var other=changed.Units.Single(u=>u.Name=="Descriptor_Unit_P4_Two");
            var selected=changed.Units.Single(u=>u.Name==U1911);
            Assert(other.Weapons.Single()==W1911 && selected.Weapons.Single()!=W1911 && weapons.Weapon(W1911)!.Mounts.Count==2,"shared weapon isolated");
            var after=new UnitProjectGraph(root);
            var mount=new UnitSystems(UnitCreation.Source(selected)).Loadout(after,Unit199Path).Single(m=>m.Smoke);
            var remove=UnitCapabilities.FromBody(UnitCreation.Source(selected)) with
                { Version=4, Smoke=UnitSystems.PrepareSmoke(after,weapons,selected,mount),Specialties=[] };
            await store.UpsertAsync(UnitCapabilities.Operation(selected,remove));
            var last=await service.CommitApplyAsync(await service.PrepareApplyAsync(root,store.Operations),store);
            var (_,removed,_)=await LoadP4Async(root);
            Assert(new UnitSystems(UnitCreation.Source(removed.Units.Single(u=>u.Name==U1911))).Loadout(new(root),Unit199Path).Count==2,"only smoke removed");
            await service.CommitRestoreAsync(service.PrepareRestore(root,last.BackupId));
            await service.CommitRestoreAsync(service.PrepareRestore(root,result.BackupId));
            Assert((await LoadP4Async(root)).Item3.Weapon(W1911)!.Mounts.Count==2,"smoke restore");
        }
        finally {DeleteTemporaryFixture(root);}
    }
}
