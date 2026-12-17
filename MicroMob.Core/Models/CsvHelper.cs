using System.Text;

namespace MicroMob.Core.Models;

public static class CsvHelper
{
    private const char Separator = ';';

    public static string BuildLine(params object?[] values)
    {
        return string.Join(Separator, values.Select(v => Escape(v?.ToString())));
    }

    public static byte[] ToUtf8Bytes(StringBuilder builder)
    {
        var preamble = Encoding.UTF8.GetPreamble();
        var content = Encoding.UTF8.GetBytes(builder.ToString());
        return [.. preamble, .. content];
    }

    private static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;

        if (value[0] is '=' or '+' or '-' or '@' or '\t' or '\r')
            value = $"'{value}";

        if (value.Contains(Separator) || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
            return $"\"{value.Replace("\"", "\"\"")}\"";

        return value;
    }
}
