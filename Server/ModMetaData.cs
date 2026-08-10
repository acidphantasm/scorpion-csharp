namespace Scorpion;

using SPTarkov.Server.Core.Models.Spt.Mod;

public record ModMetadata : IModMetadata
{
    public string ModGuid { get; init; } = "com.acidphantasm.scorpion";
    public string Name { get; init; } = "Scorpion";
    public string Author { get; init; } = "acidphantasm";
    public List<string>? Contributors { get; init; }
    public SemanticVersioning.Version Version { get; init; } = new("1.1.1");
    public SemanticVersioning.Range SptVersion { get; init; } = new("~4.1.0");
    public List<string>? Incompatibilities { get; init; }

    public Dictionary<string, SemanticVersioning.Range>? ModDependencies { get; init; } = new()
    {
        { "com.wtt.commonlib", new SemanticVersioning.Range("~3.0") }
    };
    public string? Url { get; init; } = "https://github.com/sp-tarkov/server-mod-examples";
    public bool HasPrepatcher { get; init; } = false;
    public string License { get; init; } = "MIT";
}
