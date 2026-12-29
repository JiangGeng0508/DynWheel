namespace Host.Contracts;

public sealed class AssetHandle<T>(T asset, Action release) : IDisposable
{
    private T _asset = asset;
    private Action? _release = release;

    public T Asset => IsValid ? _asset : throw new ObjectDisposedException(nameof(AssetHandle<T>));
    public bool IsValid => _release is not null;

    public void Dispose()
    {
        var release = Interlocked.Exchange(ref _release, null);
        if (release is null) return;

        _asset = default!;
        release();
    }
}
