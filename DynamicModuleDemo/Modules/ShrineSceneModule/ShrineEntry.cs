using DynWheel;
using Host.Contracts;
using static System.MathF;

namespace ShrineSceneModule;

public sealed class ShrineEntry : IGameModule
{
    public void OnLoad(IModuleContext ctx)
    {
        var world = new World(ctx.ModuleId, Landscape.Read(ctx.Assets, ctx.ModuleId), new(0, 16))
        {
            Water = -0.29f,
            Stars = { new(0, 6), new(-11, 0), new(7, -14) },
            Seals =
            {
                new(new(8, 12), "风铃回廊"),
                new(new(-10, -9), "枫桥回声", 1),
                new(new(13, -18), "月影石庭", 3)
            },
            Path = { new(0, 32), new(0, 7), new(-0.6f, 3), new(0, -3), new(0, -15), new(-4, -20) }
        };
        world.Sculpt((x, z) =>
        {
            float river = Abs(z + 8 + 1.5f * Sin(x * 0.35f));
            float banks = Math.Clamp((river - 1.7f) / 2, 0, 1);
            float bridge = Math.Clamp(2.6f - Abs(x), 0, 1);
            float land = (0.5f + 0.55f * Sin(x * 0.42f) * Cos(z * 0.3f)) * Min(1, Abs(x) / 9);
            return banks * land - (1 - banks) * (1 - bridge) * 0.86f;
        });

        var p = world.Props;
        p.Add(new("torii", 0, -2));
        p.Add(new("pagoda", -5, -20, 1.12f, 0, 4.48f, 13, 3.92f));
        p.Add(new("bridge", 0, -8));
        foreach (int side in new[] { -1, 1 })
        {
            p.Add(new("gatePost", 3.5f * side, -2, 1, 0, 0.52f, 7));
            for (int z = -11; z <= -5; z++)
                p.Add(new("rail", 1.83f * side, z, 1, 0, 0.21f, 1));
            foreach (int z in new[] { -13, -4, 3, 11, 21 })
                p.Add(new("lantern", 2.85f * side, z, 1, 0, 0.38f, 1.9f));
        }
        foreach (var (x, z, size) in new (int, int, float)[] {
            (-8, 10, 1.26f), (9, 8, 1.4f), (-11, -4, 1.2f), (13, -3, 1), (10, -17, 1.5f),
            (-19, -14, 1.32f), (-16, 4, 1), (19, 6, 1.3f), (-12, 20, 1.2f), (14, 19, 1.2f) })
            p.Add(new("sakura", x, z, size, x, 0.51f * size, 7 * size));

        for (int i = 0; i < 88; i++)
        {
            float angle = i * 2.4f, r = 24 + i % 10;
            p.Add(new("cedar", r * Cos(angle), r * Sin(angle), 1 + i % 7 * 0.23f, angle));
        }
        ctx.Subscribe<SceneRequest>(e => { if (e.Id == world.Id) e.Result = world; });
    }

    public void OnUnload() { }
}
