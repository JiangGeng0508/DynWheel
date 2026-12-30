using System.Text.Json;
using DynWheel;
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
        var root = json.RootElement;
        var name = root.TryGetProperty("name", out var label) ? label.GetString()?.Trim() : "哥布林";
        int hp = root.GetProperty("hp").GetInt32();
        int growth = root.TryGetProperty("hpPerWave", out var step) ? step.GetInt32() : 45;
        int[] damage = root.TryGetProperty("damage", out var moves)
            ? moves.EnumerateArray().Select(move => move.GetInt32()).ToArray()
            : [14, 0, 36, 18];

        if (string.IsNullOrEmpty(name) || name.Length > 16 || name.Any(char.IsControl))
            throw new InvalidDataException("name 需要 1 到 16 个可显示字符");
        if (hp is < 1 or > 9999 || growth is < 0 or > 999)
            throw new InvalidDataException("hp 范围 1 到 9999，hpPerWave 范围 0 到 999");
        if (damage.Length is < 1 or > 16 || damage.Any(n => n is < 0 or > 999))
            throw new InvalidDataException("damage 需要 1 到 16 个伤害值，每个值范围 0 到 999");

        ctx.Subscribe<WaveStartEvent>(evt =>
        {
            // 每波把起手招式向后挪一格。伤害序列始终来自同一份可编辑资产。
            int offset = (evt.Wave - 1) % damage.Length;
            int[] pattern = [.. damage[offset..], .. damage[..offset]];
            var plan = new EnemyPlan(name, hp + (evt.Wave - 1) * growth, pattern);
            if (evt.Setup is not null) evt.Setup.Enemy = plan;
            _ctx.Log($"第 {evt.Wave} 波，{name}血量 {plan.Hp}");
        });
    }

    public void OnUnload() => _ctx.Log("OnUnload");
}
