using System.Text.Json;
using Host.Contracts.Sky;

namespace Host.Sky;

internal static class SkyChecks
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
            using (var s = new SkySession(moduleDir, save))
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
                Fly(s, (276,306), (628,332), (663,209), (950,209), (946,530), (855,533),
                    (657,528), (640,140));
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
                Require(s.Media("meadow.png") == null && s.Media("harbor.mp3") != null, "media swap");
                s.Apply(new("answer"));
                Fly(s, (378,178), (457,223), (525,440), (638,555), (680,324), (959,207), (1129,364));
                Require(s.State!.Phase == "market", "second gate");
                s.Apply(new("buy", 2));
                s.Apply(new("next"));
                Require(s.Assets == 9 && s.Subscriptions == 5 && s.Unloaded == 2, "island lifetime");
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
            Console.WriteLine("ALL SKY CHECKS PASSED");
            return 0;
        }
        finally { dir.Delete(true); }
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
                    int index = Array.IndexOf(a.Choices, 1);
                    if (index < 0) index = Array.IndexOf(a.Choices, 0);
                    s.Apply(new("pick", Math.Max(0, index)));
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
