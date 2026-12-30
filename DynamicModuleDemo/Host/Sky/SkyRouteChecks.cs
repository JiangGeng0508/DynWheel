using Host.Contracts.Sky;

namespace Host.Sky;

internal static partial class SkyChecks
{
    private static void CheckSingleDetour(string moduleDir, string dir, int detour, int mode, int seed)
    {
        bool escort = detour == Route.Docks;
        string path = Path.Combine(dir, $"solo-{detour}.json");
        using var s = new SkySession(moduleDir, path, new Random(seed));
        s.Apply(new("new", mode));
        s.Apply(new("answer", 1));
        if (mode == 2)
        {
            // Story mode should never bring the first reinforcement forward.
            for (int i = 0; i < 12; i++) s.Apply(new("tick", Steps: 8));
            Require(s.State!.Spawned == 0, "story wave timing");
            s.Apply(new("continue"));
            s.Apply(new("answer", 1));
        }

        void Depart(bool side)
        {
            Require(s.State!.Phase == "market", $"shop on {s.State.Trip.Stage}");
            foreach (int item in new[] { 3, 3, 0, 2, 2, 1, 1 }) s.Apply(new("buy", item));
            s.Apply(new(side ? "detour" : "next"));
        }

        Fly(s, MeadowPath);
        Depart(escort);
        if (escort)
        {
            s.Apply(new("answer"));
            Sail(s);
            Depart(false);
        }
        ClearCrossing(s, Route.Reef);
        s.Apply(new("answer"));
        Fly(s, HarborPath);
        Depart(!escort);
        if (!escort)
        {
            s.Apply(new("answer"));
            FightWarden(s);
            Depart(false);
        }
        ClearCrossing(s, Route.Belfry);
        s.Apply(new("answer"));
        var a = s.State!;
        Require(a.Trip.Stage == Route.Zenith && a.Trip.TideShield == escort
            && a.Trip.StormDrive == !escort && s.Unloaded == 5, "single reward and island order");
        Fly(s, (640,365), (640,152));
        int medals = (escort ? 64 : 128) | (mode == 1 ? 32 : 0);
        Require(a.Phase == "won" && a.Enraged && s.Book.Wins == 1 && s.Book.Checkpoint == null
            && (s.Book.Medals & (32 | 64 | 128 | 512)) == medals, $"solo {detour} ending");
        Console.WriteLine($"Single detour {detour} · mode {mode} · {a.Trip.Ticks} ticks");
    }

