using System.IO;
using System.Windows;
using System.Windows.Controls;
using WarnoLiteModdingTool.App.Controls;
using WarnoLiteModdingTool.Core.Drafts;
using WarnoLiteModdingTool.Core.Transactions;
using WarnoLiteModdingTool.Core.Units;

namespace WarnoLiteModdingTool.Tests;

internal static partial class Program
{
    private const string RatingFile = "GameData/Custom/Rating.ndf";

    private static string RatingRules()
    {
        string Branch(string tag, string axis, string name) => $$"""
            TAllUnitMatchers(Matchers = [
                TTagsMatcher(Tags=['{{tag}}']),
                TOpticalStrengthUnitMatcher(OpticalStrengthType=EOpticalStrength/{{axis}} Operator=ComparisonOperator_MoreOrEqual OpticalValue=<Min{{name}}VisionValue>),
            ] + (<HasMaxVision> ? [TOpticalStrengthUnitMatcher(OpticalStrengthType=EOpticalStrength/{{axis}} Operator=ComparisonOperator_StrictlyLess OpticalValue=<Max{{name}}VisionValue>)] : [])),
            """;
        return $$"""
            template RecoUnitMatcherTemplate [
                HasMaxVision: bool = True,
                MinGroundVisionValue: int = 0,
                MaxGroundVisionValue: int = 0,
                MinAerialVisionValue: int = 0,
                MaxAerialVisionValue: int = 0,
            ] is TAnyUnitMatchers(Matchers=[
                {{Branch("Reco","Standard","Ground")}}
                {{Branch("Avion_Reco","HighAltitude","Aerial")}}
            ])
            Custom is TUICommonUnitNameResources(UnitMatchersForTFS = [
                ('#RECO1', RecoUnitMatcherTemplate(MinGroundVisionValue=2500 MaxGroundVisionValue=3000 MinAerialVisionValue=5300 MaxAerialVisionValue=10600)),
                ('#RECO2', RecoUnitMatcherTemplate(MinGroundVisionValue=3000 MaxGroundVisionValue=7300 MinAerialVisionValue=10600 MaxAerialVisionValue=13250)),
                ('#RECO3', RecoUnitMatcherTemplate(HasMaxVision=False MinGroundVisionValue=7300 MinAerialVisionValue=13250)),
            ])
            Rating is TWargameTunableConstante(
                PaliersDOptiqueGRU = MAP [(0,'Local1'),(2555,'Local2'),(2999,'Local3'),]
                PaliersDOptiqueDAltitudeGRU = MAP [(0,'Base'),(5301,'Sky1'),(10601,'Sky2'),]
            )
            """;
    }

    private static async Task CapabilityDRatings()
    {
        var root = CapabilityDFixture();
        try
        {
            var graph = new UnitProjectGraph(root);
            var rules = ReconRules.Read(graph);
            Assert(rules.Ground?.Match("2499")==null && rules.Ground?.Match("2500")=="#RECO1" &&
                rules.Ground.Match("3000")=="#RECO2" && rules.Ground.Match("7300")=="#RECO3","custom ground thresholds");
            Assert(rules.Air?.Match("10599")=="#RECO1" && rules.Air.Match("10600")=="#RECO2" &&
                rules.AirArmory?.Match("10600")=="Sky1" && rules.AirArmory.Match("10601")=="Sky2","independent air boundaries");
            Assert(rules.GroundArmory?.Match("3000")=="Local3","local armory");
            var path = Path.Combine(root,RatingFile);
            foreach (var changed in new[] { RatingRules().Replace("MaxGroundVisionValue=3000","MaxGroundVisionValue=2999"),
                RatingRules().Replace("ComparisonOperator_StrictlyLess","ComparisonOperator_LessOrEqual"),
                RatingRules().Replace("['Reco']","['Manual']"), "" })
            {
                File.WriteAllText(path,changed);
                Assert(ReconRules.Read(new(root)).Ground==null,"do not guess unknown rules");
            }
            File.WriteAllText(path,RatingRules());
            File.WriteAllText(Path.Combine(root,"GameData/Custom/Other.ndf"),RatingRules());
            Assert(ReconRules.Read(new(root)) == new ReconRules(null,null,null,null),"ambiguous tables");
            var (_,data,_) = await LoadP4Async(root);
            var body = UnitCreation.Source(data.Units.First());
            Assert(new UnitSystems(body).Dangerousness=="-6" && new UnitSystems(UnitCreation.Source(data.Units.Last())).MissingThreat,"preserve signed and absent threats");
            Assert(new UnitSystems(body.Replace("Dangerousness = -6","Dangerousness = 1 Dangerousness = 2")).Dangerousness==null,"ambiguous threat");
        }
        finally { DeleteTemporaryFixture(root); }
    }

