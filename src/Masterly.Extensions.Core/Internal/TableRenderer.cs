using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;

namespace Masterly.Extensions.Core.Internal;

/// <summary>
/// Renders objects as a box-drawn text table (for consoles and logs) or a Markdown table.
/// Columns are the public readable properties; numeric columns are right-aligned.
/// Width is measured in UTF-16 characters, so wide (CJK) characters and emoji can misalign.
/// </summary>
internal static class TableRenderer
{
    private const string SingleValueColumn = "Value";

    public static string RenderBox<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] T>(IEnumerable<T> source)
    {
        TableData table = TableData.From(source);
        int[] widths = table.ColumnWidths();
        StringBuilder text = new StringBuilder();

        AppendBorder(text, widths, '┌', '┬', '┐');
        AppendBoxRow(text, table.Headers, widths, table.RightAligned, isHeader: true);
        AppendBorder(text, widths, '├', '┼', '┤');
        foreach (string[] row in table.Rows)
        {
            AppendBoxRow(text, row, widths, table.RightAligned, isHeader: false);
        }

        AppendBorder(text, widths, '└', '┴', '┘');
        return text.ToString().TrimEnd();
    }

    public static string RenderMarkdown<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] T>(IEnumerable<T> source)
    {
        TableData table = TableData.From(source);
        StringBuilder text = new StringBuilder();

        AppendMarkdownRow(text, table.Headers);
        text.Append('|');
        foreach (bool rightAligned in table.RightAligned)
        {
            text.Append(rightAligned ? " ---: |" : " --- |");
        }

        text.Append(Environment.NewLine);
        foreach (string[] row in table.Rows)
        {
            AppendMarkdownRow(text, row);
        }

        return text.ToString().TrimEnd();
    }

    private static void AppendBorder(StringBuilder text, int[] widths, char left, char middle, char right)
    {
        text.Append(left)
            .Append(string.Join(middle.ToString(), widths.Select(width => new string('─', width + 2))))
            .Append(right)
            .Append(Environment.NewLine);
    }

    private static void AppendBoxRow(StringBuilder text, string[] cells, int[] widths, bool[] rightAligned, bool isHeader)
    {
        text.Append('│');
        for (int i = 0; i < cells.Length; i++)
        {
            bool alignRight = rightAligned[i] && !isHeader;
            string cell = alignRight ? cells[i].PadLeft(widths[i]) : cells[i].PadRight(widths[i]);
            text.Append(' ').Append(cell).Append(" │");
        }

        text.Append(Environment.NewLine);
    }

    private static void AppendMarkdownRow(StringBuilder text, string[] cells)
    {
        text.Append('|');
        foreach (string cell in cells)
        {
            text.Append(' ').Append(cell.Replace("|", "\\|")).Append(" |");
        }

        text.Append(Environment.NewLine);
    }

    private sealed class TableData
    {
        private TableData(string[] headers, List<string[]> rows, bool[] rightAligned)
        {
            Headers = headers;
            Rows = rows;
            RightAligned = rightAligned;
        }

        public string[] Headers { get; }

        public List<string[]> Rows { get; }

        public bool[] RightAligned { get; }

        public static TableData From<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] T>(IEnumerable<T> source)
        {
            if (!typeof(T).IsComplex())
            {
                List<string[]> values = source.Select(item => new[] { FormatCell(item) }).ToList();
                return new TableData(new[] { SingleValueColumn }, values, new[] { IsNumericType(typeof(T)) });
            }

            PropertyInfo[] properties = typeof(T).GetProperties()
                .Where(property => property.CanRead && property.GetIndexParameters().Length == 0)
                .ToArray();

            List<string[]> rows = source
                .Select(item => properties.Select(property => FormatCell(property.GetValue(item))).ToArray())
                .ToList();

            return new TableData(
                properties.Select(property => property.Name).ToArray(),
                rows,
                properties.Select(property => IsNumericType(property.PropertyType)).ToArray());
        }

        public int[] ColumnWidths()
        {
            return Headers
                .Select((header, column) => Rows.Select(row => row[column].Length).DefaultIfEmpty(0).Max())
                .Select((width, column) => Math.Max(width, Headers[column].Length))
                .ToArray();
        }

        private static string FormatCell(object? value)
        {
            string text = Convert.ToString(value, CultureInfo.CurrentCulture) ?? string.Empty;
            return text.Replace("\r\n", " ").Replace('\n', ' ').Replace('\r', ' ');
        }

        private static bool IsNumericType(Type type)
        {
            Type underlying = Nullable.GetUnderlyingType(type) ?? type;
            return Type.GetTypeCode(underlying) is >= TypeCode.SByte and <= TypeCode.Decimal
                || NewerBclTypes.IsNumber(underlying);
        }
    }
}
