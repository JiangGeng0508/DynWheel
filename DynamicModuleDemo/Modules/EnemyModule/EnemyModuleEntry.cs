using System.Text.Json;
using Host.Contracts;

namespace EnemyModule;

public sealed class EnemyModuleEntry : IGameModule
{
    private IModuleContext _ctx = null!;

    public void OnLoad(IModuleContext ctx)
    {
        _ctx = ctx;
        var config = ctx.Assets.Load<string>("config/goblin.json");
        using var json = JsonDocument.Parse(config.Asset);
        int hp = json.RootElement.GetProperty("hp").GetInt32();
        ctx.Subscribe<WaveStartEvent>(evt => _ctx.Log($"第 {evt.Wave} 波，哥布林血量 {hp}"));
    }

    public void OnUnload() => _ctx.Log("OnUnload");
}
