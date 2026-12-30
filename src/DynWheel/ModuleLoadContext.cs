using System.Reflection;
using System.Runtime.Loader;

namespace DynWheel;

internal sealed class ModuleLoadContext(ModuleSpec spec, IReadOnlyDictionary<string, Assembly> shared)
    : AssemblyLoadContext(spec.Id, isCollectible: true)
{
    protected override Assembly? Load(AssemblyName name)
    {
        if (name.Name is not { } simple) return null;
        if (shared.TryGetValue(simple, out var assembly)) return assembly;
        if (simple is "System" or "netstandard" || simple.StartsWith("System.", StringComparison.Ordinal))
            return null;

        var path = Path.Combine(Path.GetDirectoryName(spec.AssemblyPath)!, simple + ".dll");
        if (!File.Exists(path)) return null;
        // Leave private dependencies replaceable on disk, just like the main plugin image.
        using var stream = File.OpenRead(path);
        return LoadFromStream(stream);
    }
}
