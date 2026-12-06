using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Xml;
using HR.DAL;
using HR.Entities;
using HR.Helpers;


using AppContext = HR.Helpers.AppContext;
namespace HR.BLL
{
    /// <summary>
    /// Excel/delimited-file fingerprint import (Phase 5). The feature is
    /// disabled by default (setting Fp.ExcelImportEnabled = NO) and every
    /// entry point re-checks both the feature flag and the Fingerprint.Import
    /// permission inside the business layer. No file format is assumed: the
    /// caller maps columns explicitly (header-assisted guess is only a
    /// default), stamps accept several text shapes plus Excel serial numbers,
    /// and every stored row keeps its source file name in FingerprintLogs.
    /// Re-importing the same file never duplicates rows: the UQ_Log key
    /// domain prefilter plus the unique constraint guarantee idempotence.
    /// Supported containers: delimited text (.csv/.txt) and SpreadsheetML
    /// 2003 XML (.xml). Binary .xls/.xlsx containers require external
    /// libraries that the project deliberately does not use.
    /// </summary>
    public static class FingerprintImportBLL
    {
        /// <summary>All rows get one of these verdicts; the grid colors on them.</summary>
        public const string StatusNew = "New";
        public const string StatusDuplicate = "Duplicate";
        public const string StatusFileDuplicate = "FileDuplicate";
        public const string StatusUnmapped = "Unmapped";
        public const string StatusInvalid = "Invalid";

        /// <summary>Guard rail (rule 27): one import batch never exceeds this row count.</summary>
        public const int MaxImportRows = 20000;

        /// <summary>The feature flag lives in AppSettings; toggling it is audit-logged by SettingsBLL.Save.</summary>
        public static bool IsFeatureEnabled()
        {
            return SettingsBLL.GetBool("Fp.ExcelImportEnabled", false);
        }

        /// <summary>
        /// Column labels for the mapping combos: header row text when a header
        /// row is detected, otherwise generic "عمود N" labels.
        /// </summary>
        public static List<string> GetFileColumns(string filePath, out bool hasHeaderRow)
        {
            List<List<string>> rows = ReadTable(filePath, 2);
            hasHeaderRow = rows.Count > 0 && LooksLikeHeader(rows[0]);
            int columnCount = 0;
            foreach (List<string> row in rows)
            {
                if (row.Count > columnCount)
                {
                    columnCount = row.Count;
                }
            }
            List<string> labels = new List<string>();
            for (int index = 0; index < columnCount; index++)
            {
                string label = hasHeaderRow && index < rows[0].Count ? rows[0][index] : null;
                labels.Add(string.IsNullOrEmpty(label) ? "عمود " + (index + 1) : label.Trim());
            }
            return labels;
        }

        /// <summary>
        /// Infers a starting column mapping from the header row (or from the
        /// column count when the file has no header). Never trusted alone —
        /// the preview shows the parsed verdict of every row before commit.
        /// </summary>
        public static ImportColumnMap GuessMap(string filePath)
        {
            bool hasHeaderRow;
            List<string> labels = GetFileColumns(filePath, out hasHeaderRow);
            ImportColumnMap map = new ImportColumnMap();
            map.HasHeaderRow = hasHeaderRow;
            map.EmployeeColumn = -1;
            map.DateTimeColumn = -1;
            map.DateColumn = -1;
            map.TimeColumn = -1;
            map.DirectionColumn = -1;
            for (int index = 0; index < labels.Count; index++)
            {
                string label = labels[index].ToLowerInvariant();
                if (map.DateTimeColumn < 0 && ContainsAny(label, "datetime", "تاريخ ووقت", "التاريخ والوقت", "تاريخ الوقت"))
                {
                    map.DateTimeColumn = index;
                    continue;
                }
                if (map.DateColumn < 0 && ContainsAny(label, "تاريخ", "date"))
                {
                    map.DateColumn = index;
                    continue;
                }
                if (map.TimeColumn < 0 && ContainsAny(label, "وقت", "ساعة", "time"))
                {
                    map.TimeColumn = index;
                    continue;
                }
                if (map.DirectionColumn < 0 && ContainsAny(label, "اتجاه", "دخول", "خروج", "نوع", "in/out", "inout", "dir", "flag"))
                {
                    map.DirectionColumn = index;
                    continue;
                }
                if (map.EmployeeColumn < 0 && ContainsAny(label, "موظف", "رقم", "كود", "emp", "code", "user"))
                {
                    map.EmployeeColumn = index;
                }
            }
            if (map.EmployeeColumn < 0)
            {
                map.EmployeeColumn = 0;
            }
            if (map.DateTimeColumn < 0 && map.DateColumn < 0)
            {
                if (labels.Count >= 3)
                {
                    map.DateColumn = 1;
                    map.TimeColumn = 2;
                }
                else if (labels.Count >= 2)
                {
                    map.DateTimeColumn = 1;
                }
            }
            return map;
        }

