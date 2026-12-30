using DynWheel;
using Host.Contracts;

namespace UiModule;

public sealed class UiModuleEntry : IGameModule
{
    private IModuleContext _ctx = null!;

    public void OnLoad(IModuleContext ctx)
    {
        _ctx = ctx;
        var hud = ctx.Assets.Load<string>("ui/hud.txt");
        var format = ctx.Assets.Load<string>("ui/wave-format.txt");
        ctx.Subscribe<WaveStartEvent>(evt =>
        {
            var wave = string.Format(format.Asset.Trim(), evt.Wave);
            var banner = $"{hud.Asset.Trim()}，{wave}";
            if (evt.Setup is not null) evt.Setup.Banner = banner;
            _ctx.Log(banner);
        });
    }

    public void OnUnload() => _ctx.Log("OnUnload");
}
