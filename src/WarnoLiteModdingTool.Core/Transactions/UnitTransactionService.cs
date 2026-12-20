using System.Text;
using WarnoLiteModdingTool.Core.Drafts;
using WarnoLiteModdingTool.Core.Ndf;

namespace WarnoLiteModdingTool.Core.Transactions;

public sealed class UnitTransactionService(UnitApplyPlanner? planner = null)
{
    private readonly UnitApplyPlanner _planner = planner ?? new UnitApplyPlanner();

    public Task<ApplyPreview> PrepareApplyAsync(
        string projectRoot,
        IReadOnlyList<DraftOperation> operations,
        CancellationToken cancellationToken = default) =>
        _planner.PrepareAsync(projectRoot, operations, cancellationToken);

    public IReadOnlyList<BackupSummary> ListBackups(string projectRoot) =>
        new TransactionBackupStore(projectRoot).List();

    public async Task<TransactionResult> CommitApplyAsync(
        ApplyPreview preview,
        DraftStore draftStore,
        CancellationToken cancellationToken = default)
    {
        if (preview.TemplateDigest != ModSources.Open(preview.ProjectRoot, true)?.Digest)
            throw new TransactionValidationException("基础包已变化，请重新预览 / Template changed");
        if (preview.SourceSnapshot is not null) return await SourceWorkspace.SourceTransactions.Commit(preview, draftStore, cancellationToken);
        using var projectGate = ProjectWriteGate.Enter(preview.ProjectRoot);
        SourceWorkspace.SourceTransactions.EnsureRecovered(preview.ProjectRoot);
        await SourceWorkspace.SourceEditing.CheckCoexistence(preview.ProjectRoot, draftStore.Operations, cancellationToken);
        if (!string.Equals(Path.GetFullPath(draftStore.ProjectRoot), Path.GetFullPath(preview.ProjectRoot), StringComparison.OrdinalIgnoreCase))
        {
            throw new TransactionValidationException("草稿存储与应用项目不一致。");
        }

        var currentById = draftStore.Operations.ToDictionary(o => o.Id, StringComparer.Ordinal);
        // A preview made before the first save may only apply that exact set of operations.
        // An existing draft always stays bound to its original on-disk revision, including partial applies.
        var revision = preview.DraftRevision ?? draftStore.PersistedRevision;
        if (revision is null || (preview.DraftRevision is null && currentById.Count != preview.Operations.Count) ||
            !preview.Operations.All(operation => currentById.TryGetValue(operation.Id, out var current) &&
            System.Text.Json.JsonSerializer.Serialize(current) == System.Text.Json.JsonSerializer.Serialize(operation)))
        {
            throw new TransactionValidationException("预览后草稿已变化，请重新预览。");
        }

        if (preview.UnitReadDependencies is { } unitDependencies)
        {
            if (preview.FullNdfReview) MissileRepairPlanner.VerifyInputs(preview, cancellationToken);
            var inputs = preview.FullNdfReview
                ? SourceWorkspace.SourceFiles.Discover(preview.ProjectRoot).Files.Select(f => f.Path).Where(p => SourceWorkspace.SourceFiles.IsNdf(p) && !p.StartsWith(".warno-editor/", StringComparison.OrdinalIgnoreCase) && !p.StartsWith(".git/", StringComparison.OrdinalIgnoreCase))
                : Units.UnitProjectGraph.InputFiles(preview.ProjectRoot);
            var paths=inputs.Append(Units.UnitCreationHistory.LedgerPath).ToHashSet(StringComparer.OrdinalIgnoreCase);
            if(!paths.SetEquals(unitDependencies.Keys) || !preview.FullNdfReview && unitDependencies.Any(p=>!(ModSources.Exists(Path.Combine(preview.ProjectRoot,p.Key))?ModSources.ReadAllBytes(Path.Combine(preview.ProjectRoot,p.Key)):Array.Empty<byte>()).AsSpan().SequenceEqual(p.Value)))
                throw new TransactionValidationException("单位或能力引用在预览后变化，请重新预览");
            if(preview.DraftReview is not null && System.Text.Json.JsonSerializer.Serialize(preview.DraftReview) != System.Text.Json.JsonSerializer.Serialize(draftStore.Operations))
                throw new TransactionValidationException("关联草稿在预览后变化，请重新预览");
        }
        if (preview.DeletionReview is { } deletionReview)
        {
            var current = new Units.UnitProjectGraph(preview.ProjectRoot, deletionScope: true);
            if (!current.CatalogPaths.SequenceEqual(deletionReview.CatalogPaths) || !current.CoverageIssues.Order().SequenceEqual(deletionReview.CoverageIssues.Order()) ||
                current.Dependencies.Count != deletionReview.Dependencies.Count || current.Dependencies.Any(p => !deletionReview.Dependencies.TryGetValue(p.Key, out var bytes) || !bytes.AsSpan().SequenceEqual(p.Value)))
                throw new TransactionValidationException("删除扫描范围或内容已变化，请重新预览 / Deletion scan changed; review again");
            if (preview.DraftReview is not null && System.Text.Json.JsonSerializer.Serialize(preview.DraftReview) != System.Text.Json.JsonSerializer.Serialize(draftStore.Operations))
                throw new TransactionValidationException("关联草稿已变化，请重新预览 / Related drafts changed; review again");
        }
        if (preview.WeaponReadDependencies.Count > 0)
        {
            var paths = Units.UnitProjectGraph.InputFiles(preview.ProjectRoot).ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (!paths.SetEquals(preview.WeaponReadDependencies.Keys))
                throw new TransactionValidationException("武器关联文件集已变化，请重新预览 / Weapon dependency file set changed; preview again");
            foreach (var pair in preview.WeaponReadDependencies.Where(p => !preview.Files.Any(f => f.RelativePath.Equals(p.Key, StringComparison.OrdinalIgnoreCase))))
                if (!ModSources.ReadAllBytes(TextFileSnapshot.ResolveInsideRoot(preview.ProjectRoot, pair.Key)).AsSpan().SequenceEqual(pair.Value))
                    throw new TransactionValidationException("武器关联在预览后变化，请重新预览 / Weapon dependencies changed; preview again: " + pair.Key);
        }
        foreach(var pair in preview.PictureReadDependencies)
        {
            var path=TextFileSnapshot.ResolveInsideRoot(preview.ProjectRoot,pair.Key);
            if(!(ModSources.Exists(path)?ModSources.ReadAllBytes(path):Array.Empty<byte>()).AsSpan().SequenceEqual(pair.Value))
                throw new TransactionValidationException("图片在预览后变化，请重新预览");
        }
        if(preview.ReadDependencies.Count>0)
        {
            var current=WarnoLiteModdingTool.Core.Units.ExperienceCatalog.Load(preview.ProjectRoot);
            if(current.Dependencies.Count!=preview.ReadDependencies.Count || preview.ReadDependencies.Any(pair=>!current.Dependencies.TryGetValue(pair.Key,out var bytes)||!bytes.AsSpan().SequenceEqual(pair.Value)))
                throw new TransactionValidationException("经验配置在预览后变化，请重新预览。");
        }
        if (preview.ExperienceReview is not null)
        {
            try
            {
                var current = Rules.ExperienceWorkspace.Load(preview.ProjectRoot);
                if (current.Review(preview.Operations) != preview.ExperienceReview)
                    throw new TransactionValidationException("经验路线或共享影响在预览后变化，请重新加载并预览。");
            }
            catch (Exception ex) when (ex is InvalidOperationException or InvalidDataException or IOException)
            { throw new TransactionValidationException("经验路线复核失败：" + ex.Message); }
        }
        var backupStore = new TransactionBackupStore(preview.ProjectRoot);
        TransactionManifest manifest;
        using (await draftStore.PinRevisionAsync(revision, cancellationToken))
        {
            manifest = await ExecuteAsync(
                backupStore,
                preview.BackupId,
                "Apply",
                null,
                preview.Files,
                preview.Operations,
                preview.TemplateDigest, cancellationToken);
        }
        var warnings = preview.DeletionWarnings.ToList();
        try
        {
            await draftStore.RemoveCommittedAsync(preview.Operations.Select(o => o.Id).ToArray(), revision);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            warnings.Add($"正式文件已应用，但草稿清理失败：{exception.Message}");
        }

        manifest = manifest with
        {
            State = warnings.Count == 0 ? "Completed" : "CompletedWithWarning",
            CompletedUtc = DateTimeOffset.UtcNow,
            Error = warnings.Count == 0 ? null : string.Join("；", warnings)
        };
        try
        {
            await backupStore.SaveAsync(manifest, CancellationToken.None);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            warnings.Add($"事务已提交，但备份状态收尾失败：{exception.Message}");
        }

        return new TransactionResult(
            true,
            preview.BackupId,
            warnings.Count == 0 ? "应用完成" : preview.DeletionWarnings.Length > 0 ? "已强行删除，存在残留或未验证范围 / Force deletion completed with unresolved references or unverified scope" : "应用完成，但有收尾警告",
            preview.LogRelativePath,
            warnings);
    }

