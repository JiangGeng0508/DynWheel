using System.Runtime.Loader;

namespace Host.Contracts;

// 每次 Load 都返回独立的句柄。释放后，调用方可保留它来检查回收结果。
public sealed class ModuleHandle : IDisposable
{
    private Action? _release;

    public string ModuleId { get; }
    public WeakReference InstanceReference { get; }
    public WeakReference AssemblyReference { get; }
    public WeakReference LoadContextReference { get; }

    public ModuleHandle(string moduleId, IGameModule instance, Action release)
    {
        ModuleId = moduleId;
        var assembly = instance.GetType().Assembly;
        InstanceReference = new WeakReference(instance);
        AssemblyReference = new WeakReference(assembly);
        LoadContextReference = new WeakReference(AssemblyLoadContext.GetLoadContext(assembly), trackResurrection: true);
        _release = release;
    }

    public void Dispose() => Interlocked.Exchange(ref _release, null)?.Invoke();
}
