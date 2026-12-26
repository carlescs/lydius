using Lydius.Analyzers.Go.Syntax;

namespace Lydius.Rules.Go;

/// <summary>Programs started with <c>os/exec</c> and <c>syscall</c>.</summary>
internal static class Commands
{
    private static readonly HashSet<string> Shells = new(StringComparer.OrdinalIgnoreCase) { "sh", "bash", "zsh", "dash", "ksh", "ash", "cmd", "cmd.exe", "powershell", "powershell.exe", "pwsh" };

    /// <summary>The program and its arguments; empty for other calls.</summary>
    public static List<GoNode> Of(GoNode call) => G.Called(call) switch
    {
        "os/exec.Command" => [.. G.Args(call)],
        "os/exec.CommandContext" => [.. G.Args(call).Skip(1)],
        "syscall.Exec" when G.Args(call) is [{ } program, ..] => [program],
        _ => [],
    };

    /// <summary>The text that a shell runs: what follows <c>-c</c> in <c>sh -c text</c>. Null when the program is not a shell.</summary>
    public static GoNode? ShellText(List<GoNode> command)
    {
        if (command.Count < 3 || G.Text(command[0]) is not { } program || !Shells.Contains(program[(program.LastIndexOfAny(['/', '\\']) + 1)..]))
        {
            return null;
        }

        var option = command.FindIndex(a => G.Text(a) is { } text && (text.StartsWith('-') && text.EndsWith('c') || text.Equals("/c", StringComparison.OrdinalIgnoreCase) || text.Equals("-command", StringComparison.OrdinalIgnoreCase)));
        return option > 0 && option + 1 < command.Count ? command[option + 1] : null;
    }
}