        /// <summary>
        /// Parses and classifies every row without writing anything: the
        /// preview the user confirms before commit.
        /// </summary>
        public static ImportPreviewResult Preview(string filePath, ImportColumnMap map)
        {
            AppContext.RequirePermission("Fingerprint.Import");
            RequireFeature();
            ValidateMap(map);
            return Analyze(filePath, map);
        }

        /// <summary>
        /// Re-parses the file (never trusts UI state), then inserts only the
        /// New rows with DeviceId NULL and SourceFile set. Idempotent: the
        /// same file committed twice inserts zero rows the second time.
        /// </summary>
        public static ImportCommitResult Commit(string filePath, ImportColumnMap map)
        {
            AppContext.RequirePermission("Fingerprint.Import");
            RequireFeature();
            ValidateMap(map);
            ImportPreviewResult analysis = Analyze(filePath, map);
            string fileName = Path.GetFileName(filePath);
            List<FingerprintLog> fresh = new List<FingerprintLog>();
            foreach (FingerprintImportRow row in analysis.Rows)
            {
                if (row.Status != StatusNew)
                {
                    continue;
                }
                FingerprintLog entry = new FingerprintLog();
                entry.DeviceId = null;
                entry.EmployeeId = row.EmployeeId;
                entry.EmpDevCode = row.RawEmployee;
                entry.LogTime = row.LogTime;
                entry.InOutFlag = row.InOutFlag;
                entry.SourceFile = fileName;
                fresh.Add(entry);
            }
            DateTime? minLogTime = null;
            DateTime? maxLogTime = null;
            foreach (FingerprintLog entry in fresh)
            {
                if (entry.LogTime != null)
                {
                    minLogTime = minLogTime == null || entry.LogTime.Value < minLogTime.Value ? entry.LogTime : minLogTime;
                    maxLogTime = maxLogTime == null || entry.LogTime.Value > maxLogTime.Value ? entry.LogTime : maxLogTime;
                }
            }
            if (minLogTime != null)
            {
                MonthLockBLL.EnforceOpen(minLogTime.Value, maxLogTime.Value);
            }
            ImportCommitResult result = new ImportCommitResult();
            result.Inserted = FingerprintDAL.InsertImportedLogs(fresh);
            result.Duplicates = analysis.DuplicateCount + analysis.FileDuplicateCount;
            result.Unmapped = analysis.UnmappedCount;
            result.Invalid = analysis.InvalidCount;
            AuditBLL.Log("Fingerprint.ExcelImport", "FingerprintLogs", null, null,
                "File=" + fileName +
                ", Rows=" + analysis.TotalRows +
                ", Inserted=" + result.Inserted +
                ", Duplicates=" + result.Duplicates +
                ", Unmapped=" + result.Unmapped +
                ", Invalid=" + result.Invalid);
            return result;
        }

        // ------------------------------------------------------------------
        // Analysis pipeline
        // ------------------------------------------------------------------

        private static void RequireFeature()
        {
            if (!IsFeatureEnabled())
            {
                throw new BusinessException(
                    "استيراد البصمات من Excel معطَّل. لا يمكن تفعيله إلا من شاشة الإعدادات " +
                    "(المفتاح Fp.ExcelImportEnabled) بواسطة مسؤول النظام، ويُسجَّل كل تغيير في سجل العمليات.");
            }
        }

        private static void ValidateMap(ImportColumnMap map)
        {
            if (map == null)
            {
                throw new BusinessException("خريطة الأعمدة غير محددة.");
            }
            if (map.EmployeeColumn < 0)
            {
                throw new BusinessException("يجب تحديد عمود رقم الموظف.");
            }
            if (map.DateTimeColumn < 0 && (map.DateColumn < 0 || map.TimeColumn < 0))
            {
                throw new BusinessException("يجب تحديد عمود التاريخ والوقت معًا، أو عمود تاريخ وعمود وقت منفصلين.");
            }
        }

