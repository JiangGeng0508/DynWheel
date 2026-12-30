using System.Text.Json;
using DynWheel;
using Host.Contracts;
using Host.Contracts.Sky;

namespace SkyIslandModule;

public sealed class IslandEntry : IGameModule
{
    public void OnLoad(IModuleContext ctx)
    {
        string id = ctx.ModuleId;
        string path = $"sky/{id}";
        Island? island = JsonSerializer.Deserialize<Island>(ctx.Assets.Load<string>(path + ".json").Asset);
        if (island is null || island.Number is < 0 or > Route.Belfry || island.Nodes is not { Length: 3 }
            || island.Portals is not { Length: >= 4 } || island.Enemies is not { Length: >= 4 }
            || island.Rocks is null
            || island.Enemies.Any(kind => kind is < 0 or > 2)
            || island.SpawnInterval < 20 || island.HazardInterval is < 0 or (> 0 and < 60))
            throw new InvalidDataException(id);
        foreach (var p in island.Nodes.Concat(island.Portals).Concat(island.Rocks).Append(island.Spawn).Append(island.Gate))
            if (p is null || p.X is < 85 or > 1195 || p.Y is < 104 or > 625)
                throw new InvalidDataException(id);
        var art = ctx.Assets.Load<byte[]>(path + ".png");
        string musicId = island.Number switch { Route.Docks or Route.Belfry => "harbor", Route.Reef => "meadow", Route.Forge => "zenith", _ => id };
        var music = ctx.Assets.Load<byte[]>($"sky/{musicId}.mp3");
        ctx.Subscribe<IslandRequest>(q => { if (q.Id == id) q.Result = island; });
        ctx.Subscribe<MediaRequest>(q =>
        {
            if (q.Name == id + ".png") q.Bytes = art.Asset;
            if (q.Name == id + ".mp3") q.Bytes = music.Asset;
        });
        ctx.Log($"island ID {island.Number} · {art.Asset.Length + music.Asset.Length:N0} bytes");
    }

    public void OnUnload() { }
}
