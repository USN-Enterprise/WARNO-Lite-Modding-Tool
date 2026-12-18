namespace WarnoLiteModdingTool.Core.Projects;
public sealed class RuleProjectModule : IProjectModule
{
    public string Key => "rules";
    public string DisplayName => "游戏规则";
    public ModuleCapability Probe(ModProjectLayout layout)
    {
        var paths = Rules.RuleCatalog.Locations.Where(d => Rules.RuleCatalog.All.Contains(d) || ModSources.Exists(Path.Combine(layout.RootPath, d.RelativePath))).Select(d => Path.Combine(layout.RootPath,d.RelativePath)).Distinct().ToArray();
        var found = paths.Where(ModSources.Exists).ToArray();
        var hasExperience = Directory.Exists(layout.GameDataPath) && ModSources.Ndf(layout.GameDataPath)
            .Any(p => { try { var text = ProjectReadScope.ReadAllText(p); return text.Contains("TExperienceLevelsPackDescriptor", StringComparison.Ordinal) || text.Contains("TGameplayTerrainsRegistration", StringComparison.Ordinal) || text.Contains("TGameplayDamageResistanceContainer", StringComparison.Ordinal) || text.Contains("TStairsDamageTypeEvolutionOverRangeDescriptor", StringComparison.Ordinal); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; } });
        return new(Key,DisplayName,found.Length == 0 && !hasExperience ? ModuleAvailability.Unavailable : found.Length == paths.Length ? ModuleAvailability.Available : ModuleAvailability.Limited,
            "编辑当前 Mod 的游戏规则",found,paths.Except(found).ToArray());
    }
}
