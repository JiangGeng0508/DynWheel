using System.Net;
using System.Text.Json;

namespace Host.Sky;

internal static class SkyServer
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { IncludeFields = true };

    public static async Task<int> Run(string moduleDir, bool openBrowser)
    {
        string root = Environment.GetEnvironmentVariable("SKY_SAVE_DIR") ??
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DynamicModuleDemo");
        string path = Path.GetFullPath(Path.Combine(root, "sky-v1.json"));
        using var session = new SkySession(moduleDir, path);
        return await LocalGameServer.Run("逐星航路", openBrowser,
            (context, address, token) => Serve(context, address, session, token));
    }

    private static async Task<bool> Serve(HttpListenerContext context, string address,
        SkySession session, CancellationToken token)
    {
        var request = context.Request;
        var response = context.Response;
        response.Headers["X-Frame-Options"] = "DENY";
        response.Headers["X-Content-Type-Options"] = "nosniff";
        response.Headers["Cache-Control"] = "no-store";
        if (!request.IsLocal || request.UserHostName != new Uri(address).Authority)
        {
            response.StatusCode = 403;
            return false;
        }
        async Task Send(byte[] data, string type = "application/json; charset=utf-8")
        {
            response.ContentType = type;
            response.ContentLength64 = data.Length;
            await response.OutputStream.WriteAsync(data, token);
        }

        string path = request.Url!.AbsolutePath;
        if (request.HttpMethod == "GET")
        {
            if (path == "/state")
            {
                await Send(JsonSerializer.SerializeToUtf8Bytes(session.Snapshot(true), Json));
                return false;
            }
            byte[]? bytes = null;
            if (path is "/" or "/sky.css" or "/game.js" or "/paint.js" or "/sound.js" or "/input.js" or "/ui.js")
            {
                if (path == "/") path = "/index.html";
                bytes = await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "Web", "sky", path[1..]), token);
            }
            else if (path.StartsWith("/media/", StringComparison.Ordinal)) bytes = session.Media(path[7..]);
            if (bytes != null)
            {
                await Send(bytes, Path.GetExtension(path) switch
                {
                    ".html" => "text/html; charset=utf-8",
                    ".js" => "text/javascript; charset=utf-8",
                    ".css" => "text/css; charset=utf-8",
                    ".png" => "image/png",
                    ".mp3" => "audio/mpeg",
                    _ => "application/json; charset=utf-8"
                });
                return false;
            }
        }
        else if (request.HttpMethod == "POST" && path is "/command" or "/quit")
        {
            if (request.Headers["Origin"] != address.TrimEnd('/') ||
                request.ContentType != "application/json" || request.ContentLength64 is < 0 or > 4096)
            {
                response.StatusCode = 403;
                return false;
            }
            if (path == "/quit")
            {
                await Send("{}"u8.ToArray());
                return true;
            }
            SkyCommand? cmd;
            try { cmd = await JsonSerializer.DeserializeAsync<SkyCommand>(request.InputStream, Json, token); }
            catch (JsonException) { cmd = null; }
            if (cmd == null || cmd.Input is { } input && (!float.IsFinite(input.X) || !float.IsFinite(input.Y)
                || !float.IsFinite(input.AimX) || !float.IsFinite(input.AimY)))
            {
                response.StatusCode = 400;
                return false;
            }
            try { session.Apply(cmd); }
            catch (Exception ex) when (ex is IOException or JsonException or InvalidDataException or UnauthorizedAccessException)
            {
                Console.WriteLine(ex.Message);
                response.StatusCode = 503;
                await Send("{}"u8.ToArray());
                return false;
            }
            bool full = cmd.Action != "tick" || cmd.Revision != session.Revision || session.State?.Phase != "play";
            await Send(JsonSerializer.SerializeToUtf8Bytes(session.Snapshot(full), Json));
            return false;
        }
        response.StatusCode = 404;
        return false;
    }
}
