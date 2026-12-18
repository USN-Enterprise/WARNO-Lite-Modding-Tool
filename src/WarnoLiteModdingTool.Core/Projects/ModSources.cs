global using WarnoLiteModdingTool.Core.Projects;
using System.IO.Compression;
using System.Security.Cryptography;
using WarnoLiteModdingTool.Core.Changes;
using WarnoLiteModdingTool.Core.Transactions;

namespace WarnoLiteModdingTool.Core.Projects;

/// <summary>Logical NDF paths always point at the author tree. Never stage or edit base/.</summary>
public sealed class ModSources
{
    private static readonly object Gate = new();
    private static readonly Dictionary<string, WeakReference<ModSources>> Catalogs = new(StringComparer.OrdinalIgnoreCase);
    private static ModSources? _latest;
    private static readonly Dictionary<string, (long Length,long Modified)> Legacy = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, ZipArchiveEntry> _entries = new(StringComparer.OrdinalIgnoreCase);
    private readonly ZipArchive _archive;
    private readonly string _root;
    private readonly long _modified;
    private readonly long _length;
    public string Digest { get; }
    public IEnumerable<string> Paths => _entries.Keys;
    public long Length(string key) => _entries[key].Length;
    private ModSources(string root, FileInfo file, byte[] bytes)
    {
        _root = root; _modified = file.LastWriteTimeUtc.Ticks; _length = bytes.Length;
        Digest = Convert.ToHexString(SHA256.HashData(bytes));
        _archive = new(new MemoryStream(bytes, false), ZipArchiveMode.Read);
        long total = 0;
        foreach (var item in _archive.Entries)
        {
            if (item.FullName.EndsWith('/')) continue;
            var key = ChangePaths.Normalize(item.FullName);
            if (!(key.StartsWith("GameData/", StringComparison.OrdinalIgnoreCase) || key.StartsWith("CommonData/", StringComparison.OrdinalIgnoreCase)) ||
                !key.EndsWith(".ndf", StringComparison.OrdinalIgnoreCase) || !_entries.TryAdd(key, item) ||
                item.Length > ChangePackageStore.MaxFileBytes || (total += item.Length) > ChangePackageStore.MaxTotalBytes ||
                _entries.Count > ChangePackageStore.MaxEntries)
                throw new InvalidDataException("base.zip 路径或大小异常 / Invalid template: " + key);
        }
        if (!Paths.Any(k => k.StartsWith("CommonData/", StringComparison.OrdinalIgnoreCase)) ||
            !Paths.Any(k => k.StartsWith("GameData/", StringComparison.OrdinalIgnoreCase)))
            throw new InvalidDataException("base.zip 缺少模板目录 / Incomplete template");
    }

