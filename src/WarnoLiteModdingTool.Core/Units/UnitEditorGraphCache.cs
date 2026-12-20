namespace WarnoLiteModdingTool.Core.Units;

/// <summary>One short-lived UI snapshot per open workspace. Transactions always read independently.</summary>
public sealed class UnitEditorGraphCache : IDisposable
{
    private sealed record Snapshot(UnitProjectGraph Graph, string? Digest, HashSet<string> Physical);
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly object _sync = new();
    private Snapshot? _snapshot;
    private Timer? _expiry;
    private int _generation;
    private bool _disposed;

    // Called on a worker. Verify bytes even if length and last-write time did not change.
    public UnitProjectGraph Get(string root, CancellationToken token = default)
    {
        _gate.Wait(token);
        try
        {
            Snapshot? previous;
            int generation;
            lock (_sync)
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                previous = _snapshot;
                generation = _generation;
            }
            root = Path.GetFullPath(root);
            var digest = ModSources.Open(root, verify: true)?.Digest;
            var physical = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool reuse = previous != null && previous.Digest == digest &&
                string.Equals(previous.Graph.Root, root, StringComparison.OrdinalIgnoreCase);
            int count = 0;
            foreach (var path in UnitProjectGraph.InputFiles(root))
            {
                token.ThrowIfCancellationRequested();
                count++;
                var file = Path.Combine(root, path);
                bool exists = File.Exists(file);
                if (exists) physical.Add(path);
                if (reuse && (!previous!.Graph.Dependencies.TryGetValue(path, out var bytes) ||
                    previous.Physical.Contains(path) != exists ||
                    (exists && !File.ReadAllBytes(file).AsSpan().SequenceEqual(bytes)))) reuse = false;
            }

            if (!reuse || previous!.Graph.Dependencies.Count != count)
            {
                lock (_sync) _snapshot = null;
                previous = null;
                var graph = new UnitProjectGraph(root, cancellationToken: token);
                previous = new Snapshot(graph, digest, physical);
            }
            token.ThrowIfCancellationRequested();
            lock (_sync)
            {
                if (_generation == generation && !_disposed)
                {
                    _snapshot = previous;
                    _expiry?.Dispose();
                    int lease = ++_generation;
                    _expiry = new Timer(_ => { lock (_sync) if (_generation == lease) Clear(); },
                        null, TimeSpan.FromMinutes(1), Timeout.InfiniteTimeSpan);
                }
            }
            return previous.Graph;
        }
        finally { _gate.Release(); }
    }

    public void Clear()
    {
        lock (_sync)
        {
            _generation++;
            _snapshot = null;
            _expiry?.Dispose();
            _expiry = null;
        }
    }

    public void Dispose()
    {
        lock (_sync) { _disposed = true; Clear(); }
    }
}