        private static ImportPreviewResult Analyze(string filePath, ImportColumnMap map)
        {
            if (!File.Exists(filePath))
            {
                throw new BusinessException("الملف غير موجود: " + filePath);
            }
            List<List<string>> table = ReadTable(filePath, MaxImportRows + (map.HasHeaderRow ? 1 : 0) + 1);
            if (table.Count == 0)
            {
                throw new BusinessException("الملف فارغ أو لا يحتوي على صفوف قابلة للقراءة.");
            }
            int columnCount = 0;
            foreach (List<string> row in table)
            {
                if (row.Count > columnCount)
                {
                    columnCount = row.Count;
                }
            }
            if (map.EmployeeColumn >= columnCount ||
                (map.DateTimeColumn >= columnCount) ||
                (map.DateColumn >= columnCount && map.TimeColumn >= columnCount))
            {
                throw new BusinessException("خريطة الأعمدة لا تطابق الملف (الملف يحتوي " + columnCount + " عمودًا). أعد التحليل بعد تعديل الأعمدة.");
            }
            if (map.HasHeaderRow)
            {
                table.RemoveAt(0);
            }
            if (table.Count == 0)
            {
                throw new BusinessException("الملف لا يحتوي على صفوف بيانات.");
            }
            if (table.Count > MaxImportRows)
            {
                throw new BusinessException("عدد صفوف الملف (" + table.Count + ") يتجاوز الحد الأقصى " + MaxImportRows + " صف. قسّم الملف إلى دفعات أصغر.");
            }

            Dictionary<string, Employee> byEnroll = EmployeeEnrollIndex();
            Dictionary<string, Employee> byCode = EmployeeCodeIndex();

            ImportPreviewResult result = new ImportPreviewResult();
            result.FileName = Path.GetFileName(filePath);
            result.Rows = new List<FingerprintImportRow>();

            // Pass 1 — parse and resolve every row (no database access yet).
            List<DateTime> stampTimes = new List<DateTime>();
            for (int rowIndex = 0; rowIndex < table.Count; rowIndex++)
            {
                List<string> cells = table[rowIndex];
                FingerprintImportRow row = new FingerprintImportRow();
                row.LineNumber = rowIndex + (map.HasHeaderRow ? 2 : 1);
                row.RawEmployee = CellAt(cells, map.EmployeeColumn);
                row.RawDirection = map.DirectionColumn >= 0 ? CellAt(cells, map.DirectionColumn) : null;
                if (map.DateTimeColumn >= 0)
                {
                    row.RawStamp = CellAt(cells, map.DateTimeColumn);
                }
                else
                {
                    string dateText = CellAt(cells, map.DateColumn);
                    string timeText = CellAt(cells, map.TimeColumn);
                    row.RawStamp = timeText == null || timeText.Trim().Length == 0 ? dateText : dateText + " " + timeText;
                }

                row.EmployeeId = ResolveEmployee(row.RawEmployee, byEnroll, byCode);
                if (row.EmployeeId != null)
                {
                    Employee employee = byEnroll.ContainsKey(NormalizeKey(row.RawEmployee))
                        ? byEnroll[NormalizeKey(row.RawEmployee)]
                        : byCode[NormalizeKey(row.RawEmployee)];
                    row.EmployeeCode = employee.EmployeeCode;
                    row.EmployeeName = employee.FullNameAr;
                }
                row.LogTime = ParseStamp(row.RawStamp);
                row.InOutFlag = ParseDirection(row.RawDirection);
                result.TotalRows++;
                if (row.LogTime != null)
                {
                    stampTimes.Add(row.LogTime.Value);
                }

                if (row.LogTime == null)
                {
                    row.Status = StatusInvalid;
                    row.Error = "تعذّر قراءة التاريخ/الوقت من: " + row.RawStamp;
                    result.InvalidCount++;
                    result.Rows.Add(row);
                    continue;
                }
                if (row.LogTime.Value.Year < 2000 || row.LogTime.Value.Year > 2100)
                {
                    row.Status = StatusInvalid;
                    row.Error = "التاريخ خارج النطاق المعقول: " + row.LogTime.Value.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
                    result.InvalidCount++;
                    result.Rows.Add(row);
                    continue;
                }
                if (row.EmployeeId == null)
                {
                    row.Status = StatusUnmapped;
                    row.Error = "لا يوجد موظف بالرقم '" + row.RawEmployee + "'";
                    result.UnmappedCount++;
                    result.Rows.Add(row);
                    continue;
                }
                result.Rows.Add(row);
            }
            if (stampTimes.Count == 0)
            {
                return result;
            }

            // Pass 2 — classify against the database over the file's full
            // stamp range (one keys window, whatever the file span) and
            // against earlier rows of the same file.
            DateTime minTime = stampTimes[0];
            DateTime maxTime = stampTimes[0];
            foreach (DateTime stampTime in stampTimes)
            {
                if (stampTime < minTime) minTime = stampTime;
                if (stampTime > maxTime) maxTime = stampTime;
            }
            result.MinTime = minTime;
            result.MaxTime = maxTime;
            HashSet<string> databaseKeys = FingerprintDAL.LoadExistingKeys(minTime, maxTime);
            HashSet<string> fileKeys = new HashSet<string>(StringComparer.Ordinal);
            foreach (FingerprintImportRow row in result.Rows)
            {
                if (row.Status != null || row.EmployeeId == null || row.LogTime == null)
                {
                    continue;
                }
                string key = FingerprintDAL.BuildKey(row.EmployeeId, row.RawEmployee, row.LogTime.Value, row.InOutFlag);
                if (fileKeys.Contains(key))
                {
                    row.Status = StatusFileDuplicate;
                    row.Error = "سجل مكرر داخل الملف نفسه";
                    result.FileDuplicateCount++;
                    continue;
                }
                fileKeys.Add(key);
                if (databaseKeys.Contains(key))
                {
                    row.Status = StatusDuplicate;
                    row.Error = "موجود مسبقًا في قاعدة البيانات";
                    result.DuplicateCount++;
                    continue;
                }
                row.Status = StatusNew;
                result.NewCount++;
            }
            return result;
        }

