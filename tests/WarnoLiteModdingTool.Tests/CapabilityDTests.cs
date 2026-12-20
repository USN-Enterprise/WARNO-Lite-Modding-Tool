using System.IO;
using System.Windows.Controls;
using WarnoLiteModdingTool.App.Controls;
using WarnoLiteModdingTool.Core.Drafts;
using WarnoLiteModdingTool.Core.Transactions;
using WarnoLiteModdingTool.Core.Units;

namespace WarnoLiteModdingTool.Tests;

internal static partial class Program
{
    private static string CapabilityDFixture(string nl = "\n")
    {
        var root = CapabilityBFixture(nl);
        var path = Path.Combine(root, Unit199Path);
        var text = File.ReadAllText(path).Replace("\"Char\",", "\"GroundUnits\", \"Char\", \"KeepCustom\",")
            .Replace("\"Reco\",", "\"Reco\", \"Char\", \"GroundUnits\", \"Char_Reco\", \"noSIGINT\",")
            .Replace("UnitRole = 'reco'", "SpecialtiesList = [\"_falseflag\"] UnitRole = 'reco'")
            .Replace("TVisibilityModuleDescriptor(", "TReverseScannerWithIdentificationDescriptor(" +
                "IdentifyBaseProbability = 0.3 // keep roll" + nl +
                "            TimeBetweenEachIdentifyRoll = 10.0 VisibilityRuleDescriptor = ~/CustomRule)," + nl +
                "        VehicleApparenceModuleDescriptor(MimeticName = 'keep_mesh')," + nl +
                "        TVisibilityModuleDescriptor(");
        text = text.Replace("TVisibilityModuleDescriptor(UnitConcealmentBonus = 1.25)",
                "TDangerousnessModuleDescriptor(Dangerousness = -6), TVisibilityModuleDescriptor(UnitConcealmentBonus = 1.25)")
            .Replace("( EOpticalStrength/Standard, 2473.0 ),", "( EOpticalStrength/Standard, 2473.0 )," + nl +
                "                ( EOpticalStrength/AntiRadar, 1150 ), // radar")
            .Replace("TVisibilityModuleDescriptor(UnitConcealmentBonus = 2.0)",
                "TDeploymentShiftModuleDescriptor(DeploymentShiftGRU = 3199.125), TVisibilityModuleDescriptor(UnitConcealmentBonus = 2.0)");
        File.WriteAllText(path, text);
        File.WriteAllText(Path.Combine(root,RatingFile),RatingRules());
        var icons = Path.Combine(root,"GameData/Custom/Icons.ndf");
        File.WriteAllText(icons, File.ReadAllText(icons).Replace("Descriptors = MAP [",
            "Descriptors = MAP [(\"_falseflag\", TUnitSpecialtyDescriptor()), (\"_reco\", TUnitSpecialtyDescriptor()),"));
        File.AppendAllText(Path.Combine(root,"GameData/Generated/Gameplay/Gfx/CapaciteList.ndf"),
            "\nexport Capacite_LocalSignal is TCapaciteDescriptor(ForbiddenTargetTags = ['noSIGINT'])\n" +
            "export Capacite_LocalSpot is TCapaciteDescriptor(AllowedTargetTags = ['Reco'])\n");
        return root;
    }

    private static void CapabilityDWindow(UnitCapabilitiesWindow window, TextBox search, string lang, bool advanced,
        Action layout, Action<string,string> click)
    {
        void Open(string key, string query)
        {
            search.Text = query;
            layout();
            Descendants198(window).OfType<Expander>().Single(x => Equals(x.Tag,key)).IsExpanded = true;
            layout();
        }
        void Snap(string step) => Snapshot199(window,$"d-{step}-{lang}-{advanced}.png");
        var category = Descendants198(window).OfType<ComboBox>().Single(x => x.Name == "TraitCategory");
        category.SelectedIndex = 10;
        Open("_falseflag", "noSIGINT");
        click("仅加图标","Label only");
        Assert(!window.State.Tags.Contains("noSIGINT") && !window.State.HasIdentification,"independent label");
        click("+ noSIGINT","+ noSIGINT");
        Snap("flag");
        Open("_reco", "IdentifyBaseProbability");
        click("+ Reco","+ Reco");
        Assert(!window.State.Tags.Contains("Char_Reco") && !window.State.Specialties.Contains("_reco"),"independent tag");
        click("+ Char_Reco","+ Char_Reco");
        TextBox Box(string name) => Descendants198(window).OfType<TextBox>().Single(x => x.Name == name);
        Box("IdentifyBaseProbability").Text = "1.1";
        click("设置识别参数","Set identification");
        Assert(!window.State.HasIdentification,"invalid probability blocked");
        Box("IdentifyBaseProbability").Text = "0.55";
        Box("TimeBetweenEachIdentifyRoll").Text = "4.5";
        click("设置识别参数","Set identification");
        Assert(window.State.IdentifyProbability?.After == "0.55" && window.State.IdentifyInterval?.After == "4.5","roll inputs");
        CheckReconOptions(window,layout,click,Snap);
        Snap("recon");
        search.Text = "";
        layout();
        Snap("both");
        click("撤回识别参数","Reset identification");
        Assert(!window.State.HasIdentification && window.State.Tags.Contains("noSIGINT"),"reset only identification");
        Box("IdentifyBaseProbability").Text = "0.55";
        Box("TimeBetweenEachIdentifyRoll").Text = "4.5";
        category.SelectedIndex = 8;
        layout();
        category.SelectedIndex = 10;
        layout();
        Assert(Box("IdentifyBaseProbability").Text == "0.55","preserve typed values across category switch");
        click("设置识别参数","Set identification");
    }