    public RestorePreview PrepareRestore(string projectRoot, string sourceBackupId)
    {
        var root = Path.GetFullPath(projectRoot);
        var backupStore = new TransactionBackupStore(root);
        var sourceManifest = backupStore.Load(sourceBackupId);
        var digest = ModSources.Open(root, true)?.Digest;
        if (sourceManifest.SchemaVersion >= 2 && sourceManifest.TemplateDigest != digest &&
            sourceManifest.Files.Any(f => !f.Existed && f.Kind == nameof(FormalTextFileKind.Ndf)))
            throw new TransactionValidationException("备份依赖的基础包已变化，无法安全撤销覆盖 / Backup template changed");
        var files = new List<PlannedFileChange>();
        foreach (var file in sourceManifest.Files.Where(item => !string.Equals(item.Kind, FormalTextFileKind.Log.ToString(), StringComparison.Ordinal)))
        {
            var fullPath = TextFileSnapshot.ResolveInsideRoot(root, file.RelativePath);
            var currentExists = File.Exists(fullPath);
            var currentBytes = currentExists ? File.ReadAllBytes(fullPath) : [];
            var candidate = file.Existed ? backupStore.ReadOriginal(sourceBackupId, file) : [];
            var kind = Enum.TryParse<FormalTextFileKind>(file.Kind, out var parsedKind)
                ? parsedKind
                : throw new InvalidDataException($"备份文件类型无效：{file.Kind}");
            if (file.Existed)
            {
                ValidateRestoredContent(file.RelativePath, kind, candidate);
            }

            files.Add(new PlannedFileChange(
                file.RelativePath,
                fullPath,
                kind,
                file.Existed ? PlannedFileAction.Write : PlannedFileAction.Delete,
                currentExists,
                currentBytes,
                candidate,
                currentExists ? File.GetLastWriteTimeUtc(fullPath) : null,
                [$"恢复 `{file.RelativePath}` 到备份 {sourceBackupId} 的应用前状态"]));
        }

        if (files.Count == 0)
        {
            throw new TransactionValidationException($"备份没有可恢复的正式文件：{sourceBackupId}");
        }

        var restoreId = UnitApplyPlanner.CreateBackupId("restore");
        var preparedUtc = DateTimeOffset.UtcNow;
        var validation = new[]
        {
            sourceManifest.SchemaVersion == 1
                ? "旧版备份缺少内容摘要，完整性未验证 / Legacy backup integrity unverified"
                : $"已核验源备份 {sourceBackupId} 的原件、摘要和路径",
            $"将恢复 {files.Count} 个正式文件",
            "恢复前会先备份这些文件的当前状态"
        };
        var logRelative = Normalize(Path.Combine("logs", $"WARNO Lite Modding Tool-{restoreId}.md"));
        var logSnapshot = TextFileSnapshot.Load(root, logRelative, FormalTextFileKind.Log, allowMissing: true);
        if (logSnapshot.Existed)
        {
            throw new TransactionValidationException($"恢复日志已存在：{logRelative}");
        }

        var log = BuildRestoreLog(restoreId, sourceBackupId, preparedUtc, files, validation);
        files.Add(UnitApplyPlanner.ToWriteChange(logSnapshot, log, ["写入本次恢复记录"]));
        return new RestorePreview(root, sourceBackupId, restoreId, preparedUtc, files, validation)
        { TemplateDigest = digest, LegacyBackup = sourceManifest.SchemaVersion == 1 };
    }