    public static ModSources? Open(string root, bool verify = false)
    {
        root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root));
        var file = new FileInfo(Path.Combine(root, "base.zip"));
        if (!file.Exists || !(Directory.Exists(Path.Combine(root, "base")) || File.Exists(Path.Combine(root, "GenerateMod.bat"))))
            return null;
        lock (Gate)
        {
            var expanded = Directory.Exists(Path.Combine(root, "base"));
            var version = (file.Length, file.LastWriteTimeUtc.Ticks);
            if (!expanded && !verify && Legacy.TryGetValue(root,out var cached) && cached == version) return null;
            ModSources? old = null;
            if (Catalogs.TryGetValue(root, out var weak)) weak.TryGetTarget(out old);
            if (!verify && old is not null && old._length == file.Length && old._modified == file.LastWriteTimeUtc.Ticks) return old;
            ChangePaths.NoLinks(file.FullName);
            if (file.Length > ChangePackageStore.MaxFileBytes) throw new InvalidDataException("base.zip exceeds 256 MiB");
            var bytes = File.ReadAllBytes(file.FullName);
            if (old is not null && old.Digest == Convert.ToHexString(SHA256.HashData(bytes))) return old;
            var result = new ModSources(root, file, bytes);
            // Old full-tree kits also carry a base.zip. Do not infer inheritance from that alone.
            if (!expanded && !result._entries.ContainsKey("GameData/Generated/Gameplay/TacticalUnits.ndf"))
            {
                Legacy[root] = version;
                return null;
            }
            Legacy.Remove(root);
            Catalogs[root] = new(result);
            return _latest = result;
        }
    }

    private static ModSources? Find(string path, out string key)
    {
        key = "";
        var full = Path.GetFullPath(path);
        var i = Math.Max(full.LastIndexOf(@"\GameData\", StringComparison.OrdinalIgnoreCase),
                         full.LastIndexOf(@"\CommonData\", StringComparison.OrdinalIgnoreCase));
        if (i < 0) return null;
        key = full[(i+1)..].Replace('\\','/');
        return Open(full[..i]);
    }

    public static bool Inherited(string file) => !File.Exists(file) && Find(file, out var key)?._entries.ContainsKey(key) == true;
    public static bool Exists(string file) => File.Exists(file) || Find(file, out var key)?._entries.ContainsKey(key) == true;
    public static byte[] ReadAllBytes(string file)
    {
        if (File.Exists(file)) return File.ReadAllBytes(file);
        var catalog = Find(file, out var key);
        if (catalog is null || !catalog._entries.TryGetValue(key, out var entry)) throw new FileNotFoundException("Missing source", file);
        lock (catalog._archive)
        {
            var bytes = new byte[checked((int)entry.Length)];
            using var stream = entry.Open();
            stream.ReadExactly(bytes);
            if (stream.ReadByte() != -1) throw new InvalidDataException("Invalid template length: " + key);
            return bytes;
        }
    }
    public static string ReadAllText(string file)
    {
        if (File.Exists(file)) return File.ReadAllText(file);
        using var reader = new StreamReader(new MemoryStream(ReadAllBytes(file), false));
        return reader.ReadToEnd();
    }
    internal static (long Size,long Stamp) Stamp(string path)
    {
        var catalog = Find(path, out var key);
        return catalog is not null && catalog._entries.TryGetValue(key, out var e)
            ? (e.Length, BitConverter.ToInt64(Convert.FromHexString(catalog.Digest), 0) | long.MinValue) : (0,0);
    }
    public static IEnumerable<string> Ndf(string directory)
    {
        var actual = Directory.Exists(directory) ? Directory.EnumerateFiles(directory, "*.ndf",
            new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = FileAttributes.ReparsePoint, IgnoreInaccessible = false }) : [];
        var catalog = Find(Path.Combine(directory, "_"), out _);
        if (catalog is null) return actual;
        var prefix = Path.GetRelativePath(catalog._root, directory).Replace('\\','/') + "/";
        return actual.Concat(catalog.Paths.Where(p => p.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            .Select(p => Path.GetFullPath(Path.Combine(catalog._root, p)))).Distinct(StringComparer.OrdinalIgnoreCase);
    }

    // The kit deletes and recreates base/ before generation. Do not discard hand edits there.
    internal void VerifyExpandedCopy()
    {
        var dir = Path.Combine(_root, "base");
        if (!Directory.Exists(dir)) return;
        var pending = new Stack<string>();
        pending.Push(dir);
        while (pending.TryPop(out var folder))
        {
            ChangePaths.NoLinks(folder);
            foreach (var sub in Directory.EnumerateDirectories(folder)) pending.Push(sub);
            foreach (var file in Directory.EnumerateFiles(folder))
            {
                var path = Path.GetRelativePath(dir, file).Replace('\\','/');
                if (File.GetAttributes(file).HasFlag(FileAttributes.ReparsePoint) || !_entries.TryGetValue(path,out var entry) ||
                    new FileInfo(file).Length != entry.Length)
                    throw new IOException("base 目录有未保存到作者目录的文件 / Unexpected file in base: " + path);
                lock (_archive)
                {
                    using var input = entry.Open();
                    using var copy = File.OpenRead(file);
                    if (!SHA256.HashData(input).SequenceEqual(SHA256.HashData(copy)))
                        throw new IOException("base 目录存在修改，生成会丢失 / Modified template file: " + path);
                }
            }
        }
    }

    internal static ApplyPreview Bind(ApplyPreview preview, string? digest)
    {
        if (digest != Open(preview.ProjectRoot, true)?.Digest) throw new TransactionValidationException("基础包已变化，请重新预览 / Template changed");
        if (digest is null) return preview;
        var files = preview.Files.Select(f =>
        {
            if (f.Kind != FormalTextFileKind.Ndf || !Inherited(f.FullPath)) return f;
            if (!ReadAllBytes(f.FullPath).AsSpan().SequenceEqual(f.OriginalBytes))
                throw new TransactionValidationException("模板原文不一致 / Template conflict: " + f.RelativePath);
            return f with { Existed = false, OriginalLastWriteUtc = null,
                Summaries = ["首次覆盖模板 / Create override: " + f.RelativePath, .. f.Summaries] };
        }).ToArray();
        return preview with { TemplateDigest = digest, Files = files,
            ValidationMessages = preview.ValidationMessages.Concat(files.Where(f => !f.Existed && f.Kind == FormalTextFileKind.Ndf)
                .Select(f => "新增覆盖文件 / New override: " + f.RelativePath)).ToArray() };
    }
}
