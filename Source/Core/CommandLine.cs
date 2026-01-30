#if DEBUG
using Aleya.Platform;
using System.Diagnostics.CodeAnalysis;

namespace RPG.Core;

internal enum Args
{
    StartupApplicationState,
    StartupGameState,
    CombatScenario,
    StartupActors,
    AllSkills,
}

internal static class CommandLine
{
    private static readonly Dictionary<Args, string?>? _argData;

    static CommandLine()
    {
        const string fileName = "args.txt";

        if (!VirtualFileSystem.Instance.Exists(fileName))
        {
            return;
        }

        using var stream = VirtualFileSystem.Instance.Open(fileName);
        using var reader = new StreamReader(stream);

        var text = reader.ReadToEnd();
        var lines = text.Split('\n', StringSplitOptions.TrimEntries);

        foreach (var line in lines)
        {
            if (string.IsNullOrEmpty(line))
            {
                continue;
            }

            if (line[0] == '#'
                || line[0] != '-')
            {
                continue;
            }

            var split = line.Split('=', StringSplitOptions.RemoveEmptyEntries);

            if (!Enum.TryParse(split[0][1..], out Args id))
            {
                continue;
            }

            _argData ??= [];
            _argData.Add(id, split.Length == 2 ? split[1] : null);
        }
    }

    public static bool IsSet(Args id)
    {
        return _argData?.ContainsKey(id) ?? false;
    }

    public static bool TryGetValue(Args id, [NotNullWhen(returnValue: true)] out string? value)
    {
        if (_argData == null)
        {
            value = default;
            return false;
        }

        return _argData.TryGetValue(id, out value);
    }
}
#endif