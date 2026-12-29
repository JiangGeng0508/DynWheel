namespace Host.Contracts;

public interface IGameModule
{
    void OnLoad(IModuleContext ctx);
    void OnUnload();
}

public interface IModuleContext : IDisposable
{
    string ModuleId { get; }
    AssetScope Assets { get; }
    void Subscribe<TEvent>(Action<TEvent> handler);
    void Log(string message);
}
