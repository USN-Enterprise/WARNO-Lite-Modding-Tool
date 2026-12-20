using System.IO;
using WarnoLiteModdingTool.Core.Drafts;
using WarnoLiteModdingTool.Core.Rules;
using WarnoLiteModdingTool.Core.SourceWorkspace;
using WarnoLiteModdingTool.Core.Transactions;

namespace WarnoLiteModdingTool.Tests;

internal static partial class Program
{
    private static async Task SourceRestorePreflight()
    {
        var root = SourceFixture();
        try
        {
            using var store = new DraftStore(root);
            await store.LoadAsync();
            var original = SourceFiles.Open(root, "Root.ndf");
            await store.UpsertAsync(SourceEditing.Operation("Root.ndf", original with { Text = "Changed is 2\n" }));
            await store.UpsertAsync(SourceEditing.Operation("Second.ndf", new(null, "Second is 2\n")));
            var preview = await SourceEditing.Prepare(root, store.Operations, default);
            preview.SourceAcknowledged = true;
            var result = await SourceTransactions.Commit(preview, store);
            var journal = SourceTransactions.List(root).Single();
            var first = Path.Combine(root, journal.Files.First().Path);
            var last = Path.Combine(root, journal.Files.Last().Path);
            var firstBytes = File.ReadAllBytes(first);
            var lastBytes = File.ReadAllBytes(last);
            var record = Path.Combine(root, ".warno-editor/source-transactions", result.BackupId, "journal.json");
            var completed = File.ReadAllBytes(record);
            File.WriteAllText(first, "External is 3\n");
            var conflict = await TestAssert.ThrowsAsync<IOException>(
                () => Task.Run(() => SourceTransactions.Restore(root, result.BackupId)), "conflict before restoring");
            Assert(conflict.Message.Contains(journal.Files.First().Path) && File.ReadAllText(first) == "External is 3\n"
                && lastBytes.SequenceEqual(File.ReadAllBytes(last)), "preflight names the conflict and writes nothing");
            Assert(completed.SequenceEqual(File.ReadAllBytes(record)), "refused preflight must preserve the completed journal");
            SourceTransactions.EnsureRecovered(root);

            File.WriteAllBytes(first, firstBytes);
            File.SetAttributes(first, File.GetAttributes(first) | FileAttributes.ReadOnly);
            try
            {
                await TestAssert.ThrowsAsync<IOException>(() => Task.Run(() =>
                {
                    try { SourceTransactions.Restore(root, result.BackupId); }
                    catch (UnauthorizedAccessException ex) { throw new IOException("read-only", ex); }
                }), "write failure after restoration begins");
            }
            finally { File.SetAttributes(first, FileAttributes.Normal); }
            Assert(SourceTransactions.List(root).Single().State == "RecoveryRequired", "interrupted restore remains protected");
            Assert(SourceFiles.Equal(SourceFiles.Read(root, journal.Files.Last().Path),
                journal.Files.Last().Before is null ? null : original.Baseline), "earlier file already restored");
            await TestAssert.ThrowsAsync<InvalidOperationException>(() => Task.Run(() =>
                SourceTransactions.EnsureRecovered(root)), "partial restore blocks writes");
            SourceTransactions.Restore(root, result.BackupId);
            Assert(SourceTransactions.List(root).Single().State == "Restored" &&
                SourceFiles.Equal(SourceFiles.Read(root, "Root.ndf"), original.Baseline)
                && !File.Exists(Path.Combine(root, "Second.ndf")), "retry completes interrupted restore");
        }
        finally { DeleteTemporaryFixture(root); }
    }

    private static async Task DraftRevisionConflicts()
    {
        foreach (var inherited in new[] { false, true })
        {
            var root = ScaleFixture();
            try
            {
                RulesFixture184(root, "\n");
                if (inherited) Template(root);
                var workspace = RuleWorkspace.Load(root);
                var scale = ScaleOp(workspace, "4");
                var radius = workspace.Groups.Single(g => g.Definition.Number == 31);
                var other = workspace.Operation(radius, radius.Cells.ToDictionary(c => c.Key, _ => "80"));
                var service = new UnitTransactionService();
                var path = Path.Combine(root, ScalePath);
                var before = SourceFiles.Read(root, ScalePath);
                using var a = new DraftStore(root);
                using var b = new DraftStore(root);
                await a.LoadAsync();
                await b.LoadAsync();
                var unsaved = await service.PrepareApplyAsync(root, [scale]);
                await b.UpsertAsync(ScaleOp(workspace, "5"));
                await TestAssert.ThrowsAsync<TransactionValidationException>(() => service.CommitApplyAsync(unsaved, b), "first save differs from preview");
                await b.ApplyBatchAsync([scale, other], []);
                await TestAssert.ThrowsAsync<TransactionValidationException>(() => service.CommitApplyAsync(unsaved, b), "first save contains unreviewed items");
                await b.ClearAsync();
                await a.UpsertAsync(scale);
                await TestAssert.ThrowsAsync<IOException>(() => b.UpsertAsync(other), "external creation blocks stale save");
                await b.LoadAsync();
                var preview = await service.PrepareApplyAsync(root, [scale]);
                await b.UpsertAsync(ScaleOp(workspace, "5"));
                var newer = File.ReadAllBytes(a.DraftPath);
                await TestAssert.ThrowsAsync<TransactionValidationException>(() => service.CommitApplyAsync(preview, a), "external replacement before commit");
                await TestAssert.ThrowsAsync<IOException>(() => a.ClearAsync(), "stale clear");
                await TestAssert.ThrowsAsync<IOException>(() => a.RemoveAsync(scale.Id), "stale removal");
                await TestAssert.ThrowsAsync<IOException>(() => a.ApplyBatchAsync([other], []), "stale batch");
                Assert(newer.SequenceEqual(File.ReadAllBytes(a.DraftPath)), "newer draft retained byte for byte");
                await b.ClearAsync();
                await TestAssert.ThrowsAsync<TransactionValidationException>(() => service.CommitApplyAsync(preview, a), "external deletion before commit");
                await TestAssert.ThrowsAsync<IOException>(() => a.UpsertAsync(scale), "stale editor cannot recreate deleted draft");
                Assert(!File.Exists(a.DraftPath), "external deletion retained");

                await a.LoadAsync();
                await a.UpsertAsync(scale);
                preview = await service.PrepareApplyAsync(root, [scale]);
                await b.LoadAsync();
                await b.UpsertAsync(other);
                await a.LoadAsync();
                await TestAssert.ThrowsAsync<TransactionValidationException>(() => service.CommitApplyAsync(preview, a), "reloaded store cannot authorize earlier preview");
                Assert(service.ListBackups(root).Count == 0 && !Directory.Exists(Path.Combine(root, "logs"))
                    && File.Exists(path) == !inherited && SourceFiles.Equal(before, SourceFiles.Read(root, ScalePath)), "no formal writes on conflict");
                var fresh = await service.PrepareApplyAsync(root, [scale]);
                var committed = await service.CommitApplyAsync(fresh, a);
                await b.LoadAsync();
                Assert(committed.Succeeded && committed.Warnings.Count == 0 && b.Operations.Single().Id == other.Id
                    && File.ReadAllText(path).Contains(" = 4"), "fresh partial commit retains unselected draft");
            }
            finally { DeleteTemporaryFixture(root); }
        }
    }
}
