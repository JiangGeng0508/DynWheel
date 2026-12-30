using System.Text.Json;
using Host.Contracts.Sky;
using ModuleHandle = Host.Contracts.ModuleHandle;

namespace Host.Sky;

internal sealed record Options(string Language = "zh", int Music = 58, int Sfx = 70,
    bool Quiet = false, bool Motion = true, bool Numbers = true, bool Contrast = false);

internal sealed class Logbook
{
    public int Version { get; init; } = 1;
    public Options Settings { get; set; } = new();
    public Voyage? Checkpoint { get; set; }
    public bool Market { get; set; }
    public int Best { get; set; }
    public int Wins { get; set; }
    public int Medals { get; set; }
}

internal sealed record SkyCommand(string Action, int Index = 0, int Steps = 1, Controls? Input = null,
    Options? Settings = null, int Revision = -1);

internal sealed class SkySession : IDisposable
{
    private static readonly string[] Names = ["meadow", "harbor", "zenith", "docks", "forge", "reef", "belfry"];
    private readonly string _path;
    private readonly Random _seeds;
    private readonly AssetSystem _assets;
    private readonly EventBus _events = new();
    private readonly ModuleLoader _loader;
    private readonly ModuleHandle _pilot;
    private ModuleHandle? _island;

    public Logbook Book { get; }
    public bool SaveError { get; private set; }
    public Flight? State { get; private set; }
    public Island? Map { get; private set; }
    public int Revision { get; private set; }
    public int Assets => _assets.ActiveAssetCount;
    public int Subscriptions => _events.SubscriptionCount;
    public int Unloaded { get; private set; }
    public List<Cue> Cues { get; } = [];

    public SkySession(string moduleDir, string path, Random? seeds = null)
    {
        _seeds = seeds ?? Random.Shared;
        _path = path;
        Book = Read();
        _assets = new(moduleDir);
        _loader = new(moduleDir, _assets, _events, (id, msg) => Console.WriteLine($"[{id}] {msg}"));
        _pilot = _loader.Load("skypilot");
    }

    private static bool Valid(Options? settings) => settings is
        { Language: "zh" or "en" or "ja", Music: >= 0 and <= 100, Sfx: >= 0 and <= 100 };

    private Logbook Read()
    {
        if (!File.Exists(_path)) return new();
        try
        {
            var book = JsonSerializer.Deserialize<Logbook>(File.ReadAllBytes(_path));
            if (book is { Version: 1 } && Valid(book.Settings) &&
                (book.Checkpoint is null || book.Checkpoint is { Mode: >= 0 and <= 2,
                    Stage: >= 0 and <= Route.Belfry, Perks.Length: 6, Hp: > 0, Potions: >= 0 and <= 5 } v &&
                    v.Perks.All(x => x is >= 0 and <= 999) && v.Perks[1] <= 4 && v.Perks[3] <= 2
                    && v.Perks[4] <= 3 && v.Hp <= v.MaxHp && ValidRoute(v, book.Market)))
                return book;
            throw new InvalidDataException("存档版本或内容无效");
        }
        catch (Exception e) when (e is JsonException or IOException or InvalidDataException or UnauthorizedAccessException)
        {
            Console.WriteLine($"无法读取存档，使用初始状态。{e.Message}");
            SaveError = true;
            return new();
        }
    }

    private static bool ValidRoute(Voyage v, bool market) => v.Stage switch
    {
        Route.Meadow => !v.TideShield && !v.StormDrive,
        Route.Docks => v.TideShield == market && !v.StormDrive,
        Route.Reef or Route.Harbor => !v.StormDrive,
        Route.Belfry => true,
        Route.Forge => v.StormDrive == market,
        Route.Zenith => !market,
        _ => false
    };