    public async Task<TransactionResult> CommitRestoreAsync(
        RestorePreview preview,
        CancellationToken cancellationToken = default)
    {
        using var projectGate = ProjectWriteGate.Enter(preview.ProjectRoot);
        SourceWorkspace.SourceTransactions.EnsureRecovered(preview.ProjectRoot, false);
        using var drafts = new DraftStore(preview.ProjectRoot);
        if ((await drafts.LoadAsync(cancellationToken)).IsBlocked || drafts.Operations.Any(o => o.TargetKind == DraftTargetKind.SourceFile)) throw new InvalidOperationException("请先处理源码草稿 / Resolve source drafts before restoring");
        var backupStore = new TransactionBackupStore(preview.ProjectRoot);
        if (preview.TemplateDigest != ModSources.Open(preview.ProjectRoot, true)?.Digest)
            throw new TransactionValidationException("恢复预览后基础包已变化 / Template changed after restore preview");
        var source = backupStore.Load(preview.SourceBackupId);
        var originals = source.Files.Where(f => f.Kind != nameof(FormalTextFileKind.Log)).ToArray();
        if (originals.Length != preview.Files.Count(f => f.Kind != FormalTextFileKind.Log) ||
            preview.LegacyBackup != (source.SchemaVersion == 1))
            throw new TransactionValidationException("恢复预览后备份清单已变化 / Backup manifest changed");
        foreach (var original in originals)
        {
            var target = preview.Files.Single(f => f.RelativePath == original.RelativePath);
            if (original.Existed != (target.Action == PlannedFileAction.Write) || original.Kind != target.Kind.ToString() ||
                !backupStore.ReadOriginal(source.BackupId, original).AsSpan().SequenceEqual(target.CandidateBytes))
                throw new TransactionValidationException("恢复预览后备份原件已变化 / Backup changed: " + original.RelativePath);
        }
        var manifest = await ExecuteAsync(
            backupStore,
            preview.RestoreBackupId,
            "Restore",
            preview.SourceBackupId,
            preview.Files,
            [],
            preview.TemplateDigest, cancellationToken);
        manifest = manifest with { State = "Completed", CompletedUtc = DateTimeOffset.UtcNow };
        var warnings = new List<string>();
        try
        {
            await backupStore.SaveAsync(manifest, CancellationToken.None);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            warnings.Add($"恢复已提交，但备份状态收尾失败：{exception.Message}");
        }

        return new TransactionResult(
            true,
            preview.RestoreBackupId,
            warnings.Count == 0 ? "恢复完成" : "恢复完成，但有收尾警告",
            preview.Files.Single(item => item.Kind == FormalTextFileKind.Log).RelativePath,
            warnings);
    }

