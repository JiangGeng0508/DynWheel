using DynWheel;
using Host.Contracts;
using static System.MathF;

namespace DunesSceneModule;

public sealed class DunesEntry : IGameModule
{
    public void OnLoad(IModuleContext ctx)
    {
        var world = new World(ctx.ModuleId, Landscape.Read(ctx.Assets, ctx.ModuleId), new(0, 17))
        {
            Water = -0.6f,
            Stars = { new(0, 7), new(-14, -4), new(13, 0) },
            Seals =
            {
                new(new(0, 20), "晨辉石阵"),
                new(new(-8, 8), "沙海回声", 1),
                new(new(8, -4), "王陵余烬", 3)
            },
            Path = { new(3, 32), new(0, 17), new(0, 7), new(1, 2), new(0, -6), new(0, -17) }
        };
        world.Sculpt((x, z) =>
        {
            float sand = 0.85f + 0.65f * Sin(x * 0.36f + z * 0.32f) + 0.72f * Cos(z * 0.37f - x * 0.14f);
            float pool = Math.Clamp((Sqrt((x + 13) * (x + 13) + (z - 7) * (z - 7)) - 4) / 3, 0, 1);
            return sand * Min(Abs(x) / 12, 1) * pool - (1 - pool) * 1.25f;
        });

        var p = world.Props;
        p.Add(new("pyramid", 0, -24, 1, 0, 12, 15, 12.3f));
        p.Add(new("pyramid", -32, -27, 0.78f));
        p.Add(new("pyramid", 34, -40, 1.25f));
        for (int side = -1; side <= 1; side += 2)
        {
            for (int z = -8; z <= 8; z += 8)
                p.Add(new("obelisk", side * 4.8f, z, z == 0 ? 1.28f : 0.66f, 0, 0.95f, z == 0 ? 9 : 5));
            p.Add(new("mesa", 22 * side, -11, 1.4f, side, 4.8f, 14));
            p.Add(new("mesa", 23 * side, 17, 1.1f, 0, 4.3f, 12));
            p.Add(new("tent", 11 * side, 19, 1.1f, -side * 0.6f, 2.6f, 4));
            p.Add(new("tent", 15 * side, -11, 1.2f, -side * 0.2f, 2.9f, 4));
        }
        foreach (var (x, z) in new[] { (-7, 10), (-10, 1), (-19, 8), (-16, 14), (-8, -8),
                                      (12, 12), (10, 9), (17, 3), (11, -5), (-17, -2), (6, 22) })
            p.Add(new("palm", x, z, 1 + (x + z) % 5 * 0.09f, z, 0.37f, 5));

        ctx.Subscribe<SceneRequest>(e => { if (e.Id == world.Id) e.Result = world; });
    }

    public void OnUnload() { }
}
