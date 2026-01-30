using System.Text;

namespace RPG.Core.IO;

public class MultiFieldData
{
    private readonly List<Dictionary<string, string>> _lines = [];

    /// <summary>
    /// Write to the current line.
    /// </summary>
    public string this[string key]
    {
        set
        {
            if (_lines.Count == 0)
            {
                NewLine();
            }

            _lines[_lines.Count - 1][key] = value;
        }
    }

    public IEnumerator<Dictionary<string, string>> GetEnumerator()
    {
        foreach (var line in _lines)
        {
            yield return line;
        }
    }

    public MultiFieldData() { }

    public MultiFieldData(string path)
    {
        if (File.Exists(path))
        {
            Parse(File.ReadLines(path));
        }
    }

    /// <summary>
    /// Adds a new field line for writing.
    /// </summary>
    public void NewLine()
    {
        _lines.Add([]);
    }

    public void Save(string path)
    {
        StringBuilder builder = new();

        foreach (var line in _lines)
        {
            bool wroteAny = false;

            foreach (var elem in line)
            {
                if (wroteAny)
                {
                    builder.Append(',');
                }

                builder.Append(elem.Key);
                builder.Append(':');
                builder.Append(elem.Value);

                wroteAny = true;
            }

            builder.Append('\n');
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

            string[] fields = line.Split(',', StringSplitOptions.RemoveEmptyEntries);

            if (fields == null
                || fields.Length == 0)
            {
                continue;
            }

            var dict = new Dictionary<string, string>();
            bool wroteAny = false;

            foreach (var field in fields)
            {
                var kvp = field.Split(':', StringSplitOptions.RemoveEmptyEntries);

                if (kvp == null
                    || kvp.Length != 2)
                {
                    continue;
                }

                dict[kvp[0]] = kvp[1];
                wroteAny = true;
            }

            if (wroteAny)
            {
                _lines.Add(dict);
            }
        }
    }
}
