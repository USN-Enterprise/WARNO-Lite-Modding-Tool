using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace WarnoLiteModdingTool.Core.Transactions;

public sealed record OfficialCommandResult(
    string CommandPath,
    int ExitCode,
    string StandardOutput,
    string StandardError)
{
    public bool Succeeded => ExitCode == 0;

    public string CombinedOutput => string.Join(
        Environment.NewLine,
        new[] { StandardOutput.Trim(), StandardError.Trim() }.Where(item => item.Length > 0));
}

public sealed class OfficialCommandRunner
{
    public async Task<OfficialCommandResult> RunAsync(
        string projectRoot,
        string commandPath,
        string? simpleArgument = null,
        CancellationToken cancellationToken = default)
    {
        var root = Path.GetFullPath(projectRoot).TrimEnd(Path.DirectorySeparatorChar);
        using var projectGate = ProjectWriteGate.Enter(root);
        SourceWorkspace.SourceTransactions.EnsureRecovered(root);
        var fullPath = Path.GetFullPath(commandPath);
        if (!fullPath.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ||
            !File.Exists(fullPath) ||
            !string.Equals(Path.GetExtension(fullPath), ".bat", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("官方命令必须是目标 Mod 根目录内已探测到的 BAT。");
        }

        if (simpleArgument is not null && !Regex.IsMatch(simpleArgument, "^[A-Za-z0-9]+$"))
        {
            throw new InvalidOperationException("官方命令参数只能包含英文字母和数字。");
        }

        var commandInterpreter = Environment.GetEnvironmentVariable("ComSpec");
        if (string.IsNullOrWhiteSpace(commandInterpreter) || !File.Exists(commandInterpreter))
        {
            commandInterpreter = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "cmd.exe");
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = commandInterpreter,
            WorkingDirectory = root,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var consoleEncoding = Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.OEMCodePage);
        startInfo.StandardOutputEncoding = consoleEncoding;
        startInfo.StandardErrorEncoding = consoleEncoding;
        // cmd.exe consumes everything after /c as one native command line. ArgumentList would
        // escape the inner quotes with backslashes, which cmd treats as literal characters.
        startInfo.Arguments = simpleArgument is null
            ? $"/d /c call \"{fullPath}\""
            : $"/d /c call \"{fullPath}\" {simpleArgument}";

        var kit = OfficialKit.StandardGeneration(fullPath);
        if (kit)
        {
            if (OfficialKit.GenerationError(root) is {} issue) throw new InvalidOperationException(issue);
            ModSources.Open(root,true)?.VerifyExpandedCopy();
            var mods = Directory.GetParent(root)!.FullName;
            startInfo.FileName = OfficialKit.Python(mods, fullPath) ?? throw new InvalidOperationException("未找到 Python 3 / Python 3 not found");
            startInfo.Arguments = "";
            startInfo.ArgumentList.Add(Path.Combine(mods,"Utils","Scripts","GenerateMod.py"));
            startInfo.ArgumentList.Add("WARNO");
            startInfo.ArgumentList.Add(Path.GetFileName(root));
            startInfo.Environment["PYTHONIOENCODING"] = "utf-8";
            startInfo.StandardOutputEncoding = startInfo.StandardErrorEncoding = Encoding.UTF8;
        }
        using var process = new Process { StartInfo = startInfo };
        if (!process.Start())
        {
            throw new InvalidOperationException($"无法启动官方命令：{Path.GetFileName(fullPath)}");
        }
        if (kit)
        {
            // The official optional cleanup deletes author files. Explicitly keep them.
            try { await process.StandardInput.WriteLineAsync("n"); } catch (IOException) { }
        }
        process.StandardInput.Close();

        var outputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var errorTask = process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);
        var output = await outputTask; var error = await errorTask;
        if (kit && process.ExitCode == 0 && !output.Contains("Mod delivery files updated.", StringComparison.Ordinal))
            return new(fullPath, -1, output, error + "\n未确认生成文件同步完成 / Delivery not confirmed");
        return new(fullPath, process.ExitCode, output, error);
    }
}