    private static void CheckDetours(string moduleDir, string dir)
    {
        string save = Path.Combine(dir, "routes.json"), fork = Path.Combine(dir, "skip.json");
        CheckShipLoss(moduleDir, Path.Combine(dir, "hull.json"));
        // The five-island release wrote its computed destination into the shop save.
        File.WriteAllText(fork, """{"Version":1,"Market":true,"Checkpoint":{"Stage":1,"Destination":2,"Coins":9}}""");
        using (var s = new SkySession(moduleDir, fork))
        {
            s.Apply(new("continue"));
            Require(s.State is { Phase: "market", Trip.Stage: Route.Harbor, Trip.SideTrip: Route.Forge },
                "legacy harbor shop");
            s.Apply(new("next"));
            Require(s.State is { Trip.Stage: Route.Belfry, Trip.Coins: 9 }, "recompute legacy destination");
        }
        // Old entrance save, with neither new reward in the JSON. Reproducible pilot rolls.
        File.WriteAllText(save, """{"Version":1,"Checkpoint":{"Stage":0,"Mode":0,"Seed":183}}""");
        using (var s = new SkySession(moduleDir, save))
        {
            s.Apply(new("continue"));
            Require(!s.SaveError && s.State is { Trip.TideShield: false, Trip.StormDrive: false }, "legacy v1");
            s.Apply(new("detour"));
            Require(s.State!.Trip.Stage == Route.Meadow, "detour outside shop");
            s.Apply(new("answer", 1));
            Fly(s, MeadowPath);
            s.Apply(new("buy", 3));
            s.Apply(new("buy", 2));
            int revision = s.Revision;
            s.Apply(new("detour"));
            s.Apply(new("answer", Revision: revision));
            Require(s.State is { Phase: "talk", Ship.Hull: 4, Trip.Stage: Route.Docks }
                && s.Media("docks.png") != null && s.Media("meadow.png") == null, "dock load and stale command");
            File.Copy(save, fork, true);
        }
        using (var s = new SkySession(moduleDir, fork))
        {
            s.Apply(new("continue"));
            var start = s.Book.Checkpoint!;
            s.Apply(new("answer", 1));
            s.Apply(new("skip"));
            Require(s.State!.Phase == "play", "cannot abandon during a tick");
            for (int i = 0; i < 750 && s.State.Phase != "lost"; i++)
            {
                if (s.State.Phase == "perk") Pick(s);
                s.Apply(new("tick", Steps: 8, Input: new(AimX: -1)));
            }
            Require(s.State is { Phase: "lost", Ship.Moving: false, Trip.TideShield: false }, "abandoned skiff");
            s.Apply(new("skip"));
            var v = s.State!.Trip;
            Require(v.Stage == Route.Reef && v.Coins == start.Coins && v.Hp == start.Hp &&
                v.Score == start.Score && v.Perks.SequenceEqual(start.Perks) && !v.TideShield, "skip rollback");
        }
        using (var s = new SkySession(moduleDir, save))
        {
            s.Apply(new("continue"));
            s.Apply(new("answer"));
            Sail(s);
            Require(s.State is { Phase: "market", Ship.Waypoint: 3, Trip.TideShield: true }
                && (s.Book.Medals & 64) != 0, "escort reward");
            Console.WriteLine($"Escort · hull {s.State!.Ship!.Hull}/4 · {s.State.Tick} ticks");
            s.Apply(new("detour"));
            Require(s.State.Trip.Stage == Route.Docks, "no repeated detour");
            s.Apply(new("buy", 2));
        }
        using (var s = new SkySession(moduleDir, save))
        {
            s.Apply(new("continue"));
            Require(s.State is { Phase: "market", Trip.TideShield: true }, "dock checkpoint");
            s.Apply(new("next"));
            ClearCrossing(s, Route.Reef);
            s.Apply(new("answer"));
            Fly(s, HarborPath);
            Require(s.State!.Phase == "market", "dock to harbor");
            s.Apply(new("buy", 3));
            s.Apply(new("buy", 2));
            s.Apply(new("detour"));
            Require(s.Media("forge.mp3") != null && s.Media("harbor.mp3") == null && s.Unloaded == 3,
                "forge media swap");
            File.Copy(save, fork, true);
        }
        using (var s = new SkySession(moduleDir, fork))
        {
            s.Apply(new("continue"));
            s.Apply(new("skip"));
            Require(s.State is { Trip.Stage: Route.Belfry, Trip.TideShield: true, Trip.StormDrive: false },
                "skip forge retains shield");
        }
        using (var s = new SkySession(moduleDir, save))
        {
            s.Apply(new("continue"));
            s.Apply(new("answer"));
            FightWarden(s);
            Require(s.State is { Phase: "market", Trip.StormDrive: true } && (s.Book.Medals & 128) != 0,
                "forge clear");
        }
        using (var s = new SkySession(moduleDir, save))
        {
            s.Apply(new("continue"));
            Require(s.State is { Phase: "market", Trip.TideShield: true, Trip.StormDrive: true }, "forge checkpoint");
            s.Apply(new("next"));
            ClearCrossing(s, Route.Belfry);
            s.Apply(new("answer"));
            var a = s.State!;
            for (int i = 0; i < 12; i++) s.Apply(new("tick", Steps: 8, Input: new(Y: -1)));
            s.Apply(new("tick", Input: new(Dash: true)));
            Require(a.Arcs.Count > 0 && s.Cues.Any(c => c.Kind == "arc"), "storm drive on dash");
            BreakEclipse(s);
            Fly(s, (640,365), (640,152));
            Require(a.Phase == "won" && s.Book.Wins == 1 && (s.Book.Medals & 704) == 704
                && s.Book.Checkpoint is null && s.Assets == 9 && s.Subscriptions == 5, "all routes victory");
            Console.WriteLine($"All routes · {a.Trip.Ticks} ticks · {a.Trip.Kills} kills · {a.Trip.Score} pts");
        }
        using (var s = new SkySession(moduleDir, save))
            Require(s.Book.Wins == 1 && (s.Book.Medals & 704) == 704, "route medals saved");
    }

    private static void CheckShipLoss(string moduleDir, string save)
    {
        // Enough armor to isolate damage to the ship. Aim over the side and let it drift away.
        File.WriteAllText(save, """
            {"Version":1,"Checkpoint":{"Stage":3,"Mode":2,"Seed":183,"Hp":350,"Perks":[0,0,10,0,0,0]}}
            """);
        using var s = new SkySession(moduleDir, save);
        s.Apply(new("continue"));
        s.Apply(new("answer"));
        int hits = 0;
        while (s.State!.Phase == "play" && s.State.Tick < 2500)
        {
            s.Apply(new("tick", Steps: 8, Input: new(AimX: -1)));
            hits += s.Cues.Count(c => c.Kind == "breach");
        }
        Require(hits == 4 && s.State is { Ship.Hull: 0, Trip.Hp: > 0, Phase: "lost" }, "ship loss");
        s.Apply(new("continue"));
        Require(s.State is { Ship.Hull: 4, Ship.Waypoint: 0, Trip.TideShield: false, Tick: 0 }, "fresh ship on retry");
        Console.WriteLine("Docks · four breaches sink the ship, retry restores it");
    }

