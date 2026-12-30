namespace Host.Contracts.Sky;

// Stage numbers 0–2 are also the original v1 checkpoint IDs.
public static class Route
{
    public const int Meadow = 0, Harbor = 1, Zenith = 2, Docks = 3, Forge = 4, Reef = 5, Belfry = 6;
    public static int? Direct(int stage) => stage switch
    {
        Meadow or Docks => Reef,
        Reef => Harbor,
        Harbor or Forge => Belfry,
        Belfry => Zenith,
        _ => null
    };
    public static int? Detour(int stage) => stage switch
    {
        Meadow => Docks,
        Harbor => Forge,
        _ => null
    };
}

// All messages and snapshots stay in the shared assembly, including the save format.
public sealed record Point(float X, float Y);
public sealed record Island(int Number, Point Spawn, Point Gate, Point[] Nodes, Point[] Rocks,
    Point[] Portals, int[] Enemies, int SpawnInterval, int HazardInterval);
public sealed class IslandRequest(string id)
{
    public string Id => id;
    public Island? Result { get; set; }
}

public sealed class MediaRequest(string name)
{
    public string Name => name;
    public byte[]? Bytes { get; set; }
}

// A tick is exactly 1/60 s. Analog inputs are normalized inside the module.
public sealed record Controls(float X = 0, float Y = 0, float AimX = 0, float AimY = 0,
    bool Dash = false, bool Nova = false, bool Heal = false);
public sealed record Cue(string Kind, float X = 0, float Y = 0, int Value = 0);
public sealed record PilotFrame(Flight State, Island Map, Controls Input, List<Cue> Cues);
public sealed record PilotChoice(Flight State, string Action, int Index, List<Cue> Cues);

public sealed class Voyage
{
    public int Stage { get; set; }
    public int Mode { get; init; }
    public int Seed { get; set; } = 183;
    public int Hp { get; set; } = 100;
    public int Potions { get; set; } = 2;
    public int Coins { get; set; }
    public int Feathers { get; set; }
    public int Xp { get; set; }
    public int Kills { get; set; }
    public int Score { get; set; }
    public int Ticks { get; set; }
    public int BestCombo { get; set; }
    public bool TideShield { get; set; }
    public bool StormDrive { get; set; }
    public int? Destination => Route.Direct(Stage);
    public int? SideTrip => Route.Detour(Stage);
    public int[] Perks { get; init; } = new int[6];
    public int Level => 1 + Perks.Sum();
    public int Next => Level * 3 + 4;
    public int MaxHp => 100 + Perks[2] * 25;
}

public sealed class Flight(Voyage trip)
{
    public Voyage Trip => trip;
    public string Phase { get; set; } = "talk";
    public float X, Y, Vx, Vy, Aim, Walk, DashX, DashY;
    public int Tick, IFrames, Dash, DashCd, NovaCd, ShotCd, Combo, ComboTime, Spawned, Serial;
    public bool Ready, Enraged;
    public Skiff? Ship;
    public int ShieldCd;
    public int Rifts; // Bits 0 and 1 correspond to the two outer nodes on Zenith.
    public List<Beam> Beams { get; } = [];
    public List<Arc> Arcs { get; } = [];
    public int[] Charge = new int[3];
    public int[] Choices = [];
    public List<Foe> Foes { get; } = [];
    public List<Bolt> Bolts { get; } = [];
    public List<Loot> Loot { get; } = [];
    public List<Storm> Storms { get; } = [];
}

public sealed class Skiff(Point start)
{
    public float X = start.X, Y = start.Y;
    public int Hull = 4, Waypoint, Flash;
    public bool Moving;
}

// Strike geometry lives in the snapshot so a replay also shows the warning and impact.
public sealed class Beam(bool vertical, float position)
{
    public bool Vertical = vertical;
    public float Position = position;
    public int Delay = 72;
}

public sealed class Arc(float x, float y, float endX, float endY)
{
    public float X = x, Y = y, EndX = endX, EndY = endY;
    public int Life = 15;
}

public sealed class Foe(int id, int kind, float x, float y, int hp, int delay)
{
    public int Id = id, Kind = kind, Max = hp, Hp = hp, Delay = delay, Age, Flash, Pattern;
    public bool Shielded;
    public float X = x, Y = y, Heading;
}

public sealed class Bolt(float x, float y, float angle, float speed, int damage, bool hostile)
{
    public float X = x, Y = y, Vx = MathF.Cos(angle) * speed, Vy = MathF.Sin(angle) * speed;
    public int Damage = damage, Life = 160;
    public bool Hostile = hostile;
}

public sealed class Loot(float x, float y, int kind)
{
    public float X = x, Y = y;
    public int Kind = kind, Life = 720;
}

public sealed class Storm(float x, float y)
{
    public float X = x, Y = y;
    public int Delay = 78;
}
