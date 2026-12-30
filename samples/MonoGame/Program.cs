using Comet;
using DynWheel;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

if (args is not ([] or ["--smoke"] or ["--smoke", _]))
{
    Console.Error.WriteLine("Usage: MonoGame [--smoke [capture.png]]");
    return 1;
}
using var client = new CometClient(args.Length > 0, args.ElementAtOrDefault(1));
client.Run();
return 0;

internal sealed class CometClient : Game
{
    private readonly GraphicsDeviceManager _graphics;
    private readonly bool _smoke;
    private readonly string? _capture;
    private readonly CometGame _game;
    private readonly CancellationTokenSource _shutdown = new();
    private Task<PreparedModule>? _pending;
    private SpriteBatch _batch = null!;
    private AssetHandle<Texture2D> _sky = null!, _sheet = null!;
    private KeyboardState _lastKeys;
    private int _frame;
    private string _score = "000";
    private int _displayed;
    private int _warning;
    private const int Scale = 3;

    public CometClient(bool smoke, string? capture)
    {
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = Flight.Width * Scale,
            PreferredBackBufferHeight = Flight.Height * Scale,
            SynchronizeWithVerticalRetrace = !smoke
        };
        Window.Title = "Comet  /  DynWheel + MonoGame";
        IsFixedTimeStep = false;
        _smoke = smoke;
        _capture = capture;
        _game = new CometGame(smoke);
    }

    protected override void LoadContent()
    {
        _batch = new SpriteBatch(GraphicsDevice);
        _game.Engine.Assets.Register(stream => Texture2D.FromStream(GraphicsDevice, stream));
        _sky = _game.Module.LoadAsset<Texture2D>("sky.png");
        _sheet = _game.Module.LoadAsset<Texture2D>("sprites.png");
    }

    // Decode both candidate textures on the graphics thread before retiring the old generation.
    private void Reload(PreparedModule snapshot)
    {
        AssetHandle<Texture2D>? sky = null, sheet = null;
        try
        {
            _game.Reload(snapshot, scope =>
            {
                sky = scope.Load<Texture2D>("sky.png");
                sheet = scope.Load<Texture2D>("sprites.png");
                if (sky.Asset.Width != Flight.Width || sky.Asset.Height != Flight.Height ||
                    sheet.Asset.Width < 144 || sheet.Asset.Height < 21)
                    throw new InvalidDataException("Incompatible texture sizes");
            });
        }
        finally
        {
            if (sky is { IsValid: true } && sheet is { IsValid: true }) (_sky, _sheet) = (sky, sheet);
        }
    }

    protected override void Update(GameTime gameTime)
    {
        if (_smoke)
        {
            _pending ??= _game.Engine.PrepareAsync("comet", _shutdown.Token);
            // Vary host frames, including those with no simulation and those with multiple steps.
            int ms = (_frame++ % 3) switch { 0 => 8, 1 => 12, _ => 30 };
            _game.Engine.Advance(TimeSpan.FromMilliseconds(ms));
        }
        else
        {
            var keys = Keyboard.GetState();
            if (keys.IsKeyDown(Keys.Escape)) Exit();
            if (keys.IsKeyDown(Keys.R) && _lastKeys.IsKeyUp(Keys.R))
                _pending ??= _game.Engine.PrepareAsync("comet", _shutdown.Token);
            if (_pending is { IsCompleted: true })
            {
                try { Reload(_pending.GetAwaiter().GetResult()); _warning = 0; }
                catch (Exception error)
                {
                    Console.Error.WriteLine(error.GetBaseException().Message);
                    _warning = 180;
                }
                _pending = null;
            }
            bool up = keys.IsKeyDown(Keys.W) || keys.IsKeyDown(Keys.Up);
            bool down = keys.IsKeyDown(Keys.S) || keys.IsKeyDown(Keys.Down);
            _game.Steer((down ? 1 : 0) - (up ? 1 : 0));
            _game.Engine.Advance(gameTime.ElapsedGameTime);
            _lastKeys = keys;
        }
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.Black);
        _batch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: Matrix.CreateScale(Scale));
        _batch.Draw(_sky.Asset, Vector2.Zero, Color.White);

        var state = _game.State;
        for (int i = 0; i < 64; i++)
        {
            int x = Flight.Width - (int)(i * 149 + state.Distance * (0.15f + i % 5 * 0.09f)) % Flight.Width;
            Fill(x, (i * 137) % Flight.Height, i % 3 + 1, 1, Color.White * 0.6f);
        }
        foreach (ref readonly var star in state.Stars.AsSpan())
        {
            if (star.Taken) continue;
            int x = (int)star.X, y = (int)star.Y;
            if (star.Hazard)
                Sprite(x - 6, y - 6, new Rectangle(36, 0, 13, 13));
            else
            {
                int pulse = (int)((state.Time + x) / 6 % 3);
                Fill(x - 1, y - 6 - pulse, 3, 13 + 2 * pulse, Color.Gold * 0.3f);
                Fill(x - 6 - pulse, y - 1, 13 + 2 * pulse, 3, Color.Gold * 0.3f);
                Sprite(x - 5, y - 5, new Rectangle(24, 0, 11, 11));
            }
        }

        int sy = (int)MathHelper.Lerp(state.PreviousY, state.ShipY, (float)_game.Engine.Interpolation);
        for (int i = 0; i < 24; i++)
            Fill(Flight.ShipX - 12 - i, sy - 1 + (int)(2 * Math.Sin((state.Time - i) * .32)), 2, 3,
                Color.Cyan * (1 - i / 24f));
        Sprite(Flight.ShipX - 12, sy - 8, new Rectangle(0, 0, 24, 16));
        if (state.Flash > 0)
        {
            for (int i = 0; i < 8; i++)
            {
                int radius = 24 - state.Flash;
                Fill(Flight.ShipX + (int)(radius * Math.Cos(i * Math.PI / 4)),
                    sy + (int)(radius * Math.Sin(i * Math.PI / 4)), 2, 2, Color.White * (state.Flash / 12f));
            }
        }

        if (_displayed != state.Score) _score = (_displayed = state.Score).ToString("D3");
        Sprite(10, 10, new Rectangle(24, 0, 11, 11));
        Text(_score, 25, 10, 2, Color.White);
        Text("W S  MOVE    R  RELOAD    ESC  EXIT", 234, 12, 1, new Color(222, 228, 255));
        if (_warning > 0)
        {
            Text("RELOAD FAILED", 140, 11, 2, Color.OrangeRed);
            _warning--;
        }
        _batch.End();
        base.Draw(gameTime);
        if (_smoke && state.Time >= CometGame.ReplayTicks) CheckFrame();
    }

    private void Sprite(int x, int y, Rectangle source) =>
        _batch.Draw(_sheet.Asset, new Vector2(x, y), source, Color.White);

    private void Fill(int x, int y, int width, int height, Color color) =>
        _batch.Draw(_sheet.Asset, new Rectangle(x, y, width, height), new Rectangle(50, 0, 1, 1), color);

    private void Text(string text, int x, int y, int size, Color color)
    {
        foreach (char ch in text)
        {
            if (ch != ' ')
            {
                int glyph = ch <= '9' ? ch - '0' : ch - 'A' + 10;
                _batch.Draw(_sheet.Asset, new Rectangle(x, y, 3 * size, 5 * size),
                    new Rectangle(4 * glyph, 16, 3, 5), color);
            }
            x += 4 * size;
        }
    }

    private void CheckFrame()
    {
        int w = GraphicsDevice.Viewport.Width, h = GraphicsDevice.Viewport.Height;
        var pixels = new Color[w * h];
        GraphicsDevice.GetBackBufferData(pixels);
        bool ship = pixels.Any(p => p is { R: 58, G: 228, B: 238 });
        if (_game.Engine.Tick != CometGame.ReplayTicks || _game.Engine.DroppedSteps != 0 ||
            !ship || !pixels.Any(p => p.R > 200 && p.G < 150))
            throw new InvalidOperationException("Frame verification failed");
        if (_capture is not null)
        {
            using var result = new Texture2D(GraphicsDevice, w, h);
            result.SetData(pixels);
            using var output = File.Create(_capture);
            result.SaveAsPng(output, w, h);
        }
        _game.PrintResult();
        var previous = _sky.Asset;
        Reload(_pending!.GetAwaiter().GetResult());
        if (!previous.IsDisposed || _sky.Asset.IsDisposed || _game.Engine.Assets.ActiveAssetCount != 3)
            throw new InvalidOperationException("Texture lifetime verification failed");
        Console.WriteLine($"MONOGAME OK {w}x{h} frames={_frame} reload=ok");
        Exit();
    }

    protected override void UnloadContent()
    {
        _shutdown.Cancel();
        _shutdown.Dispose();
        _game.Dispose();
        _batch?.Dispose();
        base.UnloadContent();
    }
}