    private static void BreakEclipse(SkySession s)
    {
        var a = s.State!;
        int sealedCount = 0;
        bool waited = false;
        while (a.Tick < 2600 && sealedCount < 2)
        {
            Require(a.Phase != "lost", "defeated in eclipse");
            if (a.Phase == "perk") { Pick(s); continue; }
            float x = a.Rifts == 0 ? 640 : (a.Rifts & 1) != 0 ? 165 : 1115;
            float dx = x - a.X, dy = 364 - a.Y;
            bool dash = false;
            if (a.Rifts != 0)
            {
                var owl = a.Foes.Single(f => f.Kind == 3);
                Require(owl.Shielded && owl.Hp == owl.Max / 2, "eclipse guard");
                if (Math.Abs(dx) < 125 && Math.Abs(dy) < 42)
                {
                    if (!waited)
                    {
                        for (int i = 0; i < 8; i++) s.Apply(new("tick", Steps: 4, Input: new(-1)));
                        Require(a.Rifts == 3, "walking cannot seal a rift");
                        waited = true;
                        continue;
                    }
                    dash = true;
                }
            }
            s.Apply(new("tick", Steps: 4, Input: new(dx / 55, dy / 55, Dash: dash, Heal: a.Trip.Hp < 60)));
            if (s.Cues.Any(c => c.Kind == "seal"))
            {
                sealedCount++;
                Require(a.ShieldCd == 0 && a.DashCd == 0, "seal recharges both rewards");
            }
        }
        Require(sealedCount == 2 && a.Rifts == 0 && waited && a.Foes.Any(f => f.Kind == 3 && !f.Shielded),
            $"eclipse broken · {sealedCount} at {a.X}, {a.Y}");
        Console.WriteLine("Eclipse · dash through both rifts and restore shield");
    }

    private static void Sail(SkySession s)
    {
        var a = s.State!;
        var ship = a.Ship!;
        bool sawRaider = false;
        while (a.Tick < 2400 && a.Phase != "market")
        {
            Require(a.Phase != "lost", $"ship lost at {ship.Waypoint}, hull {ship.Hull}");
            if (a.Phase == "perk") { Pick(s); continue; }
            var target = a.Foes.FirstOrDefault(f => f.Kind == 5 && f.Delay == 0);
            sawRaider |= target != null;
            var input = new Controls((ship.X - a.X) / 65, (ship.Y - a.Y) / 65,
                (target?.X ?? a.X) - a.X, (target?.Y ?? a.Y) - a.Y,
                Nova: target?.Pattern > 0, Heal: a.Trip.Hp < 60);
            s.Apply(new("tick", Steps: 4, Input: input));
        }
        Require(sawRaider, "raiders intercept the ship");
    }

    private static void FightWarden(SkySession s)
    {
        var a = s.State!;
        bool warning = false, strike = false, recovered = false, crossed = false;
        int firstBlock = -1;
        while (a.Tick < 4000 && !a.Ready)
        {
            Require(a.Phase != "lost", "defeated at forge");
            if (a.Phase == "perk") { Pick(s); continue; }
            var boss = a.Foes.Find(f => f.Kind == 4);
            if (a.Foes.Any(f => f.Kind == 6))
                Require(boss is { Shielded: true } && boss.Hp == boss.Max, "warden protected");
            warning |= a.Beams.Any(b => b.Delay > 0);
            crossed |= a.Beams.Count == 2;
            var input = new Controls(Y: a.Y > 370 ? -1 : 0, Heal: a.Trip.Hp < 60, Nova: a.Enraged);
            s.Apply(new("tick", Steps: 4, Input: input));
            strike |= s.Cues.Any(c => c.Kind == "beam");
            if (firstBlock < 0 && s.Cues.Any(c => c.Kind == "guard")) firstBlock = a.Tick;
            if (s.Cues.Any(c => c.Kind == "charged"))
                recovered = firstBlock >= 0 && a.Tick - firstBlock == 720;
        }
        Require(a.Ready && warning && strike && crossed && (!a.Trip.TideShield || recovered) && a.Beams.Count == 0,
            $"warden · warning {warning}, strike {strike}, crossfire {crossed}, recharge {recovered}, tick {a.Tick}");
        Console.WriteLine($"Forge · shield, pylons, crossfire and recovery · {a.Tick} ticks");
        Fly(s, (640,146));
    }
}
