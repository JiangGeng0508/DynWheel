namespace Host.Contracts;

public sealed class ModuleDescriptor
{
    public required string Id;
    public required string AssemblyPath;
    public required string EntryType;
    public required string[] Dependencies;
    public required string[] Assets;
}
