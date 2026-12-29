using System.Runtime.CompilerServices;
using Host.Contracts;
using ModuleHandle = Host.Contracts.ModuleHandle;

namespace Host.Explore;

// 只管理当前场景的局部内容。位置和星芒仍由常驻玩家维护。
internal sealed class RegionStream(ModuleLoader loader, EventBus events)
{
    private readonly Dictionary<string, ModuleHandle> _handles = [];
    private readonly Dictionary<string, Prop[]> _content = [];
    private readonly List<ModuleHandle> _retired = [];
    private long _retryAt;

    public int Version { get; private set; }
    public IReadOnlyDictionary<string, Prop[]> Content => _content;
    public string? Warning { get; private set; }
    public int Loads { get; private set; }
    public int Unloads { get; private set; }
    public Queue<string> Recent { get; } = new();

    private void Record(string message)
    {
        Recent.Enqueue(message);
        while (Recent.Count > 3) Recent.Dequeue();
    }

    public void Update(World world, float x, float z)
    {
        if (world.Regions.Count == 0) return;
        bool changed = false;
        // 先补齐前方区域。某份文件暂不可用时保留现有内容，限频重试。
        if (Environment.TickCount64 < _retryAt) return;
        Warning = null;
        foreach (var area in world.Regions)
        {
            if (_handles.ContainsKey(area.Id) || area.Distance(x, z) > world.RegionPrefetch) continue;
            try
            {
                Load(area);
                Loads++;
                Record($"+ {area.Name}");
                changed = true;
                Console.WriteLine($"  + 加载区域 {area.Name} ({area.Id})");
            }
            catch (Exception e)
            {
                Warning = $"{area.Name} 加载失败，将自动重试";
                Console.WriteLine($"  {Warning}。{e.GetBaseException().Message}");
                _retryAt = Environment.TickCount64 + 1500;
                break;
            }
        }
        if (Warning is null)
        {
            foreach (var area in world.Regions)
            {
                if (area.Distance(x, z) <= world.RegionRetain || !_handles.ContainsKey(area.Id)) continue;
                Evict(area.Id);
                changed = true;
            }
        }
        if (!changed) return;
        world.RegionalProps.Clear();
        foreach (var props in _content.Values) world.RegionalProps.AddRange(props);
        Version++;
        // 避免每次过界都强制全堆 GC。仅暂存已释放句柄，它们只剩弱引用。
        if (_retired.Count >= 16) CheckRetired();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void Load(Region area)
    {
        var handle = loader.Load(area.Id);
        try
        {
            var request = new RegionRequest(area.Id);
            events.Publish(request);
            if (request.Props is not { } props || props.Any(p => area.Distance(p.X, p.Z) > 0))
                throw new InvalidDataException($"区域 {area.Id} 未应答或包含越界物件");
            _handles.Add(area.Id, handle);
            _content.Add(area.Id, props);
        }
        catch
        {
            handle.Dispose();
            throw;
        }
    }

    private void Evict(string id)
    {
        var handle = _handles[id];
        _handles.Remove(id);
        _content.Remove(id);
        handle.Dispose();
        _retired.Add(handle);
        Unloads++;
        Record($"− {id}");
        Console.WriteLine($"  - 卸载区域 {id}");
    }

    public void Clear(World world)
    {
        foreach (string id in _handles.Keys.ToArray()) Evict(id);
        world.RegionalProps.Clear();
        _retryAt = 0;
        Warning = null;
        Loads = Unloads = 0;
        Recent.Clear();
        Version++;
        CheckRetired();
    }

    public void CheckRetired()
    {
        if (_retired.Count == 0) return;
        Program.CheckCollected([.. _retired]);
        _retired.Clear();
    }
}
