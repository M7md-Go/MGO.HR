using System;
using System.Collections.Generic;

namespace HR.Entities
{
    /// <summary>
    /// Column mapping of an Excel/delimited fingerprint file. Indices are
    /// 0-based over the file columns; -1 means the column is not present.
    /// The stamp can arrive as one combined column (DateTimeColumn) or as a
    /// date column plus a time column; at least one of the two shapes is
    /// required (validated by the BLL).
    /// </summary>
    public class ImportColumnMap
    {
        public int EmployeeColumn { get; set; }

        public int DateTimeColumn { get; set; }

        public int DateColumn { get; set; }

        public int TimeColumn { get; set; }

        public int DirectionColumn { get; set; }

        public bool HasHeaderRow { get; set; }
    }

    /// <summary>One analyzed file row with its parsed values and verdict.</summary>
    public class FingerprintImportRow
    {
        public int LineNumber { get; set; }

        public string RawEmployee { get; set; }

        public string RawStamp { get; set; }

        public string RawDirection { get; set; }

        public int? EmployeeId { get; set; }

        public string EmployeeCode { get; set; }

        public string EmployeeName { get; set; }

        public DateTime? LogTime { get; set; }

        public int? InOutFlag { get; set; }

        public string Status { get; set; }

        public string Error { get; set; }
    }

    /// <summary>
    /// Result of analyzing (preview) or importing a file. Counters are
    /// mutually exclusive over Rows; MinTime/MaxTime span the analyzed stamps.
    /// </summary>
    public class ImportPreviewResult
    {
        public string FileName { get; set; }

        public List<FingerprintImportRow> Rows { get; set; }

        public int TotalRows { get; set; }

        public int NewCount { get; set; }

        public int DuplicateCount { get; set; }

        public int FileDuplicateCount { get; set; }

        public int UnmappedCount { get; set; }

        public int InvalidCount { get; set; }

        public DateTime? MinTime { get; set; }

        public DateTime? MaxTime { get; set; }
    }

    /// <summary>Outcome of committing an import (exact counters for the UI/audit).</summary>
    public class ImportCommitResult
    {
        public int Inserted { get; set; }

        public int Duplicates { get; set; }

        public int Unmapped { get; set; }

        public int Invalid { get; set; }
    }
}
