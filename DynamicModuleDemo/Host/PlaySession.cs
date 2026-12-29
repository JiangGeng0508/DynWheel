using System.Runtime.CompilerServices;
using Host.Contracts;
using ModuleHandle = Host.Contracts.ModuleHandle;

namespace Host;

internal sealed class PlaySession(string moduleDir)
{
    private readonly AssetSystem _assets = new(moduleDir);
    private readonly EventBus _events = new();
    private readonly GameConsole _screen = new(moduleDir);
    private ModuleLoader? _loader;
    private ModuleHandle? _enemy;
    private ModuleHandle? _ui;
    private Battle _battle = new();
    private string? _banner;
    private string _message = "";

    public int Run()
    {
        try
        {
            Reload("守住三波进攻。敌人蓄势时，趁机攻击或喝药。");
            while (true)
            {
                _screen.Draw(_enemy is null ? null : _battle, _banner, _message,
                    _assets.ActiveAssetCount, _events.SubscriptionCount);
                char key = _screen.ReadCommand();
                switch (key)
                {
                    case 'q': return 0;
                    case 'x':
                        Close();
                        _message = "已卸载全部模块并通过回收检查。可替换 DLL 或修改资产，再按 R 继续。";
                        break;
                    case 'r':
                        Reload("已重载模块，回到本波开始时的状态。");
                        break;
                    case 'n':
                        _battle = new Battle();
                        Reload("新一局开始。");
                        break;
                    case 'e':
                        if (_screen.EditHealth(out var message)) Reload(message);
                        else _message = message;
                        break;
                    case 'u' when _enemy is not null:
                        ToggleUi();
                        break;
                    default:
                        if (_enemy is null) _message = "按 R 加载模块，或按 Q 退出。";
                        else if (_battle.Finished) _message = "按 N 重新开局，或按 R 重试本波。";
                        else if (_battle.WonWave)
                        {
                            if (key is '1' or '2')
                            {
                                _battle.Advance(sharpen: key == '1');
                                StartWave(key == '1' ? "剑刃已强化，攻击力 +8。" : "已在营火旁休整。");
                            }
                            else _message = "按 1 磨剑或按 2 休整，进入下一波。";
                        }
                        else _message = _battle.Act(key);
                        break;
                }
            }
        }
        finally
        {
            Close();
            Console.WriteLine($"已退出  |  活跃资产 {_assets.ActiveAssetCount}  事件订阅 {_events.SubscriptionCount}");
        }
    }

    private void Reload(string message)
    {
        Close();
        StartWave(message);
    }

    private void StartWave(string message)
    {
        var error = TryStartWave();
        if (error is not null) Close();
        _message = error ?? message;
    }

    // 返回错误文本，先退出含有模块异常的栈帧，再执行卸载和 GC 检查。
    [MethodImpl(MethodImplOptions.NoInlining)]
    private string? TryStartWave()
    {
        try
        {
            if (_loader is null)
            {
                _loader = new ModuleLoader(moduleDir, _assets, _events, (_, _) => { });
                _enemy = _loader.Load("enemy");
                _ui = _loader.Load("ui");
            }
            var setup = PublishWave();
            _battle.Start(setup.Enemy ?? throw new InvalidDataException("enemy 没有提供本波敌人"));
            _banner = setup.Banner;
            return null;
        }
        catch (Exception ex)
        {
            return $"加载失败，请修正后按 R 重试。{ex.GetBaseException().Message}";
        }
    }

    private WaveSetup PublishWave()
    {
        var setup = new WaveSetup();
        _events.Publish(new WaveStartEvent(_battle.Wave) { Setup = setup });
        return setup;
    }

    private void ToggleUi()
    {
        if (_ui is not null)
        {
            CloseUi();
            _message = "ui 已回收，enemy 仍在运行。按 U 恢复波次横幅。";
            return;
        }

        var error = TryOpenUi();
        if (error is not null) CloseUi();
        _message = error ?? "ui 已重新加载，战斗进度保留。";
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private string? TryOpenUi()
    {
        try
        {
            _ui = _loader!.Load("ui");
            _banner = PublishWave().Banner;
            return null;
        }
        catch (Exception ex)
        {
            return $"ui 加载失败，按 U 重试。{ex.GetBaseException().Message}";
        }
    }

    private void CloseUi()
    {
        _banner = null;
        if (_ui is null) return;
        _ui.Dispose();
        Program.CheckCollected(_ui);
        _ui = null;
    }

    private void Close()
    {
        try { CloseUi(); }
        finally
        {
            if (_enemy is not null)
            {
                _enemy.Dispose();
                Program.CheckCollected(_enemy);
                _enemy = null;
            }
            _loader = null;
        }
        if (_assets.ActiveAssetCount != 0 || _events.SubscriptionCount != 0)
            throw new InvalidOperationException("全部卸载后仍有资产或事件订阅");
    }
}