    private void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            if (SaveError && File.Exists(_path)) File.Copy(_path, _path + ".bak", true);
            string temp = _path + "." + Environment.ProcessId + ".tmp";
            File.WriteAllBytes(temp, JsonSerializer.SerializeToUtf8Bytes(Book));
            File.Move(temp, _path, true);
            SaveError = false;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Console.WriteLine($"存档暂仅在内存中。{e.Message}");
            SaveError = true;
        }
    }

    private static Voyage Copy(Voyage trip) =>
        JsonSerializer.Deserialize<Voyage>(JsonSerializer.SerializeToUtf8Bytes(trip))!;

    public byte[]? Media(string name)
    {
        var q = new MediaRequest(name);
        _events.Publish(q);
        return q.Bytes;
    }

    private void Release(ModuleHandle? handle)
    {
        if (handle is null) return;
        handle.Dispose();
        Program.CheckCollected(handle);
        Unloaded++;
    }

    private void Enter(Voyage trip, bool market = false)
    {
        string name = Names[trip.Stage];
        if (name != _island?.ModuleId)
        {
            var candidate = _loader.Load(name);
            var q = new IslandRequest(name);
            try
            {
                _events.Publish(q);
                if (q.Result?.Number != trip.Stage) throw new InvalidDataException(name);
            }
            catch { candidate.Dispose(); throw; }
            var previous = _island;
            _island = candidate;
            Map = q.Result;
            Release(previous);
            Revision++;
        }
        State = new(trip)
        {
            X = Map!.Spawn.X, Y = Map.Spawn.Y, Phase = market ? "market" : "talk",
            Ship = trip.Stage == Route.Docks && !market ? new Skiff(Map.Spawn) : null
        };
        Checkpoint();
    }

    private void Checkpoint()
    {
        Book.Checkpoint = Copy(State!.Trip);
        Book.Market = State.Phase == "market";
        Save();
    }

    public void Apply(SkyCommand command)
    {
        Cues.Clear();
        if (command.Revision >= 0 && command.Revision != Revision) return;
        Flight? a = State;
        switch (command.Action)
        {
            case "settings" when Valid(command.Settings):
                Book.Settings = command.Settings!;
                Save();
                return;
            case "new" when command.Index is >= 0 and <= 2:
                Enter(new Voyage { Mode = command.Index, Seed = _seeds.Next(1, int.MaxValue) });
                return;
            case "continue" when Book.Checkpoint != null:
                Enter(Copy(Book.Checkpoint), Book.Market);
                return;
            case "home":
                State = null;
                Map = null;
                Release(_island);
                _island = null;
                Revision++;
                return;
            case "next" or "detour" when a?.Phase == "market":
                int? destination = command.Action == "next" ? a.Trip.Destination : a.Trip.SideTrip;
                if (destination is null) return;
                var next = Copy(a.Trip);
                next.Stage = destination.Value;
                Enter(next);
                return;
            case "skip" when a is { Phase: "talk" or "lost", Trip.Stage: Route.Docks or Route.Forge }
                && Book.Checkpoint is { Destination: int onward } checkpoint:
                // Abandon all battle gains. The market purchases made before departure are safe.
                var restored = Copy(checkpoint);
                restored.Stage = onward;
                Enter(restored);
                return;
        }
        if (a is null) return;
        if (command.Action is "buy" or "pick" or "answer")
        {
            _events.Publish(new PilotChoice(a, command.Action, command.Index, Cues));
            if (a.Phase == "market" && Cues.Count > 0) Checkpoint();
            return;
        }
        if (command.Action != "tick" || a.Phase != "play") return;
        var input = command.Input ?? new();
        var before = Book.Medals;
        for (int i = 0; i < Math.Clamp(command.Steps, 1, 8) && a.Phase == "play"; i++)
        {
            _events.Publish(new PilotFrame(a, Map!, input, Cues));
            if (i == 0 && (input.Dash || input.Nova || input.Heal))
                input = input with { Dash = false, Nova = false, Heal = false };
        }
        var v = a.Trip;
        if (v.Kills >= 1) Book.Medals |= 1;
        if (v.BestCombo >= 6) Book.Medals |= 2;
        if (v.Perks[5] > 0) Book.Medals |= 4;
        if (a.Phase == "market") Book.Medals |= 8;
        if (v.TideShield) Book.Medals |= 64;
        if (v.StormDrive) Book.Medals |= 128;
        if (a is { Phase: "market", Ship.Hull: 4 }) Book.Medals |= 256;
        if (a.Phase == "won")
        {
            Book.Medals |= 16;
            if (v.Mode == 1) Book.Medals |= 32;
            if (v.TideShield && v.StormDrive) Book.Medals |= 512;
            Book.Wins++;
            Book.Checkpoint = null;
            Book.Market = false;
        }
        if (before != Book.Medals) Cues.Add(new("medal", a.X, a.Y, Book.Medals ^ before));
        if (a.Phase is "won" or "lost" or "market") Book.Best = Math.Max(Book.Best, v.Score);
        if (a.Phase == "market") Checkpoint();
        else if (a.Phase is "won" or "lost" || before != Book.Medals) Save();
    }

    public object Snapshot(bool full) => new
    {
        Revision, name = _island?.ModuleId, map = full ? Map : null, State, Cues, SaveError,
        book = full ? Book : null, Book.Medals, Book.Best, Book.Wins, Assets, Subscriptions, Unloaded
    };

    public void Dispose()
    {
        try { Release(_island); }
        finally { Release(_pilot); }
        Console.WriteLine($"Sky · assets {Assets} · subscriptions {Subscriptions}");
        if (Assets != 0 || Subscriptions != 0) throw new InvalidOperationException("Sky resources still active");
    }
}
