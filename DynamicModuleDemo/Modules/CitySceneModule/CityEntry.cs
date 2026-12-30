using DynWheel;
using Host.Contracts;

namespace CitySceneModule;

public sealed class CityEntry : IGameModule
{
    public void OnLoad(IModuleContext ctx)
    {
        var world = new World(ctx.ModuleId, Landscape.Read(ctx.Assets, ctx.ModuleId), new(0, 112))
        {
            Limit = 120, Extent = 128, RegionPrefetch = 26, RegionRetain = 34,
            Stars = { new(0, 96), new(96, 0), new(-96, -96) },
            Seals =
            {
                new(new(-22, 96), "北站回声"),
                new(new(96, 22), "东街天台", 1),
                new(new(-72, -72), "旧城心跳", 3)
            }
        };
        world.Sculpt((_, _) => 0);
        string[] rows = ["北站", "创意", "中央", "花园", "南门"];
        string[] cols = ["西街", "书巷", "大道", "东街", "新城"];
        for (int row = 0; row < 5; row++)
            for (int col = 0; col < 5; col++)
            {
                float x = (col - 2) * 48, z = (row - 2) * 48;
                var preview = new List<Prop>();
                for (int lot = 0; lot < 4; lot++)
                {
                    if (row == 2 && col == 2 || (row + col + lot) % 7 == 0) continue;
                    float height = 8 + (col * 7 + row * 11 + lot * 3) % 8 * 3;
                    if (row == 1 && col == 3 && lot == 0) height = 44;
                    preview.Add(new("cityMass", x + (lot % 2 == 0 ? -13 : 13),
                        z + (lot < 2 ? -13 : 13), Height: height));
                }
                world.Regions.Add(new($"city-{row}-{col}", rows[row] + cols[col],
                    z - 24, z + 24, x - 24, x + 24, [.. preview]));
            }
        ctx.Subscribe<SceneRequest>(e => { if (e.Id == world.Id) e.Result = world; });
    }

    public void OnUnload() { }
}
