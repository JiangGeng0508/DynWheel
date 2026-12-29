using Host.Contracts;
using static System.MathF;

namespace AuroraSceneModule;

public sealed class AuroraEntry : IGameModule
{
    public void OnLoad(IModuleContext ctx)
    {
        var world = new World(ctx.ModuleId, Landscape.Read(ctx.Assets, ctx.ModuleId), new(0, 16))
        {
            Stars = { new(0, 6), new(12, -5), new(-11, -10) },
            Path = { new(-2, 29), new(0, 16), new(0, 6), new(-2, 1), new(0, -7), new(0, -12) }
        };
        world.Sculpt((x, z) => Cos(z * 0.15f + 1.25f) + Min(1, Abs(x) / 10) *
            (1 + Sin(x * 0.43f) * Cos(z * 0.36f)) + Max(0, Abs(x) - 17) * 0.36f);
        var p = world.Props;
        p.Add(new("observatory", 0, -15, 1, 0, 5.7f, 14));
        p.Add(new("lodge", -10, -2, 1.16f, 0.43f, 3.1f, 6, 2.53f));
        p.Add(new("lodge", 12, 5, 1, -0.63f, 2.65f, 6, 2.18f));
        p.Add(new("lodge", -8, 21, 1, 2.7f, 2.65f, 6, 2.18f));
        for (int i = 0; i < 105; i++)
        {
            float a = i * 2.4f, r = 24 + i % 10;
            p.Add(new("fir", r * Cos(a), r * Sin(a), 1 + i % 7 * 0.2f, a));
        }
        foreach (var (x, z) in new[] { (-8, 9), (-12, 13), (-16, 3), (8, 12), (6, 1),
                                       (16, -2), (12, -14), (-15, -16), (8, 20), (-12, 6), (-7, -14) })
            p.Add(new("fir", x, z, 1.5f + x % 5 * 0.13f, x, 0.65f, 8));
        foreach (int side in new[] { -1, 1 })
            foreach (int z in new[] { -8, 0, 9, 20 })
                p.Add(new("lamp", 3.8f * side, z, 1, 0, 0.25f, 3));

        ctx.Subscribe<SceneRequest>(e => { if (e.Id == world.Id) e.Result = world; });
    }

    public void OnUnload() { }
}
