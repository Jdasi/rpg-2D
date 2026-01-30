using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace RPG.Core.IO;

public class SingleFieldData
{
    private readonly Dictionary<string, string> _fields = [];

    public string this[string key]
    {
        get => _fields[key];
        set => _fields[key] = value;
    }

    public bool TryGetValue(string key, [NotNullWhen(returnValue: true)] out string? value)
    {
        return _fields.TryGetValue(key, out value);
    }

    public SingleFieldData() { }

    public SingleFieldData(string path)
    {
        if (File.Exists(path))
        {
            Parse(File.ReadLines(path));
        }
    }

    public void Save(string path)
    {
        StringBuilder builder = new();
        bool wroteAny = false;

        foreach (var elem in _fields)
        {
            if (wroteAny)
            {
                builder.Append('\n');
            }

            builder.Append(elem.Key);
            builder.Append('=');
            builder.Append(elem.Value);

            wroteAny = true;
        }

        File.WriteAllText(path, builder.ToString());
    }

    private void Parse(IEnumerable<string> lines)
    {
        foreach (var line in lines)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            string[] kvp = line.Split('=', StringSplitOptions.RemoveEmptyEntries);

            if (kvp == null
                || kvp.Length != 2)
            {
                continue;
            }

            _fields[kvp[0]] = kvp[1];
        }
    }
}
