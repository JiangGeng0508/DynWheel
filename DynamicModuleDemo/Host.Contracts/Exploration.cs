using DynWheel;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Host.Contracts;

// Y 向上，水平面用 X、Z，朝向 0 表示向 -Z 前进。长度单位为米，角度为弧度。
public readonly record struct Spot(float X, float Z);

public sealed record Landscape(string Name, string Sky, int Seed, string Zenith, string Horizon,
    string Fog, string Ground, string Trail, string Tuft)
{
    public static Landscape Read(AssetScope assets, string id)
    {
        var text = assets.Load<string>($"explore/{id}.json").Asset;
        var value = JsonSerializer.Deserialize<Landscape>(text, JsonSerializerOptions.Web);
        if (value is null || string.IsNullOrWhiteSpace(value.Name) ||
            value.Sky is not ("day" or "sunset" or "night"))
            throw new InvalidDataException($"场景 {id} 需要名称和有效的天空类型");
        string[] colors = [value.Zenith, value.Horizon, value.Fog, value.Ground, value.Trail, value.Tuft];
        if (colors.Any(c => c is not { Length: 7 } || c[0] != '#' || !c.Skip(1).All(char.IsAsciiHexDigit)))
            throw new InvalidDataException($"场景 {id} 颜色应为 #RRGGBB");
        return value;
    }
}

// 默认用圆柱。矩形建筑用 Radius 表示半宽，并指定 HalfDepth 为半深。
public sealed record Prop(string Kind, float X, float Z, float Scale = 1, float Yaw = 0,
    float Radius = 0, float Height = 0, float HalfDepth = 0);

// 共鸣碑是场景内的可调查支线目标。RequiresStars 使用当前场景的星芒位掩码。
public sealed record Seal(Spot Spot, string Name, int RequiresStars = 0);

public sealed record Region(string Id, string Name, float MinZ, float MaxZ,
    float MinX = -1_000_000, float MaxX = 1_000_000, Prop[]? Preview = null)
{
    public float Distance(float x, float z)
    {
        float dx = MathF.Max(0, MathF.Max(MinX - x, x - MaxX));
        float dz = MathF.Max(0, MathF.Max(MinZ - z, z - MaxZ));
        return MathF.Sqrt(dx * dx + dz * dz);
    }
}

public sealed class RegionRequest(string id)
{
    public string Id { get; } = id;
    public Prop[]? Props { get; set; }
}

public sealed class World(string id, Landscape style, Spot spawn)
{
    public string Id { get; } = id;
    public Landscape Style { get; } = style;
    public Spot Spawn { get; } = spawn;
    public float Limit { get; init; } = 23;
    public float RegionPrefetch { get; init; } = 7;
    public float RegionRetain { get; init; } = 9;
    public float? Water { get; init; }
    public List<Spot> Stars { get; } = [];
    public List<Seal> Seals { get; } = [];
    public List<Spot> Path { get; } = [];
    public List<Prop> Props { get; } = [];
    public List<Region> Regions { get; } = [];
    [JsonIgnore] public List<Prop> RegionalProps { get; } = [];
    public int Extent { get; init; } = 34;
    public float[] Heights { get; private set; } = [];

    // 把插件的地形函数烘焙为数值，不能把函数本身交给常驻玩家或宿主。
    public void Sculpt(Func<float, float, float> sample)
    {
        int width = 2 * Extent + 1;
        Heights = new float[width * width];
        int i = 0;
        for (int z = -Extent; z <= Extent; z++)
            for (int x = -Extent; x <= Extent; x++)
                Heights[i++] = MathF.Round(sample(x, z), 3);
    }

    public float Ground(float x, float z)
    {
        int width = 2 * Extent + 1;
        float u = Math.Clamp(x + Extent, 0, width - 1);
        float v = Math.Clamp(z + Extent, 0, width - 1);
        int i = Math.Min((int)u, width - 2), j = Math.Min((int)v, width - 2);
        float a = u - i, b = v - j;
        int k = j * width + i;
        // 与 WebGL 同一条对角线剖分，每个三角形内线性插值。
        return a + b <= 1
            ? Heights[k] * (1 - a - b) + Heights[k + 1] * a + Heights[k + width] * b
            : Heights[k + width + 1] * (a + b - 1) + Heights[k + 1] * (1 - b) + Heights[k + width] * (1 - a);
    }
}

public sealed class SceneRequest(string id)
{
    public string Id { get; } = id;
    public World? Result { get; set; }
}

public sealed record PlayerInput(float Seconds = 0, float Forward = 0, float Right = 0,
    float Turn = 0, float Tilt = 0, bool Sprint = false, bool Jump = false, bool Home = false,
    bool Restart = false, bool Interact = false);

public sealed record PlayerState(float X, float Y, float Z, float Yaw, float Pitch, float Heading,
    float Speed, bool Airborne, int Mask, int Total)
{
    public int SealMask { get; init; }
    public int SealTotal { get; init; }
    public int MasteryMask { get; init; }
}

public sealed class PlayerFrame(World world, PlayerInput input)
{
    public World World { get; } = world;
    public PlayerInput Input { get; } = input;
    public PlayerState? Result { get; set; }
}