        private static int? ResolveEmployee(string rawEmployee,
            Dictionary<string, Employee> byEnroll, Dictionary<string, Employee> byCode)
        {
            string key = NormalizeKey(rawEmployee);
            if (key.Length == 0)
            {
                return null;
            }
            if (byEnroll.ContainsKey(key))
            {
                return byEnroll[key].EmployeeId;
            }
            if (byCode.ContainsKey(key))
            {
                return byCode[key].EmployeeId;
            }
            return null;
        }

        /// <summary>Enroll-code index over all employees (archived included), matching the device flow.</summary>
        private static Dictionary<string, Employee> EmployeeEnrollIndex()
        {
            Dictionary<string, Employee> index = new Dictionary<string, Employee>(StringComparer.Ordinal);
            foreach (Employee employee in SearchAllEmployees())
            {
                if (!string.IsNullOrEmpty(employee.DeviceEnrollNumber))
                {
                    index[NormalizeKey(employee.DeviceEnrollNumber)] = employee;
                }
            }
            return index;
        }

        private static Dictionary<string, Employee> EmployeeCodeIndex()
        {
            Dictionary<string, Employee> index = new Dictionary<string, Employee>(StringComparer.Ordinal);
            foreach (Employee employee in SearchAllEmployees())
            {
                if (!string.IsNullOrEmpty(employee.EmployeeCode) && !index.ContainsKey(NormalizeKey(employee.EmployeeCode)))
                {
                    index[NormalizeKey(employee.EmployeeCode)] = employee;
                }
            }
            return index;
        }

        private static List<Employee> SearchAllEmployees()
        {
            EmployeeSearchFilter filter = new EmployeeSearchFilter();
            filter.IncludeArchived = true;
            filter.PageSize = 10000;
            return EmployeeBLL.Search(filter);
        }

        private static string NormalizeKey(string text)
        {
            return (TextNormalizer.NormalizeDigits(text) ?? string.Empty).Trim();
        }

        // ------------------------------------------------------------------
        // Value parsing
        // ------------------------------------------------------------------

