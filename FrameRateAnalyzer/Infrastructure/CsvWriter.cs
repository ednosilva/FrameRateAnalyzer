using System.Text;

namespace FrameRateAnalyzer.Infrastructure;

/// <summary>
/// Monta texto CSV (RFC 4180) com o delimitador escolhido. O site usa ";", que o Excel em português abre
/// direto em colunas, já que lá a vírgula é o separador decimal.
/// </summary>
public static class CsvWriter
{
    public static string Write(IEnumerable<IReadOnlyList<string>> rows, string delimiter)
    {
        ArgumentNullException.ThrowIfNull(rows, nameof(rows));
        ArgumentException.ThrowIfNullOrEmpty(delimiter, nameof(delimiter));

        var builder = new StringBuilder();

        foreach (IReadOnlyList<string> row in rows)
        {
            builder.AppendJoin(delimiter, row.Select(field => Escape(field, delimiter)));
            builder.Append("\r\n");
        }

        return builder.ToString();
    }

    /// <summary>
    /// Põe o campo entre aspas, dobrando as aspas internas, se ele tiver o delimitador, aspas ou quebra de linha.
    /// </summary>
    public static string Escape(string? field, string delimiter)
    {
        field ??= string.Empty;

        bool needsQuotes = field.Contains(delimiter, StringComparison.Ordinal) ||
            field.IndexOfAny(['"', '\r', '\n']) >= 0;

        return needsQuotes ? $"\"{field.Replace("\"", "\"\"")}\"" : field;
    }
}
