using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using WarnoLiteModdingTool.App.Controls;
using WarnoLiteModdingTool.App.Localisation;
using WarnoLiteModdingTool.Core.Drafts;
using WarnoLiteModdingTool.Core.Transactions;
using WarnoLiteModdingTool.Core.Units;

namespace WarnoLiteModdingTool.Tests;

internal static partial class Program
{
    private static void CapabilityBWindow(UnitCapabilitiesWindow window, TextBox search, string language, bool advanced,
        Action layout, Action<string,string> click)
    {
        void Expand(string key)
        {
            Descendants198(window).OfType<Expander>().Single(x=>Equals(x.Tag,key)).IsExpanded=true;
            layout();
        }
        void Snap(string part) => Snapshot199(window, $"b-{part}-{language}-{advanced}.png");
        var category = Descendants198(window).OfType<ComboBox>().Single(x=>x.Name=="TraitCategory");
        category.SelectedIndex = 2; layout();
        Expand("_amphibie");
        click("启用两栖并显示","Enable amphibious");
        Assert(window.State.Movement!.After.Amphibious,"movement toggle");
        Snap("move");
        click("撤回","Undo");
        Assert(!window.HasChanges, "undo movement");
        category.SelectedIndex=7; layout();
        Expand("_para");
        var input = Descendants198(window).OfType<TextBox>().Single(x=>x.Name=="ShiftValue");
        input.Text="250.5";
        click("设置距离","Set distance");
        Assert(window.State.Deployment?.After=="250.5","set distance");
        click("仅加图标","Label only");
        click("仅移除图标","Remove label only");
        Assert(window.State.Deployment != null && !window.State.Specialties.Contains("_para"),"preserve shift");
        Snap("shift");
        search.Text="_sf"; layout();
        Expand("_sf");
        var picker = Descendants198(window).OfType<ComboBox>().Single(x=>x.Name=="ExperiencePicker");
        picker.SelectedItem=picker.Items.Cast<UnitChoice>().Single(c=>c.RawValue==SpecialXp);
        layout();
        click("切换经验路线","Switch route");
        Assert(window.State.Experience?.After == SpecialXp && !window.State.Specialties.Contains("_sf"),"switch without label");
        Snap("xp");
        search.Text = "UAV"; layout(); Expand("UAV");
        click("挂载能力","Assign ability");
        Assert(window.State.Skills.Length == 1 && window.State.Specialties.Length == 0, "only ability");
        Snap("order");
        click("卸下能力","Unassign");
        category.SelectedIndex=3; search.Text="SIGINT"; layout(); Expand("sigint");
        click("添加/补齐",UiText.T("添加/补齐"));
        click("添加反馈","Add feedback");
        Assert(window.State.Skills.Length==3,"optional feedback");
        click("移除反馈","Remove feedback");
        Assert(window.State.Skills.Length==2,"optional feedback removed");
        Snap("sigint");
        click("撤回此项","Undo this trait");
        Assert(window.State.Skills.Length == 0 && window.State.Experience != null, "undo one without resetting other fields");
        search.Text="gsr"; layout(); Expand("gsr");
        click("添加/补齐",UiText.T("添加/补齐"));
        Assert(window.State.Tags.Contains("isGSR"), "interference");
        Snap("gsr");
        click("移除配套并保留标签","Remove set and keep tag");
        Assert(window.State.Tags.Contains("isGSR") && window.State.Skills.Length == 0, "preserve tag");
        click("撤回此项","Undo this trait");
        category.SelectedIndex = 7; search.Text = "gunship"; layout(); Expand("gunship_plane");
        Assert(!Descendants198(window).OfType<Button>().Any(b => Equals(b.Content,"配套能力、标签和图标") ||
            Equals(b.Content,"Add ability, tag and label")), "not a fixed wing");
        search.Text = "Artillerie"; layout(); Expand("Artillerie_tag_on_shoot");
        click("挂载能力","Assign ability");
        Assert(window.State.Skills.Single().EndsWith("Artillerie_tag_on_shoot"),"signature");
        Snap("signature");
    }

