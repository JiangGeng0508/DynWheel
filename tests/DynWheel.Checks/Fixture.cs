using DynWheel;

namespace DynWheel.Checks;

// This assembly is also deployed into a temporary module root. Its private event type is collectible.
public sealed class Probe : IGameModule
{
    private readonly record struct PrivateEvent;
    private IModuleContext _context = null!;
    private long _ticks;

    public void OnLoad(IModuleContext context)
    {
        _context = context;
        var config = context.Assets.Load<string>("value.txt");
        context.Subscribe<PrivateEvent>(_ => { });
        context.Subscribe<FixedUpdate>(step => _ticks = step.Tick);
        context.Subscribe<List<string>>(list => list.Add($"{context.ModuleId}/{config.Asset}/{_ticks}"));
        if (config.Asset == "reject" || context.ModuleId == "bad")
            throw new InvalidDataException("probe startup failed");
    }

    public void OnUnload()
    {
        _context.Log("stop");
        if (_context.ModuleId == "broken") throw new IOException("probe shutdown failed");
    }
}

internal sealed class Fixture : IDisposable
{
    internal readonly string Root = Directory.CreateTempSubdirectory("dynwheel-").FullName;
    internal string Dll => Path.Combine(Root, "probe.dll");
    internal string Config => Path.Combine(Root, "value.txt");
    internal readonly List<string> Log = [];

    internal Fixture()
    {
        Install();
        File.Copy(typeof(GameEngine).Assembly.Location, Path.Combine(Root, "DynWheel.dll"));
        File.WriteAllText(Config, "v1");
    }

    internal void Install() => File.Copy(typeof(Probe).Assembly.Location, Dll, overwrite: true);

    internal void Add(string id, string[]? dependencies = null, string path = "probe.dll",
        string[]? assets = null, string? file = null)
    {
        var json = System.Text.Json.JsonSerializer.Serialize(new
        {
            id, assemblyPath = path, entryType = typeof(Probe).FullName,
            dependencies = dependencies ?? [], assets = assets ?? ["value.txt"]
        });
        File.WriteAllText(Path.Combine(Root, (file ?? id) + ".module.json"), json);
    }

    internal GameEngine Open() => new(Root, new EngineOptions { Log = (id, text) => Log.Add(id + "/" + text) });

    public void Dispose() => Directory.Delete(Root, recursive: true);
}
