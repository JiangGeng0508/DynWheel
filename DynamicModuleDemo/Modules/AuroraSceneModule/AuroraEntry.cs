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
            Stars = { new(0, 6), new(12, -5), new(-11, -10) },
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
        // 旧页已加载的通用调色板、海水、棕榈与帐篷模型也能直接显示。
        foreach (var (x, z, size) in new (int, int, float)[] {
            (-8, 10, 1.41f), (9, 9, 1.38f), (-13, 9, 1.13f), (14, 3, 1.21f),
            (-16, 2, 1.24f), (17, 12, 1.43f), (-18, 16, 1.38f), (12, 19, 1.35f),
            (-7, 22, 1.16f), (-17, 24, 1.35f), (19, 21, 1.15f), (-21, -1, 1.22f) })
            p.Add(new("palm", x, z, size, x * 0.72f, 0.34f * size, 5 * size));
        p.Add(new("tent", -14, 18, 1.1f, 2.3f, 2.7f, 4));
        p.Add(new("tent", 18, 7, 0.97f, -1.2f, 2.38f, 4));
        p.Add(new("lifeguard", -8, 1, 1, 0.38f, 1.92f, 6, 1.65f));
        p.Add(new("parasol", 5.7f, 3.5f, 1.05f, -0.4f, 0.17f, 3));
        p.Add(new("parasolBlue", -4.7f, 6, 0.81f, 0.24f, 0.15f, 2.6f));
        p.Add(new("parasolBlue", 15, -1, 0.89f, -0.8f, 0.15f, 2.7f));
        p.Add(new("parasol", -16, -3, 0.86f, 0.46f, 0.15f, 2.6f));
        p.Add(new("boards", 8, 4.5f, 0.96f, -0.52f, 0.92f, 2.4f, 0.25f));
        p.Add(new("ball", 3.3f, 7.2f, 1, 0, 0.37f, 0.78f));
        p.Add(new("ball", -12, 2, 0.82f, 1, 0.32f, 0.65f));
        p.Add(new("sail", 7.8f, -15, 1.05f, -0.4f, 2.4f, 7, 0.8f));
        p.Add(new("sail", -20, -27, 0.84f, 0.49f));
        p.Add(new("sail", 27, -25, 0.71f, -0.6f));
        for (int i = -4; i <= 4; i++)
            p.Add(new("buoy", i * 5, -21 + 0.5f * Cos(i), 1, 0, 0.23f, 0.8f));

        ctx.Subscribe<SceneRequest>(e => { if (e.Id == world.Id) e.Result = world; });
    }

    public void OnUnload() { }
}
