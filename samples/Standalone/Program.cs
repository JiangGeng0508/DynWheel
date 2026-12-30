using Comet;
using DynWheel;

if (args is not ([] or ["--check"]))
{
    Console.Error.WriteLine("Usage: Standalone [--check]");
    return 1;
}

bool replay = args.Length > 0 || Console.IsInputRedirected || Console.IsOutputRedirected;
using var game = new CometGame(replay);
if (replay)
{
    for (int i = 0; i < CometGame.ReplayTicks; ++i) game.Engine.Step();
    game.PrintResult();
    return 0;
}

Console.WriteLine("COMET    W/S or arrows to steer    * +1    X -1    R reload    Esc quit");
var origin = Console.CursorTop;
int direction = 0;
long release = 0;
bool reload;
do
{
    reload = false;
    using var stop = new CancellationTokenSource();
    using var listener = game.Engine.Events.Subscribe<FixedUpdate>(step =>
    {
        while (Console.KeyAvailable)
        {
            var key = Console.ReadKey(true).Key;
            if (key is ConsoleKey.Escape or ConsoleKey.R)
            {
                reload = key == ConsoleKey.R;
                stop.Cancel();
                return;
            }
            direction = key switch
            {
                ConsoleKey.W or ConsoleKey.UpArrow => -1,
                ConsoleKey.S or ConsoleKey.DownArrow => 1,
                _ => 0
            };
            release = step.Tick + 10;
        }
        game.Steer(step.Tick < release ? direction : 0);
        if (step.Tick % 3 == 0) Draw(game.State, origin);
    });
    game.Engine.Run(stop.Token);
    if (reload)
    {
        try { game.Reload(); }
        catch (Exception error) { Console.WriteLine(error.GetBaseException().Message); }
    }
} while (reload);
return 0;

static void Draw(Flight state, int origin)
{
    const int width = 64, height = 16;
    Span<char> pixels = stackalloc char[(width + 1) * height];
    pixels.Fill(' ');
    for (int y = 0; y < height; y++) pixels[y * (width + 1) + width] = '\n';
    foreach (var star in state.Stars)
    {
        if (star.Taken || star.X is < 0 or >= Flight.Width) continue;
        pixels[(int)(star.Y * height / Flight.Height) * (width + 1) + (int)(star.X * width / Flight.Width)] =
            star.Hazard ? 'X' : '*';
    }
    pixels[(int)(state.ShipY * height / Flight.Height) * (width + 1) + Flight.ShipX * width / Flight.Width] = '>';
    Console.SetCursorPosition(0, Math.Min(origin, Math.Max(0, Console.BufferHeight - height - 2)));
    Console.Out.Write(pixels);
    Console.Write($"Score {state.Score:D4}     Tick {state.Time}     ");
}