    private const string SpecialXp = "~/ExperienceLevelsPackDescriptor_XP_pack_SF_v2";
    private const string SpecialFile = "GameData/Custom/Movement.ndf";
    private static string CapabilityBFixture(string nl = "\n")
    {
        var root = CapabilityFixture(nl);
        var path = Path.Combine(root, Unit199Path);
        string Modules = string.Join(nl + "        ", new[] {
            "TOrderConfigModuleDescriptor(ValidOrders = ~/SharedOrders),",
            "TOrderableModuleDescriptor(UnlockableOrders = ~/SharedOrders),",
            "TExperienceModuleDescriptor(ExperienceLevelsPackDescriptor = ~/XP_Base),",
            "TTypeUnitModuleDescriptor" });
        File.WriteAllText(path, File.ReadAllText(path)
            .Replace("TTypeUnitModuleDescriptor", Modules)
            .Replace("MaxSpeedInKmph = 65", "PathfindType = $/Pathfind/PathfindTypes/Vehicle MaxSpeedInKmph = 65")
            .Replace("MaxAccelerationGRU = 18.0", "UnitMovingType = EUnitMovingType/Wheel TerrainSpeedFactors = ~/HovercraftTerrainSpeedFactors MaxAccelerationGRU = 18.0"));
        string Pack(string name) => "export " + name + " is TExperienceLevelsPackDescriptor(ExperienceLevelsDescriptors = [" +
            string.Concat(Enumerable.Repeat("TExperienceLevelDescriptor(ThresholdAdditionalValue = 0 LevelEffectsPacks = []),", 4)) + "])\n";
        File.WriteAllText(Path.Combine(root,SpecialFile), """
            export PathfindTypes is TBaseClass
            (
                export AmphibiousVehicle is 1
                export Vehicle is 3
            )
            SharedOrders is [EOrderType/Stop, EOrderType/UseCapacite,]
            OtherOrders is [EOrderType/Stop,]
            HovercraftTerrainSpeedFactors is TRTTIGameplayTerrainSpeedFactors(SpeedFactorPerTerrainType = MAP [])
            Factor is TObject()
            unnamed TInitialisationGameDistanceUnits(LBUToGRUConversionFactor = 2.5)
            """ + "\n" + Pack("XP_Base") + Pack(SpecialXp[2..]));
        var icons = Path.Combine(root, "GameData/Custom/Icons.ndf");
        File.WriteAllText(icons, File.ReadAllText(icons).Replace("Descriptors = MAP [", "Descriptors = MAP [" +
            string.Concat(new[] { "_amphibie","_sf","_para","_gunship_plane" }.Select(k => $"(\"{k}\", TUnitSpecialtyDescriptor()),"))));
        File.AppendAllText(Path.Combine(root,"GameData/Generated/Gameplay/Gfx/CapaciteList.ndf"),
            string.Concat(new[] { "gunship_plane","UAV","Artillerie_tag_on_shoot" }.Select(k =>
                $"export Capacite_{k} is TCapaciteDescriptor(SelfEffect = ~/UnitEffect_Custom AllowedTargetTags = ['TargetOnly'])\n")));
        return root;
    }

    private static UnitCapabilityState SpecialState(UnitRecord unit)
    {
        var body = UnitCreation.Source(unit);
        var fields = new CapabilityFields(body);
        var movement = fields.Movement!;
        return UnitCapabilities.FromBody(body) with
        {
            Version = 3, Specialties = ["_para","_sf","_amphibie"],
            Movement = new(movement, movement.Opposite()!),
            Deployment = new(fields.Deployment, "777.25"), Experience = new(fields.Experience, SpecialXp)
        };
    }

