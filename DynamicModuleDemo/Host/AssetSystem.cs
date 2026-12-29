using Host.Contracts;

namespace Host;

internal sealed class AssetSystem(string moduleDir) : IAssetSource
{
    private sealed class Entry(object asset)
    {
        public object Asset { get; } = asset;
        public int RefCount;
    }

    private readonly Dictionary<string, Entry> _assets = new();
    public int ActiveAssetCount => _assets.Count;
    public event Action<string>? OnAssetUnloaded;

    public AssetHandle<T> Load<T>(string address)
    {
        if (!_assets.TryGetValue(address, out var entry))
            entry = new Entry(File.ReadAllText(Path.Combine(moduleDir, address)));

        if (entry.Asset is not T asset)
            throw new InvalidOperationException($"资产 {address} 是文本，无法作为 {typeof(T)} 加载");

        if (entry.RefCount == 0) _assets.Add(address, entry);
        entry.RefCount++;
        return new AssetHandle<T>(asset, () => Release(address));
    }

    private void Release(string address)
    {
        if (--_assets[address].RefCount != 0) return;
        _assets.Remove(address);
        OnAssetUnloaded?.Invoke(address);
    }
}
