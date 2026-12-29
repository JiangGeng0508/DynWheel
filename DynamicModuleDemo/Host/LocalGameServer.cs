using System.Diagnostics;
using System.Net;

namespace Host;

internal static class LocalGameServer
{
    public static async Task<int> Run(string title, bool openBrowser,
        Func<HttpListenerContext, string, CancellationToken, Task<bool>> serve)
    {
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
            Console.WriteLine($"{title}  {address}  |  退出游戏或在终端按 Ctrl+C");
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
                    if (await serve(context, address, timeout.Token)) break;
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

}
