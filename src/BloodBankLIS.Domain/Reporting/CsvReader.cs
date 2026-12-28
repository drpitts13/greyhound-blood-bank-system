using System.Text;

namespace BloodBankLIS.Domain.Reporting;

/// <summary>Reads comma-separated text with quoted fields, quoted line breaks, and doubled quotes. Blank lines are skipped.</summary>
public static class CsvReader
{
    public static IReadOnlyList<IReadOnlyList<string>> Parse(string text)
    {
        var rows = new List<IReadOnlyList<string>>();
        var row = new List<string>();
        var field = new StringBuilder();
        var quoted = false;
        text = text.TrimStart('\uFEFF');

        void EndRow()
        {
            row.Add(field.ToString());
            field.Clear();
            if (row.Count > 1 || row[0].Trim().Length > 0) rows.Add(row);
            row = [];
        }

        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (quoted)
            {
                if (c != '"') field.Append(c);
                else if (i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
                else quoted = false;
            }
            else if (c == '"' && string.IsNullOrWhiteSpace(field.ToString())) { field.Clear(); quoted = true; }
            else if (c == ',') { row.Add(field.ToString()); field.Clear(); }
            else if (c == '\n') EndRow();
            else if (c != '\r') field.Append(c);
        }

        if (field.Length > 0 || row.Count > 0) EndRow();
        return rows;
    }
}
