using System.Text.Json;
using Host.Contracts.Sky;

namespace Host.Sky;

internal static partial class SkyChecks
{
    private static void Require(bool pass, string check)
    {
        if (!pass) throw new InvalidOperationException("Sky · " + check);
    }

    public static int Run(string moduleDir)
    {
        var dir = Directory.CreateTempSubdirectory("SkyChecks-");
        string save = Path.Combine(dir.FullName, "test.json");
        try
        {
            using (var s = new SkySession(moduleDir, save, new Random(183)))
            {
                Require(s.Assets == 6 && s.Subscriptions == 3 && s.Media("zenith.png") == null, "pilot scope");
                var labels = new List<string[]>();
                foreach (string lang in new[] { "zh", "en", "ja" })
                {
                    using var data = JsonDocument.Parse(s.Media(lang + ".json")!);
                    labels.Add(data.RootElement.EnumerateObject().Select(p => p.Name).Order().ToArray());
                }
                Require(labels[0].Length > 60 && labels.All(set => set.SequenceEqual(labels[0])), "locale keys");
                s.Apply(new("settings", Settings: new Options("ja", 37)));
                s.Apply(new("new"));
                s.Apply(new("answer", 1));
                s.Apply(new("tick", Steps: 8, Input: new(1, 0, Dash: true, Nova: true)));
                Require(s.State is { Dash: > 0, NovaCd: > 0, X: > 680 }, "skills");
                for (int i = 0; i < 1600 && s.State!.Phase != "lost"; i++)
                {
                    if (s.State!.Phase == "perk") s.Apply(new("pick"));
                    s.Apply(new("tick", Steps: 8, Input: new(AimY: -1)));
                }
                Require(s.State!.Phase == "lost", "defeat");
                s.Apply(new("continue"));
                Require(s.State is { Tick: 0, Phase: "talk", Trip.Hp: 100, Trip.Coins: 0 }, "retry");
                s.Apply(new("home"));
                Require(s.Assets == 6 && s.Media("meadow.png") == null && s.Unloaded == 1, "release island");
            }
            using (var s = new SkySession(moduleDir, save))
            {
                Require(s.Book.Settings is { Language: "ja", Music: 37 }, "saved settings");
                s.Apply(new("continue"));
                s.Apply(new("answer", 1));
                Fly(s, MeadowPath);
                Require(s.State!.Phase == "market", "first gate");
                s.Apply(new("buy", 3));
                s.Apply(new("buy", 2));
                Require(s.State.Trip.Perks[5] > 0 && s.State.Trip.Perks[0] > 0, "craft and buy");
            }
            using (var s = new SkySession(moduleDir, save))
            {
                s.Apply(new("continue"));
                Require(s.State is { Phase: "market" } && s.State.Trip.Perks[5] > 0, "market checkpoint");
                s.Apply(new("next"));
                ClearCrossing(s, Route.Reef);
                Require(s.Media("meadow.png") == null && s.Media("harbor.mp3") != null, "media swap");
                s.Apply(new("answer"));
                Fly(s, HarborPath);
                Require(s.State!.Phase == "market", "second gate");
                s.Apply(new("buy", 2));
                s.Apply(new("next"));
                ClearCrossing(s, Route.Belfry);
                Require(s.Assets == 9 && s.Subscriptions == 5 && s.Unloaded == 4, "island lifetime");
                s.Apply(new("answer"));
                Fly(s, (640,365), (640,152));
                Require(s.State!.Phase == "won" && s.State.Enraged && s.Book.Wins == 1
                    && s.Book.Checkpoint == null, "boss and victory");
                Console.WriteLine($"Victory · {s.State.Trip.Ticks} ticks · {s.State.Trip.Kills} kills · {s.State.Trip.Score} pts");
            }
            using (var s = new SkySession(moduleDir, save))
                Require(s.Book.Wins == 1 && s.Book.Best > 0 && (s.Book.Medals & 29) == 29, "records");
            File.WriteAllText(save, "{");
            using (var s = new SkySession(moduleDir, save))
            {
                Require(s.SaveError && s.Book.Wins == 0, "bad save fallback");
                s.Apply(new("new", 2));
                Require(!s.SaveError && File.ReadAllText(save + ".bak") == "{", "bad save backup");
            }
            CheckDetours(moduleDir, dir.FullName);
            CheckSingleDetour(moduleDir, dir.FullName, Route.Docks, mode: 1, seed: 20261230);
            CheckSingleDetour(moduleDir, dir.FullName, Route.Forge, mode: 2, seed: 72101);
            Console.WriteLine("ALL SKY CHECKS PASSED");
            return 0;
        }
        finally { dir.Delete(true); }
    }

