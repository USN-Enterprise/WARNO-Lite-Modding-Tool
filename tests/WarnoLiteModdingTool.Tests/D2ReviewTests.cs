using System.IO;
using System.IO.Compression;
using System.Text;
using WarnoLiteModdingTool.Core.Changes;
using WarnoLiteModdingTool.Core.Drafts;
using WarnoLiteModdingTool.Core.Projects;
using WarnoLiteModdingTool.Core.Rules;
using WarnoLiteModdingTool.Core.SourceWorkspace;
using WarnoLiteModdingTool.Core.Transactions;
using WarnoLiteModdingTool.Core.Units;

namespace WarnoLiteModdingTool.Tests;

internal static partial class Program
{
    private static async Task D2Integrity()
    {
        var root = ScaleFixture();
        try
        {
            var svc = new UnitTransactionService();
            using var store = new DraftStore(root);
            await store.LoadAsync();
            await store.UpsertAsync(ScaleOp(RuleWorkspace.Load(root),"4"));
            var p = await svc.PrepareApplyAsync(root, store.Operations);
            var result = await svc.CommitApplyAsync(p, store);
            var relative = $".warno-editor/backups/{result.BackupId}/original/{ScalePath}";
            var backup = Path.Combine(root, relative);
            var original = File.ReadAllText(backup);
            var preview = svc.PrepareRestore(root,result.BackupId);
            File.WriteAllText(backup, original.Replace("2.92198967","9.92198967"));
            await TestAssert.ThrowsAsync<InvalidDataException>(() => Task.Run(() => svc.PrepareRestore(root,result.BackupId)), "same length corruption");
            await TestAssert.ThrowsAsync<InvalidDataException>(() => svc.CommitRestoreAsync(preview), "changed after preview");
            Assert(!SourceFiles.Discover(root).Files.Any(f => f.Path.StartsWith(".warno-editor/")), "private files excluded");
            await TestAssert.ThrowsAsync<IOException>(() => Task.Run(() => SourceFiles.Open(root,relative)), "direct internal path");
            var forged = SourceEditing.Operation(relative,new(File.ReadAllBytes(backup),"X is 0\n"));
            Assert(SourceEditing.Resolve(root,forged).Status == DraftResolutionStatus.Conflict,"old source draft blocked");
            File.WriteAllText(backup,original);
            await svc.CommitRestoreAsync(preview);
            var path = Path.Combine(root,ScalePath);
            Assert(File.ReadAllText(path)==original,"intact backup works");
            var manifest = Path.Combine(root,".warno-editor/backups",result.BackupId,"manifest.json");
            var legacy = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(manifest))!;
            legacy["schemaVersion"] = 1;
            legacy.AsObject().Remove("templateDigest");
            foreach (var item in legacy["files"]!.AsArray()) item!.AsObject().Remove("originalStamp");
            File.WriteAllText(manifest,legacy.ToJsonString());
            var old = svc.PrepareRestore(root,result.BackupId);
            Assert(old.LegacyBackup && old.ValidationMessages[0].Contains("完整性未验证"),"old format explicitly marked");
            File.WriteAllText(Path.Combine(root,"Empty.ndf"),"");
            await store.UpsertAsync(SourceEditing.Operation(ScalePath,SourceFiles.Open(root,ScalePath) with { Text=original.Replace("2.92198967","4") }));
            await store.UpsertAsync(SourceEditing.Operation("Empty.ndf", SourceFiles.Open(root,"Empty.ndf") with {Text="Y is 1\n"}));
            var plan=await svc.PrepareApplyAsync(root,store.Operations);
            plan.SourceAcknowledged=true;
            var r=await svc.CommitApplyAsync(plan,store);
            var journal=SourceTransactions.List(root).Single();
            var raw = Path.Combine(root,".warno-editor/source-transactions",r.BackupId,journal.Files.Single(f=>f.Path==ScalePath).Before!);
            File.WriteAllBytes(raw,[]);
            await TestAssert.ThrowsAsync<IOException>(()=>Task.Run(()=>SourceTransactions.Restore(root,r.BackupId)),"truncation");
            Assert(File.ReadAllText(path).Contains(" = 4") && File.ReadAllText(Path.Combine(root,"Empty.ndf"))=="Y is 1\n"
                && SourceTransactions.List(root).Single().State=="Completed","nothing restored after corrupt preflight");
            File.WriteAllText(raw,original);
            SourceTransactions.Restore(root,r.BackupId);
            Assert(new FileInfo(Path.Combine(root,"Empty.ndf")).Length==0 && File.ReadAllText(path)==original,"valid empty preserved");
        }
        finally { DeleteTemporaryFixture(root); }
    }

    private static async Task D2Inherited()
    {
        var root=ScaleFixture();
        var sender=ScaleFixture();
        const string file="GameData/Test.ndf";
        try
        {
            foreach (var project in new[]{root,sender})
            {
                File.WriteAllText(Path.Combine(project,file),"Constant is 1\n");
                Template(project);
            }
            var zip=Path.Combine(root,"base.zip");
            var old=File.ReadAllBytes(zip);
            File.WriteAllText(Path.Combine(sender,file),"Constant is 2\n");
            var package=ChangeCapture.Capture(sender,Path.Combine(sender,"base.zip"),NumericPolicy.Delta);
            var p=ChangeRestore.Prepare(package,root);
            Assert(p.CanApply,string.Join("\n",p.Errors));
            var path=Path.Combine(root,file);
            File.WriteAllText(path,"Constant is 1\n");
            await TestAssert.ThrowsAsync<IOException>(()=>Task.Run(()=>ChangeTransactions.Commit(p)),"equal bytes new override");
            var existing=ChangeTransactions.Commit(ChangeRestore.Prepare(package,root));
            ChangeTransactions.Recover(root,existing.Id);
            Assert(File.ReadAllText(path)=="Constant is 1\n","physical existence preserved");
            File.Delete(path);
            await TestAssert.ThrowsAsync<IOException>(()=>Task.Run(()=>ChangeTransactions.Commit(ChangeRestore.Prepare(package,root),
                afterWrite:_=>throw new IOException("test failure"))),"rollback inherited");
            Assert(!File.Exists(path),"automatic rollback removes new file");
            SourceTransactions.EnsureRecovered(root);
            var journal=ChangeTransactions.Commit(ChangeRestore.Prepare(package,root));
            Assert(File.ReadAllText(path)=="Constant is 2\n" && ChangeRestore.Prepare(package,root).AlreadyApplied,"reopen receipt");
            ChangeTransactions.Recover(root,journal.Id);
            Assert(!File.Exists(path) && ModSources.ReadAllText(path)=="Constant is 1\n","inheritance restored");

            var svc=new UnitTransactionService();
            using var store=new DraftStore(root);
            await store.LoadAsync();
            await store.UpsertAsync(ScaleOp(RuleWorkspace.Load(root),"4"));
            var r=await svc.CommitApplyAsync(await svc.PrepareApplyAsync(root,store.Operations),store);
            var preview=svc.PrepareRestore(root,r.BackupId);
            using (var z=ZipFile.Open(zip,ZipArchiveMode.Update))
            {
                z.GetEntry(ScalePath)!.Delete();
                using var writer=new StreamWriter(z.CreateEntry(ScalePath).Open());
                writer.Write("Factor is 12.34\n");
            }
            await TestAssert.ThrowsAsync<TransactionValidationException>(()=>svc.CommitRestoreAsync(preview),"changed template");
            Assert(File.ReadAllText(Path.Combine(root,ScalePath)).Contains(" = 4"),"keep override after rejected restore");
            File.WriteAllBytes(zip,old);
            await svc.CommitRestoreAsync(preview);
            Assert(!File.Exists(Path.Combine(root,ScalePath)),"original template restored");
        }
        finally { DeleteTemporaryFixture(root); DeleteTemporaryFixture(sender); }
    }

    private static async Task D2Discovery()
    {
        var root = ScaleFixture();
        try
        {
            Directory.Delete(Path.Combine(root,"GameData"));
            var scope = new ProjectReadScope();
            using (scope.Enter())
            {
                var ctx = new ModProjectDetector().Detect(root);
                Assert(ctx.IsRecognized && ctx.Modules.Single(m=>m.Key=="rules").CanScan && scope.ReadFiles == 0,
                    "CommonData-only scan without loading unrelated documents");
            }
            var plan = await new UnitTransactionService().PrepareApplyAsync(root,[ScaleOp(RuleWorkspace.Load(root),"4")]);
            Assert(!plan.ValidationMessages.Any(m => m.Contains("NameToken") || m.Contains("PackIndex") || m.Contains("Deck")), "rule validation scope");
            var sub = Directory.CreateDirectory(Path.Combine(root,"GameData/Localisation/Probe")).FullName;
            var dict = Path.Combine(sub,"LocalisationDicos.ndf");
            const string doc = "unnamed TLocalisationDicoResource(FileName = 'GameData:/Localisation/Probe/UNITS.csv')\n";
            File.WriteAllText(dict,doc);
            File.WriteAllText(Path.Combine(sub,"UNITS.csv"),"TOKEN;REFTEXT\nABCD123456;Alice\n");
            Template(root);
            foreach (var physical in new[]{false,true})
            {
                if (physical) File.WriteAllText(dict,doc);
                var ctx = new ModProjectDetector().Detect(root);
                var catalog = new WarnoLiteModdingTool.Core.Localisation.UnitLocalisationLoader().Load(ctx);
                Assert(ctx.LocalisationDictionaries.Count == 1 && catalog.TryResolve("ABCD123456",out var name) && name=="Alice","effective dictionary");
            }
        }
        finally { DeleteTemporaryFixture(root); }
    }

    private static async Task D2Modules()
    {
        foreach (var (type, field, strings) in new[] { ("TUnitUIModuleDescriptor","SpecialtiesList",true),
            ("TTagsModuleDescriptor","TagSet",true), ("TCapaciteModuleDescriptor","DefaultSkillList",false) })
        {
            var body = $"X is TEntityDescriptor(ModulesDescriptors = [TWrapper(Other = {type}({field} = []))])";
            _ = UnitCapabilities.Inspect(body,out var errors);
            Assert(errors.Contains(field),"nested list not detected " + field);
            await TestAssert.ThrowsAsync<TransactionValidationException>(() => Task.Run(() =>
                UnitCapabilities.UpdateList(body,type,field,[],["new"],strings,!strings)), "nested list write");
        }
        var root = CapabilityDFixture();
        try
        {
            var (_,data,_) = await LoadP4Async(root);
            var unit = data.Units.First();
            var vm = WarnoLiteModdingTool.App.ViewModels.Units.UnitFieldViewModel.ForField(unit,
                unit.Field("recon.optics.standard")!,null,null,false,_=>Task.CompletedTask,_=>{},true);
            Assert(vm.ReadOnlyReason == WarnoLiteModdingTool.App.Localisation.UiText.T("特性与实际能力"),"optics lock");
            var ops = data.Units.Take(2).Select(u => {
                var before = UnitCapabilities.FromBody(UnitCreation.Source(u));
                return UnitCapabilities.Operation(u,before with { Version=2, Specialties=[..before.Specialties,"_reco"] });
            }).ToArray();
            using var m = new AnalysisMetrics();
            var plan = await new UnitTransactionService().PrepareApplyAsync(root,ops);
            var target = plan.Files.Single(f=>f.RelativePath.Replace('\\','/')==Unit199Path.Replace('\\','/'));
            Assert(ops.Length == 2 && Encoding.UTF8.GetString(target.CandidateBytes).Split("'_reco'").Length==3 &&
                m.Graphs == 2,"batched capabilities graphs=" + m.Graphs);
            var path = Path.Combine(root,Unit199Path);
            var other = Path.Combine(Path.GetDirectoryName(path)!,"BuildingDescriptors.ndf");
            var split = data.Units[1];
            var source = File.ReadAllText(path);
            File.WriteAllText(path,source.Remove(split.Source.CharacterOffset,split.Source.CharacterLength));
            File.WriteAllText(other,UnitCreation.Source(split));
            var (_,separated,_) = await LoadP4Async(root);
            var cross = separated.Units.Select(u => {
                var before = UnitCapabilities.FromBody(UnitCreation.Source(u));
                return UnitCapabilities.Operation(u,before with { Version=2, Specialties=[..before.Specialties,"_reco"] });
            }).ToArray();
            var start = m.Graphs;
            var across = await new UnitTransactionService().PrepareApplyAsync(root,cross);
            Assert(across.Files.Count(f=>f.Kind==FormalTextFileKind.Ndf && Encoding.UTF8.GetString(f.CandidateBytes).Contains("'_reco'"))==2
                && m.Graphs-start==2,"independent files");
            var nested = File.ReadAllText(path).Replace("TUnitUIModuleDescriptor","TWrapper(Other = TUnitUIModuleDescriptor")
                .Replace("DisplayRoadSpeedInKmph = 75","DisplayRoadSpeedInKmph = 75)");
            File.WriteAllText(path,nested);
            var (_,guarded,_) = await LoadP4Async(root);
            var invalid = guarded.Units.Single(x=>x.Name==unit.Name);
            Assert(invalid.Field("structure.specialties")?.Availability==UnitFieldAvailability.Ambiguous, "nested raw target disabled");
            File.WriteAllText(Path.Combine(root,"GameData/Shared.ndf"), "Shared is TUnitUIModuleDescriptor(SpecialtiesList = [])");
            File.WriteAllText(Path.Combine(root,"GameData/Other.ndf"), "Shared is TOther()");
            var g = new UnitProjectGraph(root);
            await TestAssert.ThrowsAsync<TransactionValidationException>(()=>Task.Run(()=>UnitCapabilities.ValidateModuleScope(
                "X is TEntityDescriptor(ModulesDescriptors = [~/Shared,TUnitUIModuleDescriptor()])",g,Unit199Path,
                "TUnitUIModuleDescriptor",inherited:true)),"ambiguous shared UI must not bypass clone safeguards");
        }
        finally { DeleteTemporaryFixture(root); }
    }

    private static async Task D2EditorCache()
    {
        var root = ScaleFixture();
        try
        {
            using var cache = new UnitEditorGraphCache();
            var path = Path.Combine(root,ScalePath);
            var time = File.GetLastWriteTimeUtc(path);
            var graph = cache.Get(root);
            Assert(ReferenceEquals(graph,cache.Get(root)), "same snapshot");
            File.WriteAllText(path,File.ReadAllText(path).Replace("2.92198967","3.92198967"));
            File.SetLastWriteTimeUtc(path,time);
            var changed = cache.Get(root);
            Assert(!ReferenceEquals(graph,changed) && changed.Files[ScalePath].Text.Contains("3.92198967"),"same timestamp change");
            await TestAssert.ThrowsAsync<OperationCanceledException>(()=>Task.Run(()=>cache.Get(root,new CancellationToken(true))), "cancelled open");
            var extra = Path.Combine(root,"GameData/x.ndf");
            File.WriteAllText(extra,"X is 1\n");
            Assert(cache.Get(root).Files.Count == 2, "new path");
            Template(root);
            var inherited = cache.Get(root);
            Assert(ReferenceEquals(inherited,cache.Get(root)), "same inherited");
            File.WriteAllText(extra,"X is 1\n");
            Assert(!ReferenceEquals(inherited,cache.Get(root)), "override appears");
            File.Delete(extra);
            _ = cache.Get(root);
            using (var archive=ZipFile.Open(Path.Combine(root,"base.zip"),ZipArchiveMode.Update))
            {
                archive.GetEntry("GameData/x.ndf")!.Delete();
                using var writer = new StreamWriter(archive.CreateEntry("GameData/x.ndf").Open());
                writer.Write("X is 2\n");
            }
            var last = cache.Get(root);
            Assert(last.Files["GameData/x.ndf"].Text.Contains("X is 2"),"new template");
            cache.Clear();
            Assert(!ReferenceEquals(last,cache.Get(root)), "evicted");
        }
        finally { DeleteTemporaryFixture(root); }
    }
}