    private static async Task CapabilityBTransaction()
    {
        foreach (var nl in new[] { "\r\n", "\n" })
        {
            var root = CapabilityBFixture(nl);
            try
            {
                var (_, data, _) = await LoadP4Async(root);
                var tank = data.Units.First();
                var scout = data.Units.Last();
                var path = Path.Combine(root, Unit199Path);
                var original = File.ReadAllText(path);
                var special = SpecialState(tank);
                var direct = UnitCapabilities.Operation(tank, special);
                var insert = UnitCapabilities.Operation(scout, UnitCapabilities.FromBody(UnitCreation.Source(scout)) with
                    { Version = 3, Deployment = new(null,"314.0") });
                var raw = CreateFieldDraft(tank,tank.Field("deployment.shift")!, "777.25", "777.25");
                using var store = new DraftStore(root); await store.LoadAsync();
                await store.ApplyBatchAsync([insert,direct,raw],[]);
                Assert((await store.LoadAsync()).Document.SchemaVersion == 13 && store.Operations.Count == 3, "v13 roundtrip");
                var service = new UnitTransactionService();
                var plan = await service.PrepareApplyAsync(root, [raw,insert]);
                Assert(plan.Operations.Count == 3 && File.ReadAllText(path) == original, "merge same draft with field, preview only");
                var result = await service.CommitApplyAsync(plan,store);
                var text = File.ReadAllText(path);
                Assert(text.Contains("WheelAmphibious") && text.Contains("PathfindTypes/AmphibiousVehicle") &&
                    text.Contains("HovercraftTerrainSpeedFactors") && text.Contains("DeploymentShiftGRU = 777.25") &&
                    text.Contains("DeploymentShiftGRU = 314.0") && text.Contains(SpecialXp) && text.Contains("UnitRole = 'armor'") &&
                    !text.Contains("noSIGINT") && !text.Replace(nl, "").Contains('\n'), "pair, custom distance, optional insert, SF exceptions, line endings");
                var (_, check, _) = await LoadP4Async(root);
                Assert(check.Units.First().Field("experience.type")!.RawValue == SpecialXp &&
                    check.Units.Last().Field("deployment.shift")!.RawValue == "314.0", "field reread");
                await service.CommitRestoreAsync(service.PrepareRestore(root,result.BackupId));
                Assert(File.ReadAllText(path) == original, "restore exact");
            }
            finally { DeleteTemporaryFixture(root); }
        }
    }

    private static async Task CapabilityBVariants()
    {
        var root = CapabilityBFixture();
        try
        {
            var (_, data, _) = await LoadP4Async(root);
            var graph = new UnitProjectGraph(root);
            var catalog = CapabilityCatalog.For(graph);
            var tank = data.Units.First();
            var body = UnitCreation.Source(tank);
            var fields = new CapabilityFields(body);
            Assert(!fields.FixedWing && fields.ValidOrders == fields.UnlockableOrders &&
                catalog.Order(fields.ValidOrders) is { Allows:true, Users:2 } &&
                catalog.Order("$/Unknown/SharedOrders").Allows == null && catalog.DistanceScale == 2.5, "shared order diagnostics");
            Assert(MovementPair.HasPathTypes(graph) && fields.Movement!.Opposite()!.Opposite() == fields.Movement &&
                new MovementPair(MovementPair.Prefix+"Vehicle","EUnitMovingType/Track").Opposite()!.Type.EndsWith("TrackAmphibious") &&
                new MovementPair(MovementPair.Prefix+"Vehicle","EUnitMovingType/WheelAmphibious").Opposite() == null, "movement pairs");
            var baseline = UnitCapabilities.FromBody(body);
            var choices = UnitCapabilities.Choices(graph,Unit199Path);
            UnitCapabilityState Set(UnitCapabilityState state,UnitTrait trait,bool add=true) =>
                UnitCapabilities.Toggle(state,trait,add,graph,Unit199Path,choices);
            UnitTrait Trait(string key) => UnitCapabilities.Traits.Single(t=>t.Key==key);
            var gsr = Set(baseline,Trait("gsr"));
            Assert(gsr.Tags.Except(baseline.Tags).SequenceEqual(["isGSR"]) && !gsr.Tags.Contains("reco_radar"),"only GSR interference tag");
            var broken = gsr with { Skills = ["$/Wrong/Capacite_sigint_feedback"] };
            Assert(UnitCapabilities.Status(broken,Trait("sigint"),graph,Unit199Path) == "自定义或无法判断","unresolved feedback preserved");
            await TestAssert.ThrowsAsync<TransactionValidationException>(()=>Task.FromResult(Set(broken,Trait("sigint"),false)), "no partial removal of unresolved feedback");
            var teachers = Set(Set(gsr,Trait("instructor_inf")),Trait("instructor_tnk"));
            Assert(Set(teachers,Trait("instructor_tnk"),false).Specialties.Contains("_instructor"), "shared instructor label");
            var both = Set(Set(gsr,Trait("ifv_provider")),Trait("ifv_receiver"));
            var provider = Set(both,Trait("ifv_receiver"),false);
            Assert(provider.Specialties.Contains("_ifv") && !provider.Tags.Contains("Infanterie_IFV") &&
                UnitCapabilities.Status(provider,Trait("ifv_receiver")) == "未添加","independent IFV roles");
            var sig = Set(provider,Trait("sigint"));
            Assert(!sig.Skills.Any(s=>s.EndsWith("sigint_feedback")) && UnitCapabilities.SameLists(Set(sig,Trait("sigint")),sig), "optional feedback");
            var feedback = Set(sig,UnitCapabilities.SignalFeedback);
            Assert(feedback.Skills.Length==sig.Skills.Length+1 && UnitCapabilities.SameLists(Set(feedback,Trait("sigint")),feedback), "retain explicit feedback");
            var uav = Set(Set(feedback,UnitCapabilities.Drone),UnitCapabilities.Signature);
            Assert(uav.Specialties.SequenceEqual(feedback.Specialties) && uav.Tags.SequenceEqual(feedback.Tags) &&
                choices.Single(c=>c.Name=="Capacite_UAV").Filters.Single().Contains("TargetOnly"),"no fake icons or target tags");
            var plane = body.Replace("TLandMovementModuleDescriptor","AirplaneMovementDescriptor")
                .Replace("TTypeUnitModuleDescriptor","TAirplaneModuleDescriptor(), TTypeUnitModuleDescriptor")
                .Replace("PathfindTypes/Vehicle","PathfindTypes/Flying").Replace("MaxSpeedInKmph = 65","Strategy = ~/CustomBomb");
            Assert(new CapabilityFields(plane).FixedWing && UnitCapabilities.Apply(plane,baseline,Set(baseline,UnitCapabilities.Gunship))
                .Contains("Strategy = ~/CustomBomb"),"preserve strategy");
            var mismatched = body.Replace("UnlockableOrders = ~/SharedOrders","UnlockableOrders = ~/OtherOrders");
            var different = new CapabilityFields(mismatched);
            Assert(different.UnlockableOrders != different.ValidOrders, "separate orders");
            var empty = Set(gsr,Trait("gsr"),false);
            Assert(empty.Skills.Length == 0 && UnitCapabilities.Apply(mismatched,baseline,gsr).Contains("UnlockableOrders = ~/OtherOrders"),"first/last leaves orders");
            var stale = SpecialState(tank) with { Movement = new(fields.Movement!,fields.Movement!) };
            await TestAssert.ThrowsAsync<TransactionValidationException>(()=>Task.FromResult(UnitCapabilities.Apply(body,baseline,stale)), "reject mismatched chassis");
        }
        finally { DeleteTemporaryFixture(root); }
    }