    private static async Task CapabilityDLabels()
    {
        var root = CapabilityDFixture();
        try
        {
            var (_,data,_) = await LoadP4Async(root);
            var body = UnitCreation.Source(data.Units.First());
            var baseline = UnitCapabilities.FromBody(body);
            var catalog = CapabilityCatalog.For(new(root));
            Assert(catalog.Declarations.ContainsKey("_reco") && !catalog.Icons.ContainsKey("_reco") &&
                catalog.Icons["_falseflag"].Count == 1, "declaration distinct from actual use");
            Assert(catalog.Systems.Filters(["noSIGINT"]).Contains("Capacite_LocalSignal · ForbiddenTargetTags") &&
                catalog.Systems.Filters(["Reco"]).Contains("Capacite_LocalSpot · AllowedTargetTags"),"local filters");
            var labels = baseline with { Version=2, Specialties=["_falseflag","_reco"] };
            var display = UnitCapabilities.Apply(body,baseline,labels);
            Assert(new UnitSystems(display).Tags.SequenceEqual(baseline.Tags) && new CapabilityFields(display).IdentifyProbability == "0.3" &&
                UnitCapabilities.FromBody(display).Specialties.SequenceEqual(labels.Specialties),"display only");
            var onlyTag = baseline with { Version=5, Tags=[..baseline.Tags,"noSIGINT"] };
            var result = UnitCapabilities.Apply(body,baseline,onlyTag);
            Assert(UnitCapabilities.FromBody(result).Specialties.SequenceEqual(baseline.Specialties) &&
                new UnitSystems(result).Tags.SequenceEqual(onlyTag.Tags),"filter only");
            var recon = UnitCreation.Source(data.Units.Last());
            var old = UnitCapabilities.FromBody(recon);
            var removed = UnitCapabilities.Apply(recon, old, old with { Version=2, Specialties=[] });
            Assert(new UnitSystems(removed).Tags.Contains("noSIGINT") && removed.Contains("keep_mesh"),"remove label only");
        }
        finally { DeleteTemporaryFixture(root); }
    }

    private static async Task CapabilityDValidation()
    {
        var root = CapabilityDFixture();
        try
        {
            var (_,data,_) = await LoadP4Async(root);
            var body = UnitCreation.Source(data.Units.First());
            var before = UnitCapabilities.FromBody(body);
            var change = before with { Version=5, IdentifyProbability=new("0.3","0.7") };
            var graph = new UnitProjectGraph(root);
            var index = CapabilityCatalog.For(graph).Systems;
            var plane = new UnitSystems("TEntityDescriptor(ModulesDescriptors = [TTagsModuleDescriptor(TagSet = ['Avion','Avion_Reco'])," +
                "TGenericMovementModuleDescriptor(PathfindType = $/Pathfind/PathfindTypes/Flying),AirplaneMovementDescriptor(),TAirplaneModuleDescriptor()])");
            var planeBody = "TEntityDescriptor(ModulesDescriptors = [TTagsModuleDescriptor(TagSet = ['Avion','Avion_Reco'])," +
                "TUnitUIModuleDescriptor(UnitRole = 'fighter' SpecialtiesList = [])])";
            var planeBefore = UnitCapabilities.FromBody(planeBody);
            var labeled = UnitCapabilities.Apply(planeBody,planeBefore,planeBefore with {Version=2,Specialties=["_reco"]});
            Assert(new UnitSystems(labeled).Tags.SequenceEqual(planeBefore.Tags) && new CapabilityFields(labeled).Role == "'fighter'",
                "aircraft label preserves role and tags");
            Assert(CapabilityFields.ReconPlatform(plane)=="Avion" && !CapabilityFields.CanAddReconTag(index,plane,"Reco") &&
                !CapabilityFields.CanAddReconTag(index,new(body),"Avion_Reco"),"aircraft use distinct tags");
            foreach (var raw in new[] { "-1","1.1","1e999","NaN","0.3)","0,3","1\n","" })
                Assert(!CapabilityFields.ValidIdentification(raw,true), "invalid probability " + raw);
            Assert(!CapabilityFields.ValidIdentification("0",false) && CapabilityFields.ValidIdentification("0",true) &&
                CapabilityFields.ValidIdentification("1",true), "boundary values");
            foreach (var other in new[] { body.Replace("0.3 //","0.2 //"), body.Replace("0.3 //","~/Shared //"),
                body.Replace("0.3 //","0.3 IdentifyBaseProbability = 0.3 //"),
                body.Replace("TReverseScannerWithIdentificationDescriptor(","TReverseScannerWithIdentificationDescriptor(),TReverseScannerWithIdentificationDescriptor("),
                body.Replace("TReverseScannerWithIdentificationDescriptor","TUnknownDescriptor") })
                await TestAssert.ThrowsAsync<TransactionValidationException>(() => Task.FromResult(UnitCapabilities.Apply(other,before,change)), "stale or ambiguous identification");
            await TestAssert.ThrowsAsync<InvalidDataException>(() => Task.FromResult(UnitCapabilities.Apply(body,before,change with {Version=4})), "v4 cannot carry v5");
            var sharedBody = body.Replace("TTypeUnitModuleDescriptor(", "~/AbsentSharedReference, TTypeUnitModuleDescriptor(");
            if (body == sharedBody) sharedBody = body.Replace("TVisibilityModuleDescriptor(", "~/AbsentSharedReference, TVisibilityModuleDescriptor(");
            await TestAssert.ThrowsAsync<TransactionValidationException>(() => {
                CapabilityFields.ValidateDependencies(graph, data.Units.First().Source.RelativeSourceFile, sharedBody, change);
                return Task.CompletedTask;
            }, "unresolved module blocks identification");
            var invalid = change with { Tags=[..before.Tags,"Avion_Reco"] };
            await TestAssert.ThrowsAsync<TransactionValidationException>(() => new UnitTransactionService().PrepareApplyAsync(root,
                [UnitCapabilities.Operation(data.Units.First(),invalid)]),"cross-platform tag");
            Assert(UnitCapabilities.Apply(body,before,change) == body.Replace("0.3 // keep roll","0.7 // keep roll"), "exact scalar span");
        }
        finally { DeleteTemporaryFixture(root); }
    }

