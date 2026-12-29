using System.Diagnostics;
using System.Net;
using System.Text.Json;
using Host.Contracts;

namespace Host.Explore;

internal static class ExploreServer
{
    private sealed record Command(int Revision, string? Scene, PlayerInput? Input, int RegionVersion = -1);
    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public static async Task<int> Run(string moduleDir, bool openBrowser)
    {
        using var session = new ExploreSession(moduleDir);
        using var listener = Listen(out string address);
        using var quit = new CancellationTokenSource();
        void Cancel(object? sender, ConsoleCancelEventArgs e)
        {
            e.Cancel = true;
            quit.Cancel();
        }
        Console.CancelKeyPress += Cancel;
        try
        {
            Console.WriteLine($"逐星行记  {address}  |  在帮助中退出，或在终端按 Ctrl+C");
            if (openBrowser)
            {
                try { Process.Start(new ProcessStartInfo(address) { UseShellExecute = true })?.Dispose(); }
                catch (Exception ex) { Console.WriteLine($"请手动打开上方网址。{ex.Message}"); }
            }

            // 同时最多执行一条游戏指令，避免订阅、引用计数与切换交错。
            while (!quit.IsCancellationRequested)
            {
                var context = await listener.GetContextAsync().WaitAsync(quit.Token);
                using var response = context.Response;
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(quit.Token);
                timeout.CancelAfter(TimeSpan.FromSeconds(5));
                try
                {
                    if (await Serve(context, address, session, timeout.Token)) break;
                }
                catch (Exception ex) when (ex is IOException or HttpListenerException or OperationCanceledException)
                {
                    // 浏览器刷新或取消请求时，已完成的指令仍然有效。
                    response.Abort();
                }
            }
        }
        catch (OperationCanceledException) when (quit.IsCancellationRequested) { }
        finally { Console.CancelKeyPress -= Cancel; }
        return 0;
    }

    private static HttpListener Listen(out string address)
    {
        for (int i = 0; ; i++)
        {
            address = $"http://127.0.0.1:{Random.Shared.Next(18000, 48000)}/";
            var listener = new HttpListener();
            listener.Prefixes.Add(address);
            try { listener.Start(); return listener; }
            catch (HttpListenerException) when (i < 8) { listener.Close(); }
        }
    }

    private static async Task<bool> Serve(HttpListenerContext context, string address,
        ExploreSession session, CancellationToken token)
    {
        var request = context.Request;
        var response = context.Response;
        response.Headers["Cache-Control"] = "no-store";
        response.Headers["X-Frame-Options"] = "DENY";
        response.Headers["X-Content-Type-Options"] = "nosniff";
        string? path = request.Url?.AbsolutePath;
        async Task Send(object value)
        {
            response.ContentType = "application/json; charset=utf-8";
            var bytes = JsonSerializer.SerializeToUtf8Bytes(value, Json);
            response.ContentLength64 = bytes.Length;
            await response.OutputStream.WriteAsync(bytes, token);
        }
        if (!request.IsLocal || request.UserHostName != new Uri(address).Authority)
        {
            response.StatusCode = 403;
            return false;
        }
        // 场景版本控制地形快照，区域版本仅控制局部物件。未变化时只发送玩家数据。
        object Snapshot(PlayerInput input, bool refresh, int regionVersion)
        {
            var player = session.Step(input);
            var stream = session.Regions;
            return new
            {
                session.Revision, world = refresh ? session.World : null, player,
                regionVersion = stream.Version, regionWarning = stream.Warning,
                streaming = new { stream.Loads, stream.Unloads, recent = stream.Recent,
                    assets = session.Assets, subscriptions = session.Subscriptions },
                regions = refresh || stream.Version != regionVersion ? stream.Content : null
            };
        }
        if (request.HttpMethod == "GET" && path == "/state")
        {
            await Send(Snapshot(new(), true, -1));
        }
        else if (request.HttpMethod == "GET" && path is "/" or "/style.css" or "/app.js" or "/render.js"
                 or "/geometry.js" or "/models.js" or "/world.js" or "/city.js")
        {
            string file = path == "/" ? "index.html" : path[1..];
            response.ContentType = Path.GetExtension(file) switch
            {
                ".html" => "text/html; charset=utf-8",
                ".css" => "text/css; charset=utf-8",
                _ => "text/javascript; charset=utf-8"
            };
            var bytes = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "Web", file), token);
            response.ContentLength64 = bytes.Length;
            await response.OutputStream.WriteAsync(bytes, token);
        }
        else if (request.HttpMethod == "POST" && path is "/input" or "/quit")
        {
            if (request.Headers["Origin"] != address.TrimEnd('/') ||
                request.ContentType != "application/json" || request.ContentLength64 is < 0 or > 4096)
            {
                response.StatusCode = 403;
                return false;
            }
            if (path == "/quit")
            {
                await Send(new { closed = true });
                return true;
            }
            Command? command;
            try { command = await JsonSerializer.DeserializeAsync<Command>(request.InputStream, Json, token); }
            catch (JsonException) { command = null; }
            if (command is null || command.Input is { } input &&
                (!float.IsFinite(input.Seconds) || !float.IsFinite(input.Forward) ||
                 !float.IsFinite(input.Right) || !float.IsFinite(input.Turn) || !float.IsFinite(input.Tilt)))
            {
                response.StatusCode = 400;
                return false;
            }
            int previous = session.Revision;
            if (command.Scene is not null)
            {
                try { session.Switch(command.Scene); }
                catch (Exception ex) when (session.Revision == previous)
                {
                    Console.WriteLine($"切换失败，保留当前场景。{ex.Message}");
                    await Send(new { error = ex.GetBaseException().Message });
                    return false;
                }
            }
            bool refresh = command.Revision != session.Revision;
            await Send(Snapshot(refresh ? new() : command.Input ?? new(), refresh, command.RegionVersion));
        }
        else response.StatusCode = 404;
        return false;
    }
}