        /// <summary>
        /// Accepts text stamps (several shapes, ISO "T" included) and Excel
        /// serial numbers (integer part >= 20000 so plain ids never match).
        /// </summary>
        private static DateTime? ParseStamp(string rawStamp)
        {
            string text = (TextNormalizer.NormalizeDigits(rawStamp) ?? string.Empty).Trim();
            if (text.Length == 0)
            {
                return null;
            }
            string[] combinedFormats = new string[]
            {
                "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd HH:mm",
                "yyyy/MM/dd HH:mm:ss", "yyyy/MM/dd HH:mm",
                "dd-MM-yyyy HH:mm:ss", "dd-MM-yyyy HH:mm",
                "dd/MM/yyyy HH:mm:ss", "dd/MM/yyyy HH:mm",
                "MM/dd/yyyy HH:mm:ss", "MM/dd/yyyy HH:mm",
                "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-ddTHH:mm",
                "yyyy-MM-dd", "yyyy/MM/dd", "dd-MM-yyyy", "dd/MM/yyyy", "MM/dd/yyyy"
            };
            DateTime parsed;
            if (DateTime.TryParseExact(text, combinedFormats, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out parsed))
            {
                return parsed;
            }
            string[] timeFormats = new string[] { "HH:mm:ss", "HH:mm", "hh:mm tt", "hh:mm:ss tt" };
            if (DateTime.TryParseExact(text, timeFormats, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out parsed))
            {
                return parsed;
            }
            double serial;
            if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out serial) &&
                serial >= 20000d && serial < 80000d)
            {
                return new DateTime(1899, 12, 30).AddDays(serial);
            }
            return null;
        }

        /// <summary>0 = دخول، 1 = خروج؛ نص غير معروف أو فارغ يعني "بدون اتجاه" (null).</summary>
        private static int? ParseDirection(string rawDirection)
        {
            string text = (TextNormalizer.NormalizeDigits(rawDirection) ?? string.Empty).Trim().ToLowerInvariant();
            if (text.Length == 0)
            {
                return null;
            }
            if (text == "0" || text == "in" || text == "i" || text == "دخول" || text == "حضور")
            {
                return 0;
            }
            if (text == "1" || text == "out" || text == "o" || text == "خروج" || text == "انصراف")
            {
                return 1;
            }
            int flag;
            if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out flag))
            {
                return flag;
            }
            return null;
        }

        // ------------------------------------------------------------------
        // Table reading (delimited text + SpreadsheetML 2003)
        // ------------------------------------------------------------------

        private static List<List<string>> ReadTable(string filePath, int maxRows)
        {
            string extension = Path.GetExtension(filePath).ToLowerInvariant();
            if (extension == ".xml")
            {
                return ReadSpreadsheetMl(filePath, maxRows);
            }
            if (extension == ".csv" || extension == ".txt")
            {
                return ReadDelimited(filePath, maxRows);
            }
            throw new BusinessException(
                "صيغة الملف غير مدعومة. الصيغ المدعومة: ملفات نصية مفصولة (.csv/.txt) وملفات SpreadsheetML 2003 XML (.xml). " +
                "صيغ Excel الثنائية (.xls/.xlsx) تتطلب مكتبات خارجية لا يستخدمها النظام — صدّر من برنامج المصدر بصيغة CSV.");
        }

        private static List<List<string>> ReadDelimited(string filePath, int maxRows)
        {
            List<List<string>> rows = new List<List<string>>();
            using (StreamReader reader = new StreamReader(filePath, Encoding.UTF8, true))
            {
                string firstLine = ReadNonEmptyLine(reader);
                if (firstLine == null)
                {
                    return rows;
                }
                char delimiter = DetectDelimiter(firstLine);
                ParseDelimitedLine(firstLine, delimiter, rows);
                string line;
                while (rows.Count < maxRows && (line = reader.ReadLine()) != null)
                {
                    if (line.Trim().Length == 0)
                    {
                        continue;
                    }
                    ParseDelimitedLine(line, delimiter, rows);
                }
                string leftover;
                while ((leftover = reader.ReadLine()) != null)
                {
                    if (leftover.Trim().Length > 0)
                    {
                        throw new BusinessException("عدد صفوف الملف يتجاوز الحد الأقصى " + MaxImportRows + " صف. قسّم الملف إلى دفعات أصغر.");
                    }
                }
            }
            return rows;
        }

        private static string ReadNonEmptyLine(StreamReader reader)
        {
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                if (line.Trim().Length > 0)
                {
                    return line;
                }
            }
            return null;
        }

        private static char DetectDelimiter(string line)
        {
            int commas = 0;
            int semicolons = 0;
            int tabs = 0;
            bool inQuotes = false;
            foreach (char c in line)
            {
                if (c == '"')
                {
                    inQuotes = !inQuotes;
                }
                else if (!inQuotes)
                {
                    if (c == ',') commas++;
                    else if (c == ';') semicolons++;
                    else if (c == '\t') tabs++;
                }
            }
            if (tabs >= commas && tabs >= semicolons && tabs > 0) return '\t';
            if (semicolons > commas) return ';';
            return ',';
        }

        /// <summary>Single-line CSV split with double-quote escaping ("" = literal quote).</summary>
        private static void ParseDelimitedLine(string line, char delimiter, List<List<string>> rows)
        {
            List<string> cells = new List<string>();
            StringBuilder cell = new StringBuilder();
            bool inQuotes = false;
            for (int index = 0; index < line.Length; index++)
            {
                char c = line[index];
                if (inQuotes)
                {
                    if (c == '"')
                    {
                        if (index + 1 < line.Length && line[index + 1] == '"')
                        {
                            cell.Append('"');
                            index++;
                        }
                        else
                        {
                            inQuotes = false;
                        }
                    }
                    else
                    {
                        cell.Append(c);
                    }
                }
                else if (c == '"')
                {
                    inQuotes = true;
                }
                else if (c == delimiter)
                {
                    cells.Add(cell.ToString());
                    cell.Length = 0;
                }
                else
                {
                    cell.Append(c);
                }
            }
            cells.Add(cell.ToString());
            rows.Add(cells);
        }

        /// <summary>
        /// SpreadsheetML 2003 (Excel "XML Spreadsheet 2003") reader: walks
        /// Table/Row/Cell honoring ss:Index gaps; every cell value is the
        /// Data element text (numbers included — serials handled by ParseStamp).
        /// </summary>
        private static List<List<string>> ReadSpreadsheetMl(string filePath, int maxRows)
        {
            List<List<string>> rows = new List<List<string>>();
            XmlDocument document = new XmlDocument();
            try
            {
                document.Load(filePath);
            }
            catch (XmlException problem)
            {
                throw new BusinessException("ملف XML غير صالح: " + problem.Message);
            }
            XmlNamespaceManager namespaceManager = new XmlNamespaceManager(document.NameTable);
            namespaceManager.AddNamespace("ss", "urn:schemas-microsoft-com:office:spreadsheet");
            XmlNodeList rowNodes = document.SelectNodes(
                "//*[local-name()='Worksheet']/*[local-name()='Table']/*[local-name()='Row']", namespaceManager);
            if (rowNodes == null)
            {
                return rows;
            }
            foreach (XmlNode rowNode in rowNodes)
            {
                if (rows.Count >= maxRows)
                {
                    throw new BusinessException("عدد صفوف الملف يتجاوز الحد الأقصى " + MaxImportRows + " صف. قسّم الملف إلى دفعات أصغر.");
                }
                List<string> cells = new List<string>();
                int nextIndex = 0;
                foreach (XmlNode cellNode in rowNode.SelectNodes("*[local-name()='Cell']", namespaceManager))
                {
                    XmlAttribute indexAttribute = cellNode.Attributes["ss:Index"];
                    if (indexAttribute != null)
                    {
                        int cellIndex;
                        if (int.TryParse(TextNormalizer.NormalizeDigits(indexAttribute.Value), out cellIndex))
                        {
                            while (cells.Count < cellIndex - 1)
                            {
                                cells.Add(string.Empty);
                            }
                            nextIndex = cellIndex - 1;
                        }
                    }
                    XmlNode dataNode = cellNode.SelectSingleNode("*[local-name()='Data']", namespaceManager);
                    while (cells.Count < nextIndex)
                    {
                        cells.Add(string.Empty);
                    }
                    cells.Add(dataNode == null ? string.Empty : (dataNode.InnerText ?? string.Empty).Trim());
                    nextIndex++;
                }
                bool hasContent = false;
                foreach (string cell in cells)
                {
                    if (cell.Trim().Length > 0)
                    {
                        hasContent = true;
                        break;
                    }
                }
                if (hasContent)
                {
                    rows.Add(cells);
                }
            }
            return rows;
        }

        private static bool LooksLikeHeader(List<string> cells)
        {
            foreach (string cell in cells)
            {
                string label = (cell ?? string.Empty).Trim().ToLowerInvariant();
                if (label.Length == 0)
                {
                    continue;
                }
                if (ContainsAny(label, "تاريخ", "وقت", "موظف", "رقم", "كود", "date", "time", "code", "emp", "in", "out"))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool ContainsAny(string label, params string[] keywords)
        {
            foreach (string keyword in keywords)
            {
                if (label.Contains(keyword))
                {
                    return true;
                }
            }
            return false;
        }

        private static string CellAt(List<string> cells, int index)
        {
            return index >= 0 && index < cells.Count ? cells[index] : null;
        }
    }
}