    private static async Task CapabilityDOptics()
    {
        foreach (var create in new[] { false,true })
        {
            var root=CapabilityDFixture(create ? "\n" : "\r\n");
            try
            {
                var (_,data,_) = await LoadP4Async(root);
                var unit = data.Units.First();
                var file = Path.Combine(root,Unit199Path);
                var text = File.ReadAllText(file);
                var body = UnitCreation.Source(unit);
                var original = UnitCapabilities.FromBody(body);
                const string standard = "recon.optics.standard";
                var state = original with { Version=6, IdentifyInterval=new("10.0","2.5"),
                    Deployment=new("2473.49823322","1190.25"), Tags=[..original.Tags,"Reco"], Optics=new()
                    {
                        [standard]=new("2473.0","3000.0"),
                        [UnitSystems.AntiRadar]=new("1150","2200.5")
                    } };
                var invalid = state with { Optics=new() { [standard]=new("2473.0","1),") } };
                await TestAssert.ThrowsAsync<InvalidDataException>(()=>Task.FromResult(UnitCapabilities.Apply(body,original,invalid)),"unsafe optical value");
                await TestAssert.ThrowsAsync<InvalidDataException>(()=>Task.FromResult(UnitCapabilities.Apply(body,original,state with {Version=5})),"old schema");
                foreach (var broken in new[] {body.Replace("AntiRadar, 1150","AntiRadar, 1100"),
                    body.Replace("AntiRadar, 1150","Extra, 1150"),body.Replace("LowAltitude, 2473.0","AntiRadar, 1150")})
                    await TestAssert.ThrowsAsync<TransactionValidationException>(()=>Task.FromResult(UnitCapabilities.Apply(broken,original,state)),"missing, duplicate or stale radar");
                var op = create ? UnitCreation.Operation(unit,UnitCreation.New(unit,data,[]) with { Capabilities=state }) :
                    UnitCapabilities.Operation(unit,state);
                using var store = new DraftStore(root);
                await store.LoadAsync();
                await store.UpsertAsync(op);
                Assert((await store.LoadAsync()).Document.SchemaVersion==16,"schema 16");
                var service = new UnitTransactionService();
                if (!create)
                {
                    var field = CreateFieldDraft(unit,unit.Field(standard)!,"3200","3200.0");
                    await TestAssert.ThrowsAsync<TransactionValidationException>(()=>service.PrepareApplyAsync(root,[op,field]),"optics conflict");
                    var same = CreateFieldDraft(unit,unit.Field(standard)!,"3000","3000.0");
                    await service.PrepareApplyAsync(root,[op,same]);
                }
                var plan=await service.PrepareApplyAsync(root,store.Operations);
                Assert(File.ReadAllText(file)==text,"no writes on preview");
                var result=await service.CommitApplyAsync(plan,store);
                var (_,after,_) = await LoadP4Async(root);
                var current=UnitCreation.Source(after.Units.Single(x=>x.Name==op.ObjectName));
                var systems = new UnitSystems(current);
                Assert(systems.Optic(standard)=="3000.0" && systems.Optic(UnitSystems.AntiRadar)=="2200.5" &&
                    systems.Optic("recon.optics.low")=="2473.0" && current.Contains("2200.5 ), // radar") &&
                    systems.Dangerousness=="-6" && new CapabilityFields(current).Deployment=="1190.25" &&
                    new CapabilityFields(current).IdentifyInterval=="2.5","independent axes, comments and combined result");
                await service.CommitRestoreAsync(service.PrepareRestore(root,result.BackupId));
                Assert(File.ReadAllText(file)==text,"optics restore");
            }
            finally { DeleteTemporaryFixture(root); }
        }
    }

    private static void CheckReconOptions(UnitCapabilitiesWindow window, Action layout,Action<string,string> click, Action<string> snap)
    {
        T Get<T>(string key) where T:FrameworkElement => Descendants198(window).OfType<T>().Single(x=>x.Name==key);
        void Open(string key)
        {
            var view = Get<Expander>(key);
            view.IsExpanded = true;
            layout();view.BringIntoView();layout();
        }
        Get<TextBox>("AntiRadar").Text="2230.25";
        click("设置反雷达观察","Set anti-radar optics");
        Open("ReconDeployment");
        Get<ComboBox>("ReconShiftPicker").SelectedIndex=0;
        layout();
        snap("deployment");
        click("设置部署距离","Set recon distance");
        Assert(window.State.Deployment?.After=="3199.125" && !window.State.Specialties.Contains("_para"),"same platform distance only");
        Open("ReconProfiles");
        var picker=Get<SearchPicker>("ReconPeer");
        picker.SelectedItem=picker.ItemsSource!.Cast<object>().Single();
        layout();
        var check=Descendants198(Get<Expander>("ReconProfiles")).OfType<CheckBox>().First(x=>x.IsEnabled);
        check.IsChecked=true;
        check.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
        layout();Get<Expander>("ReconProfiles").BringIntoView();layout();
        snap("profile");
        click("采用勾选参数","Use checked values");
        Assert(Get<TextBlock>("ReconRating").Text.Contains("#RECO2") && window.State.Optics?.Count==2 &&
            window.State.ChangeFor(UnitSystems.AntiRadar)?.After=="2230.25","marker after selected subset");
        click("还原三轴观察","Reset three optics axes");
        Assert(window.State.Optics?.Count==1 && !Get<TextBlock>("ReconRating").Text.Contains("#RECO2"),"independent reset");
    }
}
