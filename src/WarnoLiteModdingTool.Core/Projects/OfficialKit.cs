using System.Text.RegularExpressions;
using System.Security.Cryptography;

namespace WarnoLiteModdingTool.Core.Projects;

internal static class OfficialKit
{
    public static string? Python(string? mods, string bat)
    {
        if (mods is null) return null;
        var embedded = Path.Combine(mods, "Utils", "Python", "python.exe");
        var shell = File.Exists(bat) ? File.ReadAllText(bat) : "";
        var command = Regex.Match(shell, @"(?im)^\s*@?(python3|python)(?:\.exe)?\s+");
        if (!command.Success) return embedded;
        foreach (var name in new[] { command.Groups[1].Value, "python" }.Distinct())
        foreach (var item in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator))
        {
            var dir = item.Trim().Trim('"');
            if (!Path.IsPathFullyQualified(dir) || dir.EndsWith(@"\Microsoft\WindowsApps", StringComparison.OrdinalIgnoreCase)) continue;
            var file = new FileInfo(Path.Combine(dir,name+".exe"));
            if (file.Exists && file.Length > 0 && (name.Equals(command.Groups[1].Value, StringComparison.OrdinalIgnoreCase) || StandardGeneration(bat)))
                return file.FullName;
        }
        return null;
    }

    // Match the complete wrapper. Custom BATs keep their own invocation and arguments.
    public static bool StandardGeneration(string bat)
    {
        if (!Path.GetFileName(bat).Equals("GenerateMod.bat",StringComparison.OrdinalIgnoreCase) || !File.Exists(bat)) return false;
        var lines = File.ReadAllLines(bat).Select(l => l.Trim()).Where(l => l.Length > 0);
        return lines.SequenceEqual(new[] { "@echo off", "set GAME_NAME=WARNO", "for %%* in (.) do set CurrDirName=%%~nx*",
            "python3 ..\\Utils\\Scripts\\GenerateMod.py \"%GAME_NAME%\" \"%CurrDirName%\"", "PAUSE" }, StringComparer.OrdinalIgnoreCase);
    }

    public static string? GenerationError(string root)
    {
        if (!StandardGeneration(Path.Combine(root, "GenerateMod.bat"))) return null;
        var mods = Directory.GetParent(root)!.FullName;
        var kit = Path.Combine(mods, "ModData", "base.zip");
        var basis = Path.Combine(root, "base.zip");
        if (!File.Exists(kit) || !File.Exists(basis)) return "缺少基础包 / Missing base.zip";
        using var a = File.OpenRead(basis); using var b = File.OpenRead(kit);
        if (a.Length != b.Length || !SHA256.HashData(a).SequenceEqual(SHA256.HashData(b)))
            return "Mod 与官方模板版本不同，仍可编辑 / Template mismatch, editing remains available";
        foreach (var script in new[] { "CopyModGenData.py", "utils.py" })
            if (!File.Exists(Path.Combine(mods, "Utils", "Scripts", script))) return "缺少 / Missing " + script;
        return null;
    }
}
