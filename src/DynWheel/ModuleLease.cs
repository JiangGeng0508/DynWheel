namespace DynWheel;

// A slot survives code replacement. References from hosts and dependent modules own the same slot.
internal sealed class ModuleSlot(GameEngine engine, ModuleSpec spec)
{
    internal GameEngine? Engine = engine;
    internal readonly ModuleSpec Spec = spec;
    internal readonly List<ModuleSlot> Dependencies = [];
    internal ModuleInstance? Instance;
    internal ModuleLifetime Lifetime = null!;
    internal long Order;
    internal int References = 1;
}

public sealed class ModuleLease : IDisposable
{
    private ModuleSlot? _slot;
    private ModuleLifetime _lifetime;
    internal ModuleLease(ModuleSlot slot)
    {
        _slot = slot;
        _lifetime = slot.Lifetime;
        ModuleId = slot.Spec.Id;
    }

    public string ModuleId { get; }
    public bool IsValid => _slot?.Instance is not null;
    public ModuleLifetime Lifetime => _slot?.Lifetime ?? _lifetime;

    /// <summary>Load a declared resource in the current module generation, including renderer-specific types.</summary>
    public AssetHandle<T> LoadAsset<T>(string address)
    {
        var module = _slot?.Instance ?? throw new ObjectDisposedException(nameof(ModuleLease));
        return module.Assets.Load<T>(address);
    }

    public void Dispose()
    {
        if (_slot is not { } slot) return;
        slot.Engine?.CheckBoundary();
        _lifetime = slot.Lifetime;
        _slot = null;
        slot.Engine?.Release(slot);
    }
}
