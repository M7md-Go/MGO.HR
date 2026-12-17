using System;
using System.Text;
using HR.Entities;

namespace HR.Services
{
    /// <summary>
    /// CSV writer (M1, phase 3): exports a ReportData as a plain CSV file
    /// with a UTF-8 BOM so Excel opens Arabic correctly — the same encoding
    /// convention the monthly-schedule export used before the tool moved
    /// into the reports center. The output mirrors ExcelWriter's contract:
    /// header row, data rows, then the totals row when present.
    /// </summary>
    public static class CsvWriter
    {
        /// <summary>Writes the report to disk as CSV and returns the path.</summary>
        public static string Export(ReportData report, string filePath)
        {
            if (report == null)
            {
                throw new ArgumentNullException("report");
            }
            StringBuilder csv = new StringBuilder();
            for (int i = 0; i < report.Columns.Count; i++)
            {
                if (i > 0)
                {
                    csv.Append(",");
                }
                csv.Append(Field(report.Columns[i].Header));
            }
            csv.Append("\r\n");
            foreach (System.Collections.Generic.List<string> row in report.Rows)
            {
                AppendRow(csv, row);
            }
            if (report.TotalsRow != null)
            {
                AppendRow(csv, report.TotalsRow);
            }
            System.IO.File.WriteAllText(filePath, csv.ToString(), new UTF8Encoding(true));
            return filePath;
        }

        private static void AppendRow(StringBuilder csv, System.Collections.Generic.List<string> cells)
        {
            for (int i = 0; i < cells.Count; i++)
            {
                if (i > 0)
                {
                    csv.Append(",");
                }
                csv.Append(Field(cells[i]));
            }
            csv.Append("\r\n");
        }

        private static string Field(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return "";
            }
            if (value.IndexOf(",") >= 0 || value.IndexOf("\"") >= 0 || value.IndexOf("\n") >= 0)
            {
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            }
            return value;
        }
    }
}
