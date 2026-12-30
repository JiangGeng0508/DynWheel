namespace DynWheel;

public sealed class AssetHandle<T> : IDisposable
{
    private T _asset;
    private Action? _release;

    internal AssetHandle(T asset, Action release) => (_asset, _release) = (asset, release);

    public bool IsValid => _release is not null;
    public T Asset => IsValid ? _asset : throw new ObjectDisposedException(nameof(AssetHandle<T>));

    public void Dispose()
    {
        var release = Interlocked.Exchange(ref _release, null);
        if (release is null) return;
        _asset = default!;
        release();
    }
}

/// <summary>One namespace per module instance. All outstanding handles expire when it unloads.</summary>
public sealed class AssetScope
{
    private readonly AssetStore _store;
    private readonly HashSet<string> _allowed;
    private readonly LinkedList<IDisposable> _handles = [];
    private Dictionary<AssetStore.Key, AssetStore.Entry>? _staged;
    private bool _closed;

    internal AssetScope(AssetStore store, HashSet<string> allowed, bool refresh)
    {
        _store = store;
        _allowed = allowed;
        if (refresh) _staged = [];
    }

    public AssetHandle<T> Load<T>(string address)
    {
        ObjectDisposedException.ThrowIf(_closed, this);
        if (!_allowed.Contains(address))
            throw new InvalidOperationException($"模块未声明资产 {address}");

        var entry = _store.Acquire<T>(address, _staged);
        var node = new LinkedListNode<IDisposable>(null!);
        var handle = new AssetHandle<T>((T)entry.Value, () =>
        {
            _handles.Remove(node);
            _store.Release(entry);
        });
        node.Value = handle;
        _handles.AddFirst(node);
        return handle;
    }

    internal void Commit()
    {
        if (_staged is null) return;
        _store.Commit(_staged, _allowed);
        _staged = null;
    }

    internal void Close(Cleanup cleanup)
    {
        _closed = true;
        while (_handles.First is { } node) cleanup.Try(node.Value.Dispose);
    }
}

/// <summary>Host-owned decoders. Values are shared by exact logical address and type.</summary>
public sealed class AssetStore
{
    internal readonly record struct Key(string Address, Type Type);

    internal sealed class Entry(Key key, object value, Dictionary<Key, Entry> owner)
    {
        internal readonly Key Key = key;
        internal readonly object Value = value;
        internal Dictionary<Key, Entry> Owner = owner;
        internal int References;
    }

    internal string Root { get; }
    internal Dictionary<string, byte[]>? Prepared { get; set; }
    internal bool InCallback { get; private set; }
    private bool _closed;
    private readonly Dictionary<Key, Entry> _cache = [];
    private readonly Dictionary<Type, Func<Stream, object>> _readers = [];
    public int ActiveAssetCount { get; private set; }
    public event Action<string>? OnAssetUnloaded;

    internal AssetStore(string root)
    {
        Root = root;
        Register<string>(stream =>
        {
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        });
        Register<byte[]>(stream =>
        {
            var data = GC.AllocateUninitializedArray<byte>(checked((int)stream.Length));
            stream.ReadExactly(data);
            return data;
        });
    }

    /// <summary>The stream is only valid during this call. The last release disposes IDisposable results.</summary>
    public void Register<T>(Func<Stream, T> decode)
    {
        ObjectDisposedException.ThrowIf(_closed, this);
        ArgumentNullException.ThrowIfNull(decode);
        _readers.Add(typeof(T), stream => decode(stream) ?? throw new InvalidDataException($"解码 {typeof(T)} 返回空值"));
    }

    internal Stream Open(string path) => Prepared is not null && Prepared.TryGetValue(path, out var bytes)
        ? new MemoryStream(bytes, writable: false) : File.OpenRead(path);

    internal void Close()
    {
        _closed = true;
        _readers.Clear();
        OnAssetUnloaded = null;
    }

    internal Entry Acquire<T>(string address, Dictionary<Key, Entry>? staged)
    {
        if (InCallback) throw new InvalidOperationException("解码和释放回调不能重入资源管理器");
        var key = new Key(address, typeof(T));
        var cache = staged ?? _cache;
        if (!cache.TryGetValue(key, out var entry))
        {
            if (!_readers.TryGetValue(typeof(T), out var decode))
                throw new NotSupportedException($"未注册 {typeof(T)} 的资产解码器");
            string path = Path.Combine(Root, address);
            if (typeof(T) == typeof(byte[]) && Prepared is not null && Prepared.TryGetValue(path, out var bytes))
                entry = new Entry(key, bytes, cache);
            else
            {
                using var stream = Open(path);
                InCallback = true;
                try { entry = new Entry(key, decode(stream), cache); }
                finally { InCallback = false; }
            }
            cache.Add(key, entry);
            ActiveAssetCount++;
        }
        entry.References++;
        return entry;
    }

    // A reload never overwrites a live value. Other modules keep their old handles until release.
    internal void Commit(Dictionary<Key, Entry> staged, HashSet<string> addresses)
    {
        foreach (var key in _cache.Keys)
            if (addresses.Contains(key.Address)) _cache.Remove(key);
        foreach (var (key, entry) in staged)
        {
            _cache.Add(key, entry);
            entry.Owner = _cache;
        }
        staged.Clear();
    }

    internal void Release(Entry entry)
    {
        if (--entry.References != 0) return;
        if (entry.Owner.TryGetValue(entry.Key, out var current) && current == entry)
            entry.Owner.Remove(entry.Key);
        ActiveAssetCount--;
        bool nested = InCallback;
        InCallback = true;
        try
        {
            try { (entry.Value as IDisposable)?.Dispose(); }
            finally { OnAssetUnloaded?.Invoke(entry.Key.Address); }
        }
        finally { InCallback = nested; }
    }
}
