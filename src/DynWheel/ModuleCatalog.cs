using System.Text.Json;

namespace DynWheel;

internal sealed record ModuleSpec(string Id, string AssemblyPath, string EntryType,
    string[] Dependencies, HashSet<string> Assets);

internal static class ModuleCatalog
{
    private sealed record Manifest(string Id, string AssemblyPath, string EntryType,
        string[] Dependencies, string[] Assets);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    internal static Dictionary<string, ModuleSpec> Read(string root, string assemblyDirectory)
    {
        var modules = new Dictionary<string, ModuleSpec>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(root, "*.module.json").Order(StringComparer.Ordinal))
        {
            Manifest? m;
            try { m = JsonSerializer.Deserialize<Manifest>(File.ReadAllBytes(file), Json); }
            catch (JsonException error) { throw new InvalidDataException($"描述符格式错误 {file}", error); }

            if (m is null || string.IsNullOrWhiteSpace(m.Id) || string.IsNullOrWhiteSpace(m.EntryType)
                || !Relative(m.AssemblyPath) || !m.AssemblyPath.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)
                || m.Assets is null || m.Assets.Any(a => !Relative(a))
                || m.Dependencies is null || m.Dependencies.Any(string.IsNullOrWhiteSpace)
                || m.Dependencies.Distinct(StringComparer.Ordinal).Count() != m.Dependencies.Length)
                throw new InvalidDataException($"模块描述符字段无效 {file}");

            var spec = new ModuleSpec(m.Id, Path.Combine(assemblyDirectory, m.AssemblyPath), m.EntryType,
                m.Dependencies, new HashSet<string>(m.Assets, StringComparer.Ordinal));
            if (spec.Assets.Count != m.Assets.Length || !modules.TryAdd(m.Id, spec))
                throw new InvalidDataException($"重复的模块 ID 或资产声明 {file}");
        }

        // Check the graph before any plugin constructor or OnLoad can run.
        var complete = new HashSet<string>();
        var path = new List<string>();
        void Visit(string id)
        {
            if (complete.Contains(id)) return;
            if (!modules.TryGetValue(id, out var spec))
                throw new InvalidDataException($"找不到依赖 {string.Join(" -> ", path)} -> {id}");
            if (path.Contains(id))
                throw new InvalidDataException($"循环依赖 {string.Join(" -> ", path)} -> {id}");
            path.Add(id);
            foreach (string dependency in spec.Dependencies) Visit(dependency);
            path.RemoveAt(path.Count - 1);
            complete.Add(id);
        }
        foreach (string id in modules.Keys) Visit(id);
        return modules;
    }

    // Logical addresses use '/' on all platforms. The module directory contains trusted local code.
    private static bool Relative(string value) =>
        !string.IsNullOrWhiteSpace(value) && !Path.IsPathRooted(value)
        && value.IndexOfAny([':', '\\', '\0']) < 0
        && value.Split('/').All(part => part.Length > 0 && part is not ("." or "..") && part == part.Trim());
}