    private static readonly (int, int)[] MeadowPath = [(276,306), (628,332), (663,209), (950,209),
        (946,530), (855,533), (657,528), (640,140)];
    private static readonly (int, int)[] HarborPath = [(378,178), (457,223), (525,440), (638,555),
        (680,324), (959,207), (1129,364)];

    private static void ClearCrossing(SkySession s, int stage)
    {
        Require(s.State?.Trip.Stage == stage, $"crossing {stage} missing");
        s.Apply(new("answer"));
        var a = s.State!;
        int kind = stage == Route.Reef ? 7 : 8;
        bool warned = false, attacked = false, secondPhase = false;
        while (a.Tick < 4500 && !a.Ready)
        {
            Require(a.Phase != "lost", $"lost on crossing {stage}");
            if (a.Phase == "perk") { Pick(s); continue; }
            s.Apply(new("tick", Steps: 4, Input: new(Y: (370 - a.Y) / 45,
                Nova: a.Foes.Any(f => Math.Abs(f.X-a.X)+Math.Abs(f.Y-a.Y)<205), Heal: a.Trip.Hp < 62)));
            var boss = a.Foes.Find(f => f.Kind == kind);
            if (boss is null) continue;
            warned |= s.Cues.Any(c => c.Kind == "lock");
            if (stage == Route.Reef)
            {
                attacked |= warned && boss.Age % 172 is >= 98 and < 134;
                secondPhase |= a.Enraged && s.Cues.Any(c => c.Kind == "enemy" && c.X == boss.X && c.Y == boss.Y);
            }
            else if (s.Cues.Any(c => c.Kind == "bell"))
            {
                attacked |= warned;
                secondPhase |= boss.Pattern == 2 && boss.Age % 220 >= 102;
            }
        }
        Require(attacked && a.Ready && a.Foes.Count == 0, $"crossing {stage} warning, attack and clear");
        // The unassisted main route leaves both guardians time for their full second pattern.
        if (!a.Trip.TideShield && !a.Trip.StormDrive)
            Require(secondPhase, $"crossing {stage} second phase");
        Fly(s, (640,152));
        Require(a.Phase == "market", $"crossing {stage} gate");
        Console.WriteLine($"Guardian {stage} · {a.Tick} ticks");
        // Refit at the two new stops before the next encounter.
        s.Apply(new("buy", 0));
        s.Apply(new("buy", 3));
        s.Apply(new("buy", 2));
        s.Apply(new("next"));
    }

    private static void Pick(SkySession s)
    {
        int[] choices = s.State!.Choices;
        int index = Array.IndexOf(choices, 1);
        if (index < 0) index = Array.IndexOf(choices, 0);
        s.Apply(new("pick", Math.Max(0, index)));
    }

    // Only player commands, no state mutation. Wait for each beacon, then the exit.
    private static void Fly(SkySession s, params (int X, int Y)[] route)
    {
        var a = s.State!;
        var map = s.Map!;
        foreach (var (x, y) in route)
        {
            int node = Array.FindIndex(map.Nodes, p => p.X == x && p.Y == y);
            for (int i = 0; i < 1400; i++)
            {
                if (a.Phase is "market" or "won") return;
                Require(a.Phase != "lost", $"defeated on {map.Number} at {a.X}, {a.Y}");
                if (a.Phase == "perk")
                {
                    Pick(s);
                    continue;
                }
                float dx = x - a.X, dy = y - a.Y;
                bool close = dx * dx + dy * dy < 28 * 28;
                if (close && (node < 0 || (map.Number == 2 ? a.Ready : a.Charge[node] >= 180))) break;
                var input = new Controls(close ? 0 : dx / 30, close ? 0 : dy / 30,
                    Nova: a.Foes.Any(f => MathF.Abs(f.X-a.X)+MathF.Abs(f.Y-a.Y)<210),
                    Heal: a.Trip.Hp < 60);
                s.Apply(new("tick", Steps: 4, Input: input));
                if (i == 1399) throw new InvalidOperationException($"Stuck at {a.X}, {a.Y} heading to {x}, {y}");
            }
        }
    }
}
