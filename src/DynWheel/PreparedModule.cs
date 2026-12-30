namespace DynWheel;

/// <summary>A one-use snapshot of managed entry DLLs and declared files. No plugin or graphics code runs during I/O.</summary>
public sealed class PreparedModule
{
    private readonly object _owner;
    private Dictionary<string, byte[]>? _files;

    public string ModuleId { get; }
    public long ByteCount { get; }

    internal PreparedModule(string id, object owner, Dictionary<string, byte[]> files)
    {
        ModuleId = id;
        _owner = owner;
        _files = files;
        ByteCount = files.Values.Sum(bytes => bytes.LongLength);
    }

    internal Dictionary<string, byte[]> Take(object owner)
    {
        if (_owner != owner) throw new ArgumentException("预取结果属于另一个引擎实例");
        return Interlocked.Exchange(ref _files, null) ?? throw new InvalidOperationException("预取结果已使用");
    }
}

public sealed partial class GameEngine
{
    /// <summary>Read a module and its dependencies off the update thread. Apply the result at a host frame boundary.</summary>
    public Task<PreparedModule> PrepareAsync(string id, CancellationToken cancellation = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!_catalog.ContainsKey(id)) throw new KeyNotFoundException($"找不到模块 {id}");
        // The catalog is immutable for this engine's lifetime. Never access the live graph from the worker.
        var catalog = _catalog;
        var root = Assets.Root;
        return Task.Run(async () =>
        {
            var paths = new HashSet<string>(StringComparer.Ordinal);
            var visited = new HashSet<string>();
            void Visit(string name)
            {
                if (!visited.Add(name)) return;
                var spec = catalog[name];
                paths.Add(spec.AssemblyPath);
                foreach (var asset in spec.Assets) paths.Add(Path.Combine(root, asset));
                foreach (var dependency in spec.Dependencies) Visit(dependency);
            }
            Visit(id);
            var files = new Dictionary<string, byte[]>(paths.Count, StringComparer.Ordinal);
            foreach (string path in paths)
                files.Add(path, await File.ReadAllBytesAsync(path, cancellation).ConfigureAwait(false));
            return new PreparedModule(id, catalog, files);
        }, cancellation);
    }
}
