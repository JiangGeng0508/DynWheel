using DynWheel;
using Host.Contracts;
using static System.MathF;

namespace AuroraSceneModule;

// 保留原入口和模块 ID，运行中的宿主可直接热换第三个场景。
public sealed class AuroraEntry : IGameModule
{
    public void OnLoad(IModuleContext ctx)
    {
        var world = new World(ctx.ModuleId, Landscape.Read(ctx.Assets, ctx.ModuleId), new(0, 16))
        {
            Water = 0,
            Regions =
            {
                new("camp", "椰林营地", 9, 23),
                new("coast", "救生海岸", -6, 9),
                new("bay", "浅海帆湾", -23, -6)
            },
            Stars = { new(0, 6), new(12, -5), new(-11, -10) },
            Seals =
            {
                new(new(11, 20), "潮汐风铃"),
                new(new(-15, -6), "珊瑚回声", 1),
                new(new(15, -17), "帆影誓言", 3)
            },
            Path = { new(-2, 31), new(0, 16), new(0, 6), new(-2, 1), new(0, -7), new(-11, -10) }
        };

        // 潮线在两侧向海中伸出。可行走区域只到浅水，礁石外才是深水。
        world.Sculpt((x, z) =>
        {
            float shore = z + 2.4f + 1.45f * Sin(x * 0.34f) + 0.012f * x * x;
            float sand = Math.Clamp(shore * 0.103f, -0.38f, 1.05f);
            float dunes = Math.Clamp((shore - 1) / 12, 0, 1) * (0.19f * Sin(x * 0.48f)
                + 0.12f * Cos(z * 0.62f) + Max(0, Abs(x) - 15) * 0.17f);
            float shoal = Max(0, 1 - Sqrt((x + 11) * (x + 11) + (z + 10) * (z + 10)) / 4);
            return sand + dunes + 0.82f * shoal - Max(0, -z - 24) * 0.16f;
        });

        var p = world.Props;
        // 地形、地标和远景常驻。区域内的帐篷、遮阳伞和浮标按需读取。
        foreach (var (x, z, size) in new (int, int, float)[] {
            (-8, 10, 1.41f), (9, 9, 1.38f), (-13, 9, 1.13f), (14, 3, 1.21f),
            (-16, 2, 1.24f), (17, 12, 1.43f), (-18, 16, 1.38f), (12, 19, 1.35f),
            (-7, 22, 1.16f), (-17, 24, 1.35f), (19, 21, 1.15f), (-21, -1, 1.22f) })
            p.Add(new("palm", x, z, size, x * 0.72f, 0.34f * size, 5 * size));
        p.Add(new("lifeguard", -8, 1, 1, 0.38f, 1.92f, 6, 1.65f));
        p.Add(new("sail", 7.8f, -15, 1.05f, -0.4f, 2.4f, 7, 0.8f));
        p.Add(new("sail", -20, -27, 0.84f, 0.49f));
        p.Add(new("sail", 27, -25, 0.71f, -0.6f));

        ctx.Subscribe<SceneRequest>(e => { if (e.Id == world.Id) e.Result = world; });
    }

    public void OnUnload() { }
}
