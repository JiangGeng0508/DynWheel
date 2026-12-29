using System.Reflection;
using System.Runtime.Loader;

namespace Host;

internal sealed class ModuleLoadContext(string name, string moduleDir)
    : AssemblyLoadContext(name, isCollectible: true)
{
    protected override Assembly? Load(AssemblyName name)
    {
        // 共享契约和系统类型的身份，即使模块目录中也有一份契约 DLL。
        if (name.Name is null or "Host.Contracts" || name.Name.StartsWith("System", StringComparison.Ordinal))
            return null;

        var path = Path.Combine(moduleDir, name.Name + ".dll");
        return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
    }
}
