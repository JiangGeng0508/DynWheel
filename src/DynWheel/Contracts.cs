using System.Reflection;

namespace DynWheel;

public interface IGameModule
{
    void OnLoad(IModuleContext context);
    void OnUnload();
}

public interface IModuleContext
{
    string ModuleId { get; }
    AssetScope Assets { get; }
    void Subscribe<T>(Action<T> handler);
    void Publish<T>(T message);
    void Log(string message);
}

public readonly record struct FixedUpdate(long Tick, double DeltaSeconds);

public sealed class EngineOptions
{
    public int TickRate { get; init; } = 60;
    public int MaxStepsPerFrame { get; init; } = 8;
    /// <summary>Optional root for managed plugin DLLs when manifests and content live separately.</summary>
    public string? AssemblyDirectory { get; init; }
    public Action<string, string>? Log { get; init; }
    public IReadOnlyList<Assembly> SharedAssemblies { get; init; } = [];
}