    private static async Task CapabilityBCreation()
    {
        var root = CapabilityBFixture();
        try
        {
            var (_,data,_) = await LoadP4Async(root);
            var tank = data.Units.First();
            var state = SpecialState(tank);
            using var store = new DraftStore(root); await store.LoadAsync();
            var service = new UnitTransactionService();
            var creation = UnitCreation.New(tank,data,[]) with { Capabilities = state };
            var create = UnitCreation.Operation(tank,creation);
            await store.UpsertAsync(create);
            Assert((await store.LoadAsync()).Document.SchemaVersion==13,"nested schema");
            var plan = await service.PrepareApplyAsync(root,store.Operations);
            var result = await service.CommitApplyAsync(plan, store);
            var (_, updated, _) = await LoadP4Async(root);
            var clone = UnitCreation.Source(updated.Units.Single(u=>u.Name==creation.Id));
            Assert(clone.Contains("UNITE_"+creation.Id["Descriptor_Unit_".Length..]) && clone.Contains("WheelAmphibious")
                && clone.Contains(SpecialXp) && clone.Contains("777.25"),"created identity and fields");
            await service.CommitRestoreAsync(service.PrepareRestore(root,result.BackupId));
            var op = UnitCapabilities.Operation(tank,state);
            var conflict = CreateFieldDraft(tank,tank.Field("deployment.shift")!,"20","20.0");
            await store.ApplyBatchAsync([op,conflict],store.Operations.Select(o=>o.Id).ToArray());
            await TestAssert.ThrowsAsync<TransactionValidationException>(()=>service.PrepareApplyAsync(root,[op]),"conflicting scalar");
            await store.ApplyBatchAsync([op],[conflict.Id]);
            var file = Path.Combine(root,SpecialFile);
            File.AppendAllText(file, "\nexport PathfindTypes is TBaseClass()\n");
            await TestAssert.ThrowsAsync<TransactionValidationException>(()=>service.PrepareApplyAsync(root,[op]),"ambiguous inline enum");
        }
        finally { DeleteTemporaryFixture(root); }
    }
}
