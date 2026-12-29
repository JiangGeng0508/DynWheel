using Host.Contracts;
using ModuleHandle = Host.Contracts.ModuleHandle;

namespace Host;

// 一个已加载模块对应一个上下文，显式加载和依赖加载各持有一份引用。
internal sealed class ModuleHandleImpl(
    ModuleDescriptor descriptor, AssetSystem assets, IEventBus events, Action<string, string> log,
    Action unregister)
    : IModuleContext
{
    private readonly Stack<IDisposable> _subscriptions = new();
    private readonly Stack<ModuleHandle> _dependencies = new();
    private ModuleLoadContext? _alc;
    private IGameModule? _instance;
    private int _references;
    private bool _disposed;

    public string ModuleId => descriptor.Id;
    public AssetScope Assets { get; } = new(assets, descriptor.Assets);

    public void AddDependency(ModuleHandle dependency) => _dependencies.Push(dependency);

    public void Start(string moduleDir)
    {
        _alc = new ModuleLoadContext(ModuleId, moduleDir);
        var assembly = _alc.LoadFromAssemblyPath(Path.Combine(moduleDir, descriptor.AssemblyPath));
        var type = assembly.GetType(descriptor.EntryType, throwOnError: true)!;
        if (!typeof(IGameModule).IsAssignableFrom(type))
            throw new InvalidOperationException($"{type.FullName} 未实现 {nameof(IGameModule)}");

        _instance = (IGameModule)Activator.CreateInstance(type)!;
        _instance.OnLoad(this);
    }

    public ModuleHandle Acquire()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _references++;
        return new ModuleHandle(ModuleId, _instance!, () =>
        {
            if (--_references == 0) Dispose();
        });
    }

    public void Subscribe<TEvent>(Action<TEvent> handler)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _subscriptions.Push(events.Subscribe(handler));
    }

    public void Log(string message) => log(ModuleId, message);

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        unregister();

        // 单个清理操作失败时仍完成后续步骤，最后统一报告。
        List<Exception>? errors = null;
        void Cleanup(Action action)
        {
            try { action(); }
            catch (Exception e) { (errors ??= []).Add(e); }
        }

        while (_subscriptions.TryPop(out var token)) Cleanup(token.Dispose);
        if (_instance is not null) Cleanup(_instance.OnUnload);
        _instance = null;
        Cleanup(Assets.Dispose);
        if (_alc is not null) Cleanup(_alc.Unload);
        _alc = null;
        while (_dependencies.TryPop(out var dependency)) Cleanup(dependency.Dispose);

        if (errors is not null) throw new AggregateException($"卸载模块 {ModuleId} 失败", errors);
    }
}
