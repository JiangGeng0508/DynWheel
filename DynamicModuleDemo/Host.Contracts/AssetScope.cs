namespace Host.Contracts;

public interface IAssetSource
{
    AssetHandle<T> Load<T>(string address);
}

public sealed class AssetScope(IAssetSource source, IReadOnlyCollection<string> addresses) : IDisposable
{
    private readonly Stack<IDisposable> _handles = new();
    private bool _disposed;

    public AssetHandle<T> Load<T>(string address)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!addresses.Contains(address))
            throw new InvalidOperationException($"模块未声明资产 {address}");

        var handle = source.Load<T>(address);
        _handles.Push(handle);
        return handle;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        // 即使某个资产的卸载回调抛错，也要继续释放其余句柄。
        List<Exception>? errors = null;
        while (_handles.TryPop(out var handle))
        {
            try { handle.Dispose(); }
            catch (Exception e) { (errors ??= []).Add(e); }
        }
        if (errors is not null) throw new AggregateException(errors);
    }
}
