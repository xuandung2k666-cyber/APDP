using System.Text;

namespace StudentManagerment.Data;

internal static class CsvFile
{
    public static List<string[]> Read(string path)
    {
        var content = File.ReadAllText(path, Encoding.UTF8);
        var records = new List<string[]>();
        var fields = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;
        var afterQuote = false;

        for (var index = 0; index < content.Length; index++)
        {
            var character = content[index];
            if (inQuotes)
            {
                if (character != '"')
                {
                    field.Append(character);
                }
                else if (index + 1 < content.Length && content[index + 1] == '"')
                {
                    field.Append('"');
                    index++;
                }
                else
                {
                    inQuotes = false;
                    afterQuote = true;
                }

                continue;
            }

            if (afterQuote && character is not ',' and not '\r' and not '\n')
            {
                throw new InvalidDataException($"CSV file '{path}' contains unexpected characters after a quoted field.");
            }

            if (character == '"')
            {
                if (field.Length != 0 || afterQuote)
                {
                    throw new InvalidDataException($"CSV file '{path}' contains an unexpected quote.");
                }

                inQuotes = true;
            }
            else if (character == ',')
            {
                fields.Add(field.ToString());
                field.Clear();
                afterQuote = false;
            }
            else if (character is '\r' or '\n')
            {
                fields.Add(field.ToString());
                records.Add(fields.ToArray());
                fields.Clear();
                field.Clear();
                afterQuote = false;
                if (character == '\r' && index + 1 < content.Length && content[index + 1] == '\n')
                {
                    index++;
                }
            }
            else
            {
                field.Append(character);
            }
        }

        if (inQuotes)
        {
            throw new InvalidDataException($"CSV file '{path}' contains an unterminated quoted field.");
        }

        if (fields.Count > 0 || field.Length > 0 || afterQuote)
        {
            fields.Add(field.ToString());
            records.Add(fields.ToArray());
        }

        return records;
    }

    public static void Write(string path, IReadOnlyList<string> headers, IEnumerable<string[]> rows)
    {
        var content = new StringBuilder();
        AppendRecord(content, headers);
        foreach (var row in rows)
        {
            AppendRecord(content, row);
        }

        var temporaryPath = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            File.WriteAllText(temporaryPath, content.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            File.Move(temporaryPath, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

    private static void AppendRecord(StringBuilder output, IEnumerable<string> values)
    {
        var isFirst = true;
        foreach (var value in values)
        {
            if (!isFirst)
            {
                output.Append(',');
            }

            output.Append('"').Append(value.Replace("\"", "\"\"", StringComparison.Ordinal)).Append('"');
            isFirst = false;
        }

        output.Append("\r\n");
    }
}
