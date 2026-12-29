using System.Text.Json;
using Host.Contracts;
using ModuleHandle = Host.Contracts.ModuleHandle;

namespace Host;

internal sealed class ModuleLoader
{
    private readonly string _moduleDir;
    private readonly AssetSystem _assets;
    private readonly IEventBus _events;
    private readonly Action<string, string> _log;
    private readonly Dictionary<string, ModuleDescriptor> _descriptors = new();
    private readonly Dictionary<string, ModuleHandleImpl> _loaded = new();

    public ModuleLoader(string moduleDir, AssetSystem assets, IEventBus events, Action<string, string> log)
    {
        _moduleDir = Path.GetFullPath(moduleDir);
        _assets = assets;
        _events = events;
        _log = log;

        var options = new JsonSerializerOptions
        {
            IncludeFields = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
        foreach (var file in Directory.EnumerateFiles(_moduleDir, "*.module.json"))
        {
            var descriptor = JsonSerializer.Deserialize<ModuleDescriptor>(File.ReadAllText(file), options)
                ?? throw new InvalidDataException($"描述符为空 {file}");
            _descriptors.Add(descriptor.Id, descriptor);
        }
    }

    public ModuleHandle Load(string id) => Load(id, []);

    private ModuleHandle Load(string id, HashSet<string> loading)
    {
        if (_loaded.TryGetValue(id, out var existing))
            return existing.Acquire();

        if (!_descriptors.TryGetValue(id, out var descriptor))
            throw new KeyNotFoundException($"找不到模块 {id}");
        if (!loading.Add(id))
            throw new InvalidDataException($"检测到循环依赖，重复访问模块 {id}");

        var module = new ModuleHandleImpl(descriptor, _assets, _events, _log, () => _loaded.Remove(id));
        try
        {
            // 深度优先，依赖先于使用方启动。每获得一个句柄就纳入回滚范围。
            foreach (string dependency in descriptor.Dependencies)
                module.AddDependency(Load(dependency, loading));

            module.Start(_moduleDir);
            var handle = module.Acquire();
            _loaded.Add(id, module);
            return handle;
        }
        catch (Exception loadError)
        {
            try { module.Dispose(); }
            catch (Exception cleanupError) { throw new AggregateException(loadError, cleanupError); }
            throw;
        }
        finally
        {
            loading.Remove(id);
        }
    }
}