    private static async Task CapabilityDApply()
    {
        foreach (var create in new[]{false,true})
        {
            var root = CapabilityDFixture(create ? "\n" : "\r\n");
            try
            {
                var path = Path.Combine(root,Unit199Path);
                var original = File.ReadAllText(path);
                var (_,data,_) = await LoadP4Async(root);
                var unit = data.Units.First();
                var before = UnitCapabilities.FromBody(UnitCreation.Source(unit));
                var change = before with { Version=5, IdentifyProbability=new("0.3","0.65"), IdentifyInterval=new("10.0","4.5"),
                    Tags=[..before.Tags,"noSIGINT","Reco","Char_Reco"], Specialties=["_falseflag"], Era=new("False","True") };
                var op = create ? UnitCreation.Operation(unit,UnitCreation.New(unit,data,[]) with {Capabilities=change}) :
                    UnitCapabilities.Operation(unit,change);
                using var store = new DraftStore(root);
                await store.LoadAsync();
                await store.UpsertAsync(op);
                Assert((await store.LoadAsync()).Document.SchemaVersion == 15,"v15 reopen");
                var service = new UnitTransactionService();
                var plan = await service.PrepareApplyAsync(root,store.Operations);
                Assert(File.ReadAllText(path) == original,"preview only");
                if (!create)
                {
                    var external = original.Replace("0.3 //","0.2 //");
                    File.WriteAllText(path,external);
                    await TestAssert.ThrowsAsync<TransactionValidationException>(() => service.CommitApplyAsync(plan,store),"stale plan");
                    Assert(File.ReadAllText(path) == external && store.Operations.Count == 1,"no partial writes");
                    File.WriteAllText(path,original);
                    plan = await service.PrepareApplyAsync(root,store.Operations);
                }
                var result = await service.CommitApplyAsync(plan,store);
                var (_,after,_) = await LoadP4Async(root);
                var body = UnitCreation.Source(after.Units.Single(u => u.Name == op.ObjectName));
                var fields = new CapabilityFields(body);
                var tags = new UnitSystems(body).Tags;
                Assert(fields.IdentifyProbability == "0.65" && fields.IdentifyInterval == "4.5" && fields.Era == "True" &&
                    fields.Role == "'armor'" && body.Contains("keep_mesh") && body.Contains("0.65 // keep roll" + (create ? "\n" : "\r\n")) &&
                    tags.Contains("KeepCustom") && tags.Contains("noSIGINT") && tags.Contains("Char_Reco") && tags.Contains("Reco") &&
                    tags.Contains("UNITE_" + op.ObjectName["Descriptor_Unit_".Length..]),"combined readback and identity");
                Assert(UnitCreation.Source(after.Units.Single(u => u.Name == data.Units.Last().Name)) ==
                    UnitCreation.Source(data.Units.Last()),"peer preserved");
                await service.CommitRestoreAsync(service.PrepareRestore(root,result.BackupId));
                Assert(File.ReadAllText(path) == original,"restore");
            }
            finally { DeleteTemporaryFixture(root); }
        }
    }
}