    private static async Task<TransactionManifest> ExecuteAsync(
        TransactionBackupStore backupStore,
        string backupId,
        string kind,
        string? sourceBackupId,
        IReadOnlyList<PlannedFileChange> changes,
        IReadOnlyList<DraftOperation> operations,
        string? templateDigest, CancellationToken cancellationToken)
    {
        var deletionPaths = operations.Any(Units.UnitDeletionV2.IsNew)
            ? changes.Where(f => f.Kind == FormalTextFileKind.Ndf).Select(f => f.RelativePath).ToHashSet(StringComparer.OrdinalIgnoreCase)
            : kind == "Restore" && sourceBackupId is not null
                ? backupStore.Load(sourceBackupId).Files.Where(f => f.Kind == nameof(FormalTextFileKind.Ndf)).Select(f => f.RelativePath).ToHashSet(StringComparer.OrdinalIgnoreCase) : null;
        var missilePaths = operations.Where(Weapons.MissileDebugRepair.IsRepair).Select(o => Normalize(o.RelativeSourceFile))
            .Concat(operations.SelectMany(o => o.MissileMotion ?? []).Select(b => Normalize(b.EntityFile))).ToArray();
        if (missilePaths.Length > 0)
        {
            deletionPaths ??= new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            deletionPaths.UnionWith(missilePaths);
        }
        ValidatePlannedFiles(backupStore.ProjectRoot, changes, deletionPaths);
        var manifest = await backupStore.CreateAsync(
            backupId,
            kind,
            sourceBackupId,
            changes,
            operations,
            cancellationToken);
        var temporaryFiles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var committed = new List<string>();
        try
        {
            if (manifest.TemplateDigest != templateDigest)
                throw new TransactionValidationException("基础包已变化 / Template changed");
            VerifyCurrentFiles(changes);
            foreach (var change in changes.Where(item => item.Action == PlannedFileAction.Write))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var directory = Path.GetDirectoryName(change.FullPath)!;
                Directory.CreateDirectory(directory);
                var temporary = Path.Combine(directory, $".{Path.GetFileName(change.FullPath)}.{backupId}.tmp");
                if (File.Exists(temporary))
                {
                    throw new IOException($"事务临时文件已存在：{temporary}");
                }

                await WriteFlushedAsync(temporary, change.CandidateBytes, cancellationToken);
                temporaryFiles[change.RelativePath] = temporary;
            }

            foreach (var file in manifest.Files.Where(f => f.Existed))
                _ = backupStore.ReadOriginal(backupId, file);
            if (templateDigest != ModSources.Open(backupStore.ProjectRoot, true)?.Digest)
                throw new TransactionValidationException("基础包已变化 / Template changed");
            manifest = manifest with { State = "Committing" };
            await backupStore.SaveAsync(manifest, cancellationToken);
            foreach (var change in changes)
            {
                cancellationToken.ThrowIfCancellationRequested();
                VerifyCurrentFile(change);
                if (change.Action == PlannedFileAction.Write)
                {
                    File.Move(temporaryFiles[change.RelativePath], change.FullPath, change.Existed);
                }
                else if (File.Exists(change.FullPath))
                {
                    File.Delete(change.FullPath);
                }

                committed.Add(change.RelativePath);
                manifest = manifest with { CommittedFiles = committed.ToArray() };
                await backupStore.SaveAsync(manifest, cancellationToken);
            }

            manifest = manifest with
            {
                State = "Committed",
                CompletedUtc = DateTimeOffset.UtcNow,
                CommittedFiles = committed.ToArray()
            };
            await backupStore.SaveAsync(manifest, cancellationToken);
            return manifest;
        }
        catch (Exception exception)
        {
            var rollbackErrors = await RollBackAsync(backupStore, manifest, changes, committed);
            manifest = manifest with
            {
                State = rollbackErrors.Count == 0 ? "RolledBack" : "RecoveryRequired",
                CompletedUtc = DateTimeOffset.UtcNow,
                CommittedFiles = committed.ToArray(),
                Error = rollbackErrors.Count == 0
                    ? exception.Message
                    : $"{exception.Message}；回滚失败：{string.Join("；", rollbackErrors)}"
            };
            try
            {
                await backupStore.SaveAsync(manifest, CancellationToken.None);
            }
            catch
            {
                // The original exception plus the durable backup directory are more useful than masking the failure.
            }

            throw new IOException(
                rollbackErrors.Count == 0
                    ? $"事务失败，已回滚。备份编号：{backupId}。{exception.Message}"
                    : $"事务失败且需要人工恢复。备份编号：{backupId}。{string.Join("；", rollbackErrors)}",
                exception);
        }
        finally
        {
            foreach (var temporary in temporaryFiles.Values)
            {
                if (File.Exists(temporary))
                {
                    File.Delete(temporary);
                }
            }
        }
    }

    private static void VerifyCurrentFiles(IReadOnlyList<PlannedFileChange> changes)
    {
        foreach (var change in changes)
        {
            VerifyCurrentFile(change);
        }
    }

    private static void ValidatePlannedFiles(string projectRoot, IReadOnlyList<PlannedFileChange> changes, IReadOnlySet<string>? deletionPaths = null)
    {
        if (changes.Count == 0 || changes.Select(item => item.RelativePath).Distinct(StringComparer.OrdinalIgnoreCase).Count() != changes.Count)
        {
            throw new TransactionValidationException("事务文件清单为空或包含重复路径。");
        }

        foreach (var change in changes)
        {
            var relative = Normalize(change.RelativePath);
            var expected = TextFileSnapshot.ResolveInsideRoot(projectRoot, relative);
            if (!string.Equals(expected, Path.GetFullPath(change.FullPath), StringComparison.OrdinalIgnoreCase))
            {
                throw new TransactionValidationException($"事务文件身份不一致：{relative}");
            }

            var allowed = change.Kind switch
            {
                FormalTextFileKind.Binary => relative.StartsWith("GameData/Assets/2D/", StringComparison.OrdinalIgnoreCase) && relative.EndsWith(".png", StringComparison.OrdinalIgnoreCase),
                FormalTextFileKind.Ndf => relative.StartsWith("GameData/", StringComparison.OrdinalIgnoreCase) || relative.StartsWith("CommonData/", StringComparison.OrdinalIgnoreCase) || deletionPaths?.Contains(relative) == true && SourceWorkspace.SourceFiles.IsNdf(relative) && !relative.StartsWith(".warno-editor/", StringComparison.OrdinalIgnoreCase),
                FormalTextFileKind.Csv => relative.StartsWith("GameData/", StringComparison.OrdinalIgnoreCase),
                FormalTextFileKind.Metadata => relative == Units.UnitCreationHistory.LedgerPath,
                FormalTextFileKind.Log => relative.StartsWith("logs/", StringComparison.OrdinalIgnoreCase),
                _ => false
            };
            if (!allowed)
            {
                throw new TransactionValidationException($"事务文件不在允许目录：{relative}");
            }
            if (change.Kind == FormalTextFileKind.Ndf) _ = SourceWorkspace.SourceFiles.Resolve(projectRoot, relative);
        }
    }

    private static void VerifyCurrentFile(PlannedFileChange change)
    {
        var exists = File.Exists(change.FullPath);
        if (exists != change.Existed || (exists && !File.ReadAllBytes(change.FullPath).SequenceEqual(change.OriginalBytes)))
        {
            throw new TransactionValidationException($"预览后文件已变化：{change.RelativePath}");
        }
    }

    private static async Task<IReadOnlyList<string>> RollBackAsync(
        TransactionBackupStore backupStore,
        TransactionManifest manifest,
        IReadOnlyList<PlannedFileChange> changes,
        IReadOnlyList<string> committed)
    {
        var errors = new List<string>();
        try
        {
            foreach (var file in manifest.Files.Where(f => f.Existed && committed.Contains(f.RelativePath)))
                _ = backupStore.ReadOriginal(manifest.BackupId, file);
        }
        catch (Exception ex) { return [ex.Message]; }
        foreach (var relativePath in committed.Reverse())
        {
            try
            {
                var change = changes.Single(item => string.Equals(item.RelativePath, relativePath, StringComparison.OrdinalIgnoreCase));
                var file = manifest.Files.Single(item => string.Equals(item.RelativePath, relativePath, StringComparison.OrdinalIgnoreCase));
                if (change.Action == PlannedFileAction.Delete && File.Exists(change.FullPath) ||
                    change.Action == PlannedFileAction.Write && (!File.Exists(change.FullPath) ||
                    !File.ReadAllBytes(change.FullPath).AsSpan().SequenceEqual(change.CandidateBytes)))
                    throw new IOException("提交后出现外部修改，保留当前文件 / External edit after commit: " + relativePath);
                if (file.Existed)
                {
                    var original = backupStore.ReadOriginal(manifest.BackupId, file);
                    var directory = Path.GetDirectoryName(change.FullPath)!;
                    Directory.CreateDirectory(directory);
                    var temporary = Path.Combine(directory, $".{Path.GetFileName(change.FullPath)}.{manifest.BackupId}.rollback.tmp");
                    if (File.Exists(temporary))
                    {
                        File.Delete(temporary);
                    }

                    await WriteFlushedAsync(temporary, original, CancellationToken.None);
                    File.Move(temporary, change.FullPath, true);
                }
                else if (File.Exists(change.FullPath))
                {
                    File.Delete(change.FullPath);
                }
            }
            catch (Exception exception)
            {
                errors.Add($"{relativePath}: {exception.Message}");
            }
        }

        return errors;
    }

    private static void ValidateRestoredContent(string relativePath, FormalTextFileKind kind, byte[] bytes)
    {
        if (kind == FormalTextFileKind.Ndf)
        {
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            {
                throw new InvalidDataException($"备份 NDF 含 BOM：{relativePath}");
            }

            var text = new UTF8Encoding(false, true).GetString(bytes);
            var scan = new NdfTopLevelScanner().Scan(text, relativePath, "units");
            if (scan.Diagnostics.Any(item => item.Severity == NdfDiagnosticSeverity.Error))
            {
                throw new InvalidDataException($"备份 NDF 结构无效：{relativePath}");
            }
        }
    }

    private static string BuildRestoreLog(
        string restoreId,
        string sourceBackupId,
        DateTimeOffset preparedUtc,
        IReadOnlyList<PlannedFileChange> files,
        IReadOnlyList<string> validation)
    {
        var builder = new StringBuilder();
        builder.AppendLine("# WARNO Lite Modding Tool 恢复记录");
        builder.AppendLine();
        builder.AppendLine($"- 恢复时间：{preparedUtc:O}");
        builder.AppendLine($"- 恢复事务备份编号：`{restoreId}`");
        builder.AppendLine($"- 来源备份编号：`{sourceBackupId}`");
        builder.AppendLine();
        builder.AppendLine("## 文件");
        builder.AppendLine();
        foreach (var file in files)
        {
            builder.AppendLine($"- `{file.RelativePath}`：恢复到来源备份记录的应用前状态");
        }

        builder.AppendLine();
        builder.AppendLine("## 校验");
        builder.AppendLine();
        foreach (var message in validation)
        {
            builder.AppendLine($"- {message}");
        }

        return builder.ToString();
    }

    private static async Task WriteFlushedAsync(string path, byte[] bytes, CancellationToken cancellationToken)
    {
        await using var stream = new FileStream(
            path,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            81920,
            FileOptions.Asynchronous | FileOptions.WriteThrough);
        await stream.WriteAsync(bytes, cancellationToken);
        await stream.FlushAsync(cancellationToken);
        stream.Flush(true);
    }

    private static string Normalize(string path) => path.Replace('\\', '/');
}
