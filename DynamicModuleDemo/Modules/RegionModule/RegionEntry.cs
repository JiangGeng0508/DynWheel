using System.Text.Json;
using DynWheel;
using Host.Contracts;

namespace RegionModule;

// 每个区域描述符独立实例化，各自拥有可卸载的 ALC 与资产作用域。
public sealed class RegionEntry : IGameModule
{
    public void OnLoad(IModuleContext ctx)
    {
        string id = ctx.ModuleId;
        var text = ctx.Assets.Load<string>($"explore/regions/{id}.json").Asset;
        var props = JsonSerializer.Deserialize<Prop[]>(text, JsonSerializerOptions.Web);
        if (props is not { Length: > 0 and <= 256 } || props.Any(p =>
                p is null || string.IsNullOrWhiteSpace(p.Kind) || !float.IsFinite(p.X) ||
                !float.IsFinite(p.Z) || !float.IsFinite(p.Yaw) || p.Scale is not (> 0 and <= 5) ||
                p.Radius is not (>= 0 and <= 4) || p.HalfDepth is not (>= 0 and <= 4) ||
                p.Height is not (>= 0 and <= 64)))
            throw new InvalidDataException($"区域 {id} 物件数据无效");

        ctx.Subscribe<RegionRequest>(e =>
        {
            if (e.Id == id) e.Props = props;
        });
    }

    public void OnUnload() { }
}
