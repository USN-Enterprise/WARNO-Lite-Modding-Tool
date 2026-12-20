using System.Security.Cryptography;
using System.Text.Json;
using WarnoLiteModdingTool.Core.Transactions;

namespace WarnoLiteModdingTool.Core.Drafts;

public sealed class DraftStore : IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly SemaphoreSlim _gate = new(1, 1);
    private DraftDocument _document = DraftDocument.Empty;
    private bool _blocked;
    private byte[]? _persistedBytes; // SHA-256 of the persisted bytes, not a second copy of the JSON.

    public DraftStore(string projectRoot)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectRoot);
        ProjectRoot = Path.GetFullPath(projectRoot);
        EditorDirectory = Path.Combine(ProjectRoot, ".warno-editor");
        DraftPath = Path.Combine(EditorDirectory, "draft-v1.json");
    }

    public string ProjectRoot { get; }

    public string EditorDirectory { get; }

    public string DraftPath { get; }

    public IReadOnlyList<DraftOperation> Operations => _document.Operations;

    public bool IsBlocked => _blocked;
    internal string? PersistedRevision => _persistedBytes is null ? null : Convert.ToHexString(_persistedBytes);
    // The owner may prepare immutable display analysis before publishing a persisted revision.
    // No callback is required for headless transactions or old-reader compatibility.
    public Func<IReadOnlyList<DraftOperation>, CancellationToken, Task>? PrepareChangeAsync { get; set; }

    public async Task<DraftLoadResult> LoadAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (!File.Exists(DraftPath))
            {
                _persistedBytes = null;
                _document = DraftDocument.Empty;
                _blocked = false;
                return new DraftLoadResult(_document, null, false);
            }

            byte[]? loadedRevision = null;
            try
            {
                await using var input = new FileStream(DraftPath, FileMode.Open, FileAccess.Read, FileShare.Read, 65536, FileOptions.Asynchronous | FileOptions.SequentialScan);
                loadedRevision = await SHA256.HashDataAsync(input, cancellationToken);
                input.Position = 0;
                var prefix = new byte[3]; var prefixLength = await input.ReadAsync(prefix, cancellationToken);
                input.Position = prefixLength == 3 && prefix.AsSpan().SequenceEqual(new byte[] { 0xef, 0xbb, 0xbf }) ? 3 : 0;
                var document = await JsonSerializer.DeserializeAsync<DraftDocument>(input, JsonOptions, cancellationToken)
                    ?? throw new JsonException("草稿内容为空。");
                if (document.Operations is null || document.Operations.Any(o => o is null))
                    throw new JsonException("草稿操作列表无效 / Invalid draft operations");
                if (document.Operations.Count != 0 && document.TemplateDigest is {} digest && digest != ModSources.Open(ProjectRoot,true)?.Digest)
                {
                    _persistedBytes = loadedRevision;
                    _blocked = true;
                    return new DraftLoadResult(DraftDocument.Empty, "基础包与草稿不匹配，已保留草稿 / Template changed, drafts preserved", true);
                }
                if (document.SchemaVersion is not (1 or 2 or 3 or 4 or 5 or 6 or 7 or 8 or 9 or 10 or 11 or 12 or 13 or 14 or 15 or 16) ||
                    document.Operations.Any(o => !Enum.IsDefined(o.TargetKind) || Units.UnitCapabilities.RequiredSchema(o) > document.SchemaVersion || o.MissileMotion?.Any(b => b.EntityOnly) == true && document.SchemaVersion < 11 || o.TargetKind == DraftTargetKind.MissileDebugRepair && document.SchemaVersion < 10 || o.MissileMotion is not null && document.SchemaVersion < 9 || o.TargetKind == DraftTargetKind.SourceFile && (o.Source is null || document.SchemaVersion < 6) || Units.UnitDeletionV2.IsNew(o) && document.SchemaVersion < 7 || (o.ApBindings is not null || o.TargetKind == DraftTargetKind.DamageDistance && Weapons.DamageDistance.Read(o).Version == 2) && document.SchemaVersion < 8))
                {
                    _persistedBytes = loadedRevision;
                    _blocked = true;
                    return new DraftLoadResult(
                        DraftDocument.Empty,
                        $"不支持的草稿版本：{document.SchemaVersion}。原文件已保留，请使用兼容版本打开。",
                        true);
                }

                _document = document with
                {
                    Operations = document.Operations
                        .GroupBy(item => item.Id, StringComparer.Ordinal)
                        .Select(group => group.OrderByDescending(item => item.UpdatedUtc).First())
                        .OrderBy(item => item.UpdatedUtc)
                        .ToArray()
                };
                _persistedBytes = loadedRevision;
                _blocked = false;
                return new DraftLoadResult(_document, null, false);
            }
            catch (Exception exception) when (exception is JsonException or NotSupportedException or InvalidDataException)
            {
                _persistedBytes = loadedRevision;
                _blocked = true;
                return new DraftLoadResult(
                    DraftDocument.Empty,
                    $"草稿无法解析，原文件已保留：{exception.Message}",
                    true);
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task UpsertAsync(DraftOperation operation, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            EnsureWritableState();
            var operations = _document.Operations
                .Where(item => !string.Equals(item.Id, operation.Id, StringComparison.Ordinal))
                .Append(operation)
                .OrderBy(item => item.UpdatedUtc)
                .ToArray();
            var candidate = Candidate(operations);
            await SaveCandidateAsync(candidate, cancellationToken);
            _document = candidate;
        }
        finally
        {
            _gate.Release();
        }
    }

    public Task ApplyBatchAsync(
        IReadOnlyList<DraftOperation> upserts,
        IReadOnlyList<string> removeOperationIds,
        CancellationToken cancellationToken = default) =>
        ApplyBatchCoreAsync(upserts, removeOperationIds, null, cancellationToken);

    internal Task RemoveCommittedAsync(IReadOnlyList<string> ids, string revision) =>
        ApplyBatchCoreAsync([], ids, revision, CancellationToken.None);

    private async Task ApplyBatchCoreAsync(
        IReadOnlyList<DraftOperation> upserts,
        IReadOnlyList<string> removeOperationIds,
        string? expectedRevision,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(upserts);
        ArgumentNullException.ThrowIfNull(removeOperationIds);
        await _gate.WaitAsync(cancellationToken);
        try
        {
            EnsureWritableState();
            if (expectedRevision is not null && expectedRevision != PersistedRevision)
                throw new IOException(RevisionConflict);
            var upsertById = upserts
                .GroupBy(item => item.Id, StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.Last(), StringComparer.Ordinal);
            var removals = removeOperationIds.ToHashSet(StringComparer.Ordinal);
            var operations = _document.Operations
                .Where(item => !removals.Contains(item.Id) && !upsertById.ContainsKey(item.Id))
                .Concat(upsertById.Values)
                .OrderBy(item => item.UpdatedUtc)
                .ToArray();
            if (operations.Length == 0)
            {
                ClearOwnedFiles();
                _document = DraftDocument.Empty;
                return;
            }

            var candidate = Candidate(operations);
            await SaveCandidateAsync(candidate, cancellationToken);
            _document = candidate;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task RemoveAsync(string operationId, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            EnsureWritableState();
            var operations = _document.Operations
                .Where(item => !string.Equals(item.Id, operationId, StringComparison.Ordinal))
                .ToArray();
            if (operations.Length == 0)
            {
                ClearOwnedFiles();
                _document = DraftDocument.Empty;
                return;
            }

            var candidate = Candidate(operations);
            await SaveCandidateAsync(candidate, cancellationToken);
            _document = candidate;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task ClearAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            ClearOwnedFiles();
            _document = DraftDocument.Empty;
            _blocked = false;
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Dispose() { PrepareChangeAsync = null; _gate.Dispose(); }

    private DraftDocument Candidate(IReadOnlyList<DraftOperation> operations)
    {
        var advanced = operations.Any(o => o.TargetKind == DraftTargetKind.WeaponStructure || o.TargetKind == DraftTargetKind.UnitCreate && Units.UnitCreation.Read(o).WeaponStructures.Count > 0);
        var ammo = operations.Any(o => o.InsertAmmoField || Weapons.AmmoProfessional.RequiresV3(o.FieldKey)
            || o.TargetKind == DraftTargetKind.WeaponStructure && Weapons.WeaponStructure.Read(o).AmmoFields.Values.Any(f => f.Keys.Any(Weapons.AmmoProfessional.RequiresV3))
            || o.TargetKind == DraftTargetKind.UnitCreate && Units.UnitCreation.Read(o).WeaponStructures.Any(s => s.AmmoFields.Values.Any(f => f.Keys.Any(Weapons.AmmoProfessional.RequiresV3)))
            || o.TargetKind == DraftTargetKind.WeaponBatch && Weapons.WeaponBatch.ReadCells(o).Any(c => c.InsertAmmoField || Weapons.AmmoProfessional.RequiresV3(c.Key)));
        var aviation = operations.Any(o => Units.AviationMovement.IsField(o.FieldKey) || o.GroupId?.StartsWith("aviation-speed:", StringComparison.Ordinal) == true || o.TargetKind == DraftTargetKind.UnitCreate && Units.UnitCreation.Read(o).Fields.Keys.Any(k => Units.AviationMovement.IsField(k) || k == Units.AviationMovement.Speed));
        var template = ModSources.Open(ProjectRoot)?.Digest;
        if (_document.Operations.Count > 0 && _document.TemplateDigest is {} original && original != template)
            throw new IOException("模板已变化，请重新打开项目 / Template changed, reopen project");
        var capabilitySchema = operations.Select(Units.UnitCapabilities.RequiredSchema).DefaultIfEmpty(1).Max();
        return new(Math.Max(_document.SchemaVersion, capabilitySchema >= 12 ? capabilitySchema : template is not null || operations.Any(o => o.MissileMotion?.Any(b => b.EntityOnly) == true || o.FieldKey.Contains(".ui.")) ? 11 : operations.Any(Weapons.MissileDebugRepair.IsRepair) ? 10 : operations.Any(o => o.MissileMotion is not null) ? 9 : operations.Any(o => o.ApBindings is not null || o.TargetKind == DraftTargetKind.DamageDistance && Weapons.DamageDistance.Read(o).Version == 2) ? 8 : operations.Any(Units.UnitDeletionV2.IsNew) ? 7 : operations.Any(o => o.TargetKind == DraftTargetKind.SourceFile) ? 6 : aviation ? 5 : operations.Any(o => o.TargetKind is DraftTargetKind.DamageRule or DraftTargetKind.DamageDistance) ? 4 : ammo ? 3 : advanced ? 2 : 1), DateTimeOffset.UtcNow, operations) { TemplateDigest = template };
    }

    private async Task SaveCandidateAsync(DraftDocument candidate, CancellationToken cancellationToken)
    {
        if (PrepareChangeAsync is { } prepare) await prepare(candidate.Operations, cancellationToken).ConfigureAwait(false);
        await Task.Run(VerifyRevision, cancellationToken);
        await SourceWorkspace.SourceEditing.CheckCoexistence(ProjectRoot, candidate.Operations, cancellationToken);
        Directory.CreateDirectory(EditorDirectory);
        var temporary = Path.Combine(EditorDirectory, $"draft-v1.{Guid.NewGuid():N}.tmp");
        try
        {
            await Task.Run(async () =>
            {
                await using var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None, 65536, FileOptions.Asynchronous);
                await JsonSerializer.SerializeAsync(output, candidate, JsonOptions, cancellationToken);
                await output.FlushAsync(cancellationToken); output.Flush(true);
            }, cancellationToken);
            var savedFingerprint = await Task.Run(() => SourceWorkspace.SourceFingerprint.File(temporary),cancellationToken);
            await Task.Run(() =>
            {
                using var writer = EnterDraftWrite();
                VerifyRevision();
                if (candidate.SchemaVersion > _document.SchemaVersion && _persistedBytes is not null)
                    File.Copy(DraftPath, Path.Combine(EditorDirectory, $"draft-before-structure-{Guid.NewGuid():N}.json"), false);
                File.Move(temporary, DraftPath, overwrite: _persistedBytes is not null);
            }, cancellationToken);
            _persistedBytes = savedFingerprint;
        }
        finally
        {
            if (File.Exists(temporary))
            {
                File.Delete(temporary);
            }
        }
    }

    private void ClearOwnedFiles()
    {
        if (!Directory.Exists(EditorDirectory))
        {
            VerifyRevision();
            return;
        }
        using (EnterDraftWrite())
        {
            VerifyRevision();
            if (_persistedBytes is not null)
            {
                File.Delete(DraftPath);
                _persistedBytes = null;
            }
        }

        if (Directory.Exists(EditorDirectory) && !Directory.EnumerateFileSystemEntries(EditorDirectory).Any())
        {
            Directory.Delete(EditorDirectory);
        }
    }

    private void EnsureWritableState()
    {
        if (_blocked)
        {
            throw new InvalidOperationException("现有草稿损坏或版本不兼容；请先清空草稿。");
        }
    }
    private const string RevisionConflict = "草稿已变化，请重新打开项目并预览 / Drafts changed; reopen the project and preview again";

    // Serialize the final compare-and-replace across stores, including creation of the first draft.
    private FileStream EnterDraftWrite() => new(Path.Combine(EditorDirectory, "draft-write.lock"),
        FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose);

    private void VerifyRevision()
    {
        if (!SourceWorkspace.SourceFiles.Equal(SourceWorkspace.SourceFingerprint.File(DraftPath), _persistedBytes))
            throw new IOException(RevisionConflict);
    }

    // Keep the reviewed file open without write/delete sharing until all formal writes finish.
    internal async Task<FileStream> PinRevisionAsync(string revision, CancellationToken token)
    {
        if (_blocked || revision != PersistedRevision) throw new TransactionValidationException(RevisionConflict);
        FileStream stream;
        try
        {
            stream = new FileStream(DraftPath, FileMode.Open, FileAccess.Read, FileShare.Read, 65536,
                FileOptions.Asynchronous | FileOptions.SequentialScan);
        }
        catch (FileNotFoundException) { throw new TransactionValidationException(RevisionConflict); }
        catch (DirectoryNotFoundException) { throw new TransactionValidationException(RevisionConflict); }
        try
        {
            if (revision != Convert.ToHexString(await SHA256.HashDataAsync(stream, token)))
                throw new TransactionValidationException(RevisionConflict);
            return stream;
        }
        catch
        {
            stream.Dispose();
            throw;
        }
    }
}
