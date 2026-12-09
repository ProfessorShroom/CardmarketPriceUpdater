using System;
using System.Reflection;

namespace PlutoPrice_Updater.Core
{
    public static class AppVersion
    {
        public static string Current { get; } = Read();

        private static string Read()
        {
            var assembly = Assembly.GetEntryAssembly() ?? Assembly.GetExecutingAssembly();
            string? informational = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion?.Split('+')[0];
            return string.IsNullOrWhiteSpace(informational)
                ? assembly.GetName().Version?.ToString(4) ?? "0.0.0.0"
                : informational;
        }
    }

    internal static class SheetStamp
    {
        public const string Label = "Updated With";

        public static string Text => $"PlutoPrice Updater {AppVersion.Current}";

        public static void Remove(ISheet ws, CollectionReader.HeaderInfo header)
        {
            int lastCol = ws.LastCol;
            int lastRow = Math.Min(ws.LastRow, header.Row + 200);
            for (int r = 1; r <= lastRow; r++)
                for (int c = 1; c <= lastCol; c++)
                    if (ws.GetText(r, c).Trim().Equals(Label, StringComparison.OrdinalIgnoreCase))
                    {
                        ws.Clear(r, c);
                        ws.Clear(r + 1, c);
                    }
        }

        public static (int Row, int Col) Write(ISheet ws, CollectionReader.HeaderInfo header)
        {
            int lastCol = ws.LastCol;
            int lastRow = Math.Min(ws.LastRow, header.Row + 200);

            for (int r = 1; r <= lastRow; r++)
                for (int c = 1; c <= lastCol; c++)
                    if (ws.GetText(r, c).Trim().Equals(Label, StringComparison.OrdinalIgnoreCase))
                    {
                        ws.SetText(r + 1, c, Text);
                        return (r + 1, c);
                    }

            int summaryCol = -1;
            for (int c = 1; c <= lastCol; c++)
                if (ws.GetText(header.Row, c).Contains("remaining", StringComparison.OrdinalIgnoreCase))
                    summaryCol = c;

            if (summaryCol == -1)
            {
                int col = lastCol + 2;
                ws.SetText(header.Row, col, Label);
                ws.SetText(header.Row + 1, col, Text);
                return (header.Row + 1, col);
            }

            int last = header.Row;
            for (int r = header.Row + 1; r <= lastRow + 2; r++)
            {
                if (ws.GetText(r, summaryCol).Trim().Length > 0 || ws.HasFormula(r, summaryCol))
                    last = r;
                else if (r - last >= 2)
                    break;
            }

            int labelRow = last + 1, valueRow = last + 2;
            ws.CopyStyle(last - 1 > header.Row ? last - 1 : header.Row, summaryCol, labelRow, summaryCol);
            ws.CopyStyle(last > header.Row ? last : header.Row + 1, summaryCol, valueRow, summaryCol);
            ws.SetText(labelRow, summaryCol, Label);
            ws.SetText(valueRow, summaryCol, Text);
            return (valueRow, summaryCol);
        }
    }
}
