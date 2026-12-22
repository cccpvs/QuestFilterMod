using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Web;
using Range = SemanticVersioning.Range;
using Version = SemanticVersioning.Version;

namespace QuestFilterMod;

public class MyModMetadata : IModMetadata, IModBlazorMetadata
{
    public const string VersionString = "1.0.7";
    public const string AssemblyVersionString = "1.0.7.0";
    public const string SptVersionString = "~4.1.7";
    public const string CopyrightString = "Copyright MIT © 2026 by cccpvs";
    public string ModGuid { get; init; } = "com.cccpvs.QuestFilterMod";
    public string Name { get; init; } = "QuestFilterMod";
    public string Author { get; init; } = "cccpvs";
    public List<string> Contributors { get; init; } = null;
    public Version Version { get; init; } = new Version(VersionString);
    public Range SptVersion { get; init; } = new Range(SptVersionString);
    public bool HasPrepatcher { get; init; } = false;
    public List<string> Incompatibilities { get; init; } = null;
    public Dictionary<string, Range> ModDependencies { get; init; } = null;
    public string Url { get; init; } = null;
    public string License { get; init; } = "MIT";
    public string WWWRootUrl { get; init; }
    public string HomePage { get; init; } = "/questfiltermod";
    public string HomePageDescription { get; init; } = "Configure QuestFilterMod";
}