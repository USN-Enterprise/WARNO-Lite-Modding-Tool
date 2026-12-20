using WarnoLiteModdingTool.Core.Drafts;

namespace WarnoLiteModdingTool.Core.Transactions;

public enum PlannedFileAction
{
    Write,
    Delete
}

public sealed record PlannedFileChange(
    string RelativePath,
    string FullPath,
    FormalTextFileKind Kind,
    PlannedFileAction Action,
    bool Existed,
    byte[] OriginalBytes,
    byte[] CandidateBytes,
    DateTime? OriginalLastWriteUtc,
    IReadOnlyList<string> Summaries);

public sealed record ApplyPreview(
    string ProjectRoot,
    string BackupId,
    DateTimeOffset PreparedUtc,
    IReadOnlyList<DraftOperation> Operations,
    IReadOnlyList<PlannedFileChange> Files,
    IReadOnlyList<string> ValidationMessages)
{
    public string? TemplateDigest { get; init; }
    internal string? DraftRevision { get; init; }
    public string[] ObservedFiles { get; init; } = [];
    public Dictionary<string, byte[]?>? SourceSnapshot { get; init; }
    public string[] SourceCatalogErrors { get; init; } = [];
    public bool SourceAcknowledged { get; set; }
    public Dictionary<string,byte[]> ReadDependencies {get;init;} = new();
    public Dictionary<string,byte[]> PictureReadDependencies {get;init;} = new();
    public Dictionary<string,byte[]> WeaponReadDependencies {get;init;} = new();
    public string? ExperienceReview { get; init; }
    public Dictionary<string,byte[]>? UnitReadDependencies {get;init;}
    public bool FullNdfReview { get; init; }
    public Units.UnitProjectGraph? DeletionReview { get; init; }
    public string[] DeletionWarnings { get; init; } = [];
    public IReadOnlyList<DraftOperation>? DraftReview {get;init;}
    public int FormalFileCount => Files.Count(item => item.Kind is FormalTextFileKind.Ndf or FormalTextFileKind.Csv or FormalTextFileKind.Binary);

    public string LogRelativePath => Files.Single(item => item.Kind == FormalTextFileKind.Log).RelativePath;
}

public sealed record RestorePreview(
    string ProjectRoot,
    string SourceBackupId,
    string RestoreBackupId,
    DateTimeOffset PreparedUtc,
    IReadOnlyList<PlannedFileChange> Files,
    IReadOnlyList<string> ValidationMessages)
{
    internal string? TemplateDigest { get; init; }
    public bool LegacyBackup { get; init; }
}

public sealed record TransactionResult(
    bool Succeeded,
    string BackupId,
    string Message,
    string? LogRelativePath,
    IReadOnlyList<string> Warnings);

public sealed record TransactionManifest(
    int SchemaVersion,
    string BackupId,
    string Kind,
    string? SourceBackupId,
    DateTimeOffset CreatedUtc,
    DateTimeOffset? CompletedUtc,
    string State,
    IReadOnlyList<TransactionManifestFile> Files,
    IReadOnlyList<string> CommittedFiles,
    IReadOnlyList<DraftOperation> Operations,
    string? Error)
{
    public string? TemplateDigest { get; init; }
}

public sealed record TransactionManifestFile(
    string RelativePath,
    string Kind,
    bool Existed,
    long OriginalLength,
    DateTime? OriginalLastWriteUtc,
    string? OriginalBackupPath)
{
    public Changes.ContentStamp? OriginalStamp { get; init; }
}

public sealed record BackupSummary(
    string BackupId,
    string Kind,
    string State,
    DateTimeOffset CreatedUtc,
    IReadOnlyList<string> Files,
    bool CanRestore,
    string? Error);

public sealed class TransactionValidationException(string message, string? code = null) : InvalidOperationException(message)
{
    public string? Code { get; } = code;
}
