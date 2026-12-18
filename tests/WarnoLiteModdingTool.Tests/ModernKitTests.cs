using System.IO;
using System.IO.Compression;
using System.Text;
using WarnoLiteModdingTool.Core.Changes;
using WarnoLiteModdingTool.Core.Drafts;
using WarnoLiteModdingTool.Core.Projects;
using WarnoLiteModdingTool.Core.Rules;
using WarnoLiteModdingTool.Core.SourceWorkspace;
using WarnoLiteModdingTool.Core.Transactions;
using WarnoLiteModdingTool.Core.Weapons;

namespace WarnoLiteModdingTool.Tests;

internal static partial class Program
{
    private static void Template(string root)
    {
        using var archive = ZipFile.Open(Path.Combine(root, "base.zip"), ZipArchiveMode.Create);
        foreach (var folder in new[] { "GameData", "CommonData" })
        foreach (var file in Directory.GetFiles(Path.Combine(root, folder), "*.ndf", SearchOption.AllDirectories))
        {
            var path = Path.GetRelativePath(root,file);
            var destination = Path.Combine(root,"base",path);
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            archive.CreateEntryFromFile(file,path.Replace('\\','/'));
            File.Move(file,destination);
        }
    }

    private static async Task ModernOverrides()
    {
        var root = Path.Combine(Path.GetTempPath(),"warno-editor-tests",Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(root,ScalePath))!);
        try
        {
            const string setup = "GameData/Gameplay/Constantes/WargameMatchSetupConstantes.ndf";
            var path = Path.Combine(root,setup);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, "WargameMatchSetupConstantes is TWargameMatchSetupTunableConstante(\nDefaultArgentInitial = 500\nArgentInitialSetting = [500,1000]\n)\n");
            var factor = Path.Combine(root,ScalePath);
            var original = ScaleField + " is 2.92198967\nunnamed TInitialisationGameDistanceUnits(\n" + ScaleField + " = ~/" + ScaleField + "\n)\n";
            File.WriteAllText(factor,original);
            Template(root);
            var zip = Path.Combine(root,"base.zip");
            var bytes = File.ReadAllBytes(zip);
            Assert(ChangeCapture.Capture(root,zip,NumericPolicy.Delta).Manifest.Files.Count == 0, "no phantom deletions");
            Assert(SourceFiles.Discover(root).Files.Count == 2, "single effective source tree");
            var workspace = RuleWorkspace.Load(root);
            var group = workspace.Groups[0];
            Assert(group.CanEdit && group.Definition.RelativePath == setup && ScaleGroup(workspace).CanEdit, "relocated rules");
            var money = workspace.Operation(group,new Dictionary<string,string> { ["DefaultArgentInitial"]="1000" });
            var scale = ScaleOp(workspace,"4");
            using var store = new DraftStore(root); await store.LoadAsync(); await store.ApplyBatchAsync([money,scale],[]);
            var service = new UnitTransactionService();
            var preview = await service.PrepareApplyAsync(root,[money,scale]);
            Assert(!File.Exists(factor) && !File.Exists(path) && preview.Files.All(f => !f.Existed), "no files materialized by preview");
            var committed = await service.CommitApplyAsync(preview,store);
            Assert(File.ReadAllText(factor) == original.Replace("2.92198967","4") && File.ReadAllText(path).Contains("Initial = 1000"), "write referenced value only");
            Assert(File.ReadAllBytes(zip).SequenceEqual(bytes) && File.ReadAllText(Path.Combine(root,"base",ScalePath)) == original, "template unmodified");
            await service.CommitRestoreAsync(service.PrepareRestore(root,committed.BackupId));
            Assert(!File.Exists(path) && !File.Exists(factor) && ModSources.ReadAllText(factor) == original, "restore inheritance");
            await store.UpsertAsync(scale);
            preview = await service.PrepareApplyAsync(root,[scale]);
            File.WriteAllText(factor,"// external");
            try { await service.CommitApplyAsync(preview,store); throw new Exception("external creation ignored"); }
            catch (IOException e) when (e.InnerException is TransactionValidationException) { }
            Assert(File.ReadAllText(factor) == "// external", "preserve external write");
        }
        finally { DeleteTemporaryFixture(root); }
    }

    private static string ModernFixture()
    {
        var root = MotionFixture(shared:false);
        var dir = Path.Combine(root, "GameData/Generated/Gameplay");
        File.Move(Path.Combine(dir,"Gfx/UniteDescriptor.ndf"), Path.Combine(dir,"TacticalUnits.ndf"));
        var ammo = Path.Combine(dir,"Gfx/Ammunition.ndf");
        File.WriteAllText(ammo, File.ReadAllText(ammo).Replace("    MaxAccelerationGRU = 100\n","").Replace("    ProjectileSpeedGRU = 2000\n",""));
        var weapon = Path.Combine(dir,"Gfx/WeaponDescriptor.ndf");
        string Display(string token) => "Name = \""+token+"\"\n                    Caliber = \"CALIBER123\"\n                    TypeCategoryName = \"TYPE123456\"\n                    TraitsToken = [ \"STAT\", ]\n                    InterfaceWeaponTexture = \"icon_"+token+"\"\n                    WeaponDescriptionToken = \"DESC123456\"\n                    ";
        File.WriteAllText(weapon, File.ReadAllText(weapon).Replace("Ammunition = $/GFX/Weapon/Ammo_P4_Shared",Display("SHARED1234")+"Ammunition = $/GFX/Weapon/Ammo_P4_Shared")
            .Replace("Ammunition = $/GFX/Weapon/Ammo_P4_Alt",Display("SECOND1234")+"Ammunition = $/GFX/Weapon/Ammo_P4_Alt"));
        Directory.CreateDirectory(Path.Combine(root,"CommonData"));
        File.WriteAllText(Path.Combine(root,"CommonData/Test.ndf"),"Constant is 1\n");
        Template(root);
        var loc = Path.Combine(root,"GameData/Localisation/Test");Directory.CreateDirectory(loc);
        File.WriteAllText(Path.Combine(loc,"LocalisationDicos.ndf"),"unnamed TLocalisationDicoResource(FileName = 'GameData:/Localisation/Test/UNITS.csv')\n");
        File.WriteAllText(Path.Combine(loc,"UNITS.csv"),"TOKEN;REFTEXT\nSHARED1234;Shared name\nSECOND1234;Other name\n");
        return root;
    }

    private static async Task ModernSource()
    {
        var root = ModernFixture();
        try
        {
            const string key = "CommonData/Test.ndf";
            var data = SourceFiles.Open(root,key);
            var op = SourceEditing.Operation(key,data with { Text = "Constant is 2\n" });
            using var store = new DraftStore(root);
            await store.LoadAsync();
            await store.UpsertAsync(op);
            var service = new UnitTransactionService();
            var preview = await service.PrepareApplyAsync(root,[op]);
            Assert(preview.TemplateDigest is not null && !preview.Files.Single().Existed,"first source override");
            preview.SourceAcknowledged = true;
            var result = await service.CommitApplyAsync(preview,store);
            Assert(SourceFiles.Open(root,key).Text == "Constant is 2\n", "read own override");
            SourceTransactions.Restore(root,result.BackupId);
            Assert(!File.Exists(Path.Combine(root,key)) && SourceFiles.Open(root,key).Text == data.Text, "restore template source");
            await store.UpsertAsync(op);
            using (var changed = ZipFile.Open(Path.Combine(root,"base.zip"),ZipArchiveMode.Update))
                changed.CreateEntry("CommonData/New.ndf");
            using var reopened = new DraftStore(root);
            Assert((await reopened.LoadAsync()).IsBlocked && File.Exists(store.DraftPath),"reject switched template without overwriting drafts");
        }
        finally { DeleteTemporaryFixture(root); }
    }

    private static async Task ModernWeapons()
    {
        foreach (bool local in new[] { false,true })
        {
            var root = ModernFixture();
            try
            {
                var (_,units,data) = await LoadP4Async(root);
                var ammo = data.Ammo(A1911)!;
                Assert(units.Units.Any(u=>u.Name==U1911) && ammo.DisplayName=="Shared name", "modern unit and display token " + ammo.DisplayName);
                Assert(ammo.Field("ammo.speed.projectile")?.EntityMotion == true && ammo.Field("ammo.speed.acceleration")?.RawValue == "90", "entity-only values");
                Assert(ammo.Field("ammo.pro.AffecteParNombre")?.CanEdit != true, "no reinsert");
                var speed=MissileMotion.Prepare(data,[],MotionOp(data,local:local));
                using var store=new DraftStore(root); await store.LoadAsync(); await store.UpsertAsync(speed);
                var service=new UnitTransactionService();
                var preview=await service.PrepareApplyAsync(root,[speed]);
                var result=await service.CommitApplyAsync(preview,store);
                var (_,_,after)=await LoadP4Async(root);
                var actual=local ? after.Ammo(after.Weapon(after.Units.Single(u=>u.Name==U1911).Weapons.Single())!.Mounts[0].AmmoName)! : after.Ammo(A1911)!;
                Assert(MotionValues(after,actual)==("2500","2500","90","80"),"entity updated");
                Assert(!ModSources.ReadAllText(actual.Source.SourceFile).Contains("ProjectileSpeedGRU"), "no ammo speed insertion");
                if (local) Assert(MotionValues(after,after.Ammo(A1911)!).Speed=="1800","unselected owner unchanged");
                await service.CommitRestoreAsync(service.PrepareRestore(root,result.BackupId));
                var mount=data.Weapon(W1911)!.Mounts[0];
                var swap=CreateWeaponDraft(mount.Fields.Single(f=>f.Definition.FieldName=="Ammunition"),"Ammo_P4_Alt",DraftEditScope.CurrentUnit,[U1911],W1911);
                await store.UpsertAsync(swap); preview=await service.PrepareApplyAsync(root,[swap]);
                result=await service.CommitApplyAsync(preview,store);
                var (_,_,swapped)=await LoadP4Async(root);
                var selected=swapped.Weapon(swapped.Units.Single(u=>u.Name==U1911).Weapons.Single())!.Mounts[0];
                Assert(selected.AmmoName=="Ammo_P4_Alt" && selected.Fields.Single(f=>MountDisplay.IsName(f.Key)).DisplayValue=="Other name","swap carries presentation");
                await service.CommitRestoreAsync(service.PrepareRestore(root,result.BackupId));
                var name=CreateWeaponDraft(mount.Fields.Single(f=>MountDisplay.IsName(f.Key)),"我的武器",DraftEditScope.CurrentUnit,[U1911],W1911)
                    with { NameToken="CUSTOM0088", TargetRaw="'CUSTOM0088'", RequiresNameTokenChange=true };
                await store.UpsertAsync(name);preview=await service.PrepareApplyAsync(root,[name]);
                await service.CommitApplyAsync(preview,store);
                var (_,_,renamed)=await LoadP4Async(root);
                Assert(renamed.Weapon(renamed.Units.Single(u=>u.Name==U1911).Weapons.Single())!.Mounts[0].LocalName=="我的武器","name and CSV committed");
            }
            finally { DeleteTemporaryFixture(root); }
        }
    }
}
