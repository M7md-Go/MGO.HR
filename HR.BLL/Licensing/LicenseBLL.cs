using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using HR.Helpers;

using AppContext = HR.Helpers.AppContext;

namespace HR.BLL
{
    /// <summary>Status of the licence as evaluated against the embedded developer key.</summary>
    public enum LicenseStatus
    {
        /// <summary>A signed, machine-matching, unexpired licence was found.</summary>
        Valid,
        /// <summary>No signed licence (or an unusable one) - the built-in trial is running.</summary>
        Trial,
        /// <summary>A valid licence exists but today is past ExpiresAt.</summary>
        Expired,
        /// <summary>A valid licence exists but it is bound to another machine.</summary>
        WrongMachine,
        /// <summary>Licence text exists but the signature/format check failed (tampered or corrupt).</summary>
        Invalid,
        /// <summary>No licence file and no imported licence anywhere.</summary>
        Unlicensed
    }

    /// <summary>Parsed licence payload (fields exactly as signed by the developer).</summary>
    public class LicenseInfo
    {
        public string LicenseId;
        public string Licensee;
        public DateTime? IssuedAt;
        public DateTime? ExpiresAt;   // null = unlimited
        public string MachineCode;    // empty = any machine
        public string Notes;
    }

    /// <summary>Full evaluation result: status + parsed info + machine context.</summary>
    public class LicenseState
    {
        public LicenseStatus Status;
        public LicenseInfo Info;
        public int? DaysRemaining;    // negative = expired; null = unlimited
        public string MachineCode;
    }

    /// <summary>
    /// Professional time-based licensing: a licence FILE signed with the
    /// developer's RSA-2048 private key (SHA-256) is the single source of
    /// truth - a client can never forge, extend or edit one because only the
    /// embedded public key can verify signatures. A licence can bind to one
    /// machine (MachineCode) or float per company (empty MachineCode).
    /// Lookup order: licence.key next to the executable, then the
    /// Sec.LicenseData AppSettings row filled by the licence screen import.
    /// Enforcement: UserBLL.Login refuses every login, FrmMain closes the app
    /// at startup and from its 60-second timer, and the splash/About screens
    /// surface the status. Issuing and renewal are the developer's job via
    /// Tools/LicenseManager.ps1 (see Docs/LICENSING.md).
    /// </summary>
    public static class LicenseBLL
    {
        /// <summary>AppSettings key holding an imported licence (exact signed file text).</summary>
        public const string LicenseDataKey = "Sec.LicenseData";

        /// <summary>Built-in trial length in days. The trial starts automatically (lazily,
        /// on the first evaluation) when no valid licence exists, and every startup shows
        /// a non-blocking warning with the remaining days until it expires.</summary>
        public const int TrialDays = 15;

        // public so the standalone LicenseStudio developer tool builds files in
        // the exact same format this parser accepts - single source of truth for
        // the format (licence issuing lives ONLY in LicenseStudio, never in-app)
        public const string PayloadHeader = "ModernTime-License-V1";
        public const string FileBeginMarker = "-----BEGIN MODERNTIME LICENSE-----";
        public const string FileEndMarker = "-----END MODERNTIME LICENSE-----";
        public const string SignatureMarker = "-----BEGIN SIGNATURE-----";

        /// <summary>Machine code of THIS machine (SHA-256 of MachineGuid + name, XXXX-XXXX-XXXX-XXXX).</summary>
        public static string CurrentMachineCode()
        {
            string guid = ReadMachineGuid();
            string raw = (guid ?? "") + "|" + Environment.MachineName;
            using (SHA256Managed sha = new SHA256Managed())
            {
                return FormatMachineCode(sha.ComputeHash(Encoding.UTF8.GetBytes(raw)));
            }
        }

        /// <summary>Pure formatter: first 8 bytes of a hash as XXXX-XXXX-XXXX-XXXX (unit-tested).</summary>
        public static string FormatMachineCode(byte[] hash)
        {
            if (hash == null)
            {
                return "????-????-????-????";
            }
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < 8; i++)
            {
                if (i > 0 && i % 2 == 0)
                {
                    sb.Append('-');
                }
                sb.Append(hash[i].ToString("X2", CultureInfo.InvariantCulture));
            }
            return sb.ToString();
        }

        /// <summary>Evaluates every licence source and returns the best state (never throws).</summary>
        public static LicenseState Evaluate()
        {
            string machineCode = CurrentMachineCode();
            List<string> candidates = new List<string>();
            string fileText = ReadLicenceFileText();
            if (fileText != null)
            {
                candidates.Add(fileText);
            }
            string dbText = ReadStoredLicenceText();
            if (dbText != null)
            {
                candidates.Add(dbText);
            }

            LicenseState best = null;
            foreach (string text in candidates)
            {
                LicenseState state = EvaluateText(text, machineCode);
                if (best == null || (int)state.Status < (int)best.Status)
                {
                    best = state;
                }
            }
            if (best == null)
            {
                best = new LicenseState();
                best.Status = LicenseStatus.Unlicensed;
                best.MachineCode = machineCode;
            }
            if (best.Status != LicenseStatus.Valid)
            {
                // built-in trial: a real licence always wins (Trial ranks just under
                // Valid); when the trial is exhausted the underlying blocking state stays
                LicenseState trial = ComputeTrialState(machineCode);
                if (trial != null && (int)trial.Status < (int)best.Status)
                {
                    best = trial;
                }
            }
            return best;
        }

        public static bool IsValid()
        {
            return Evaluate().Status == LicenseStatus.Valid;
        }

        /// <summary>Arabic block reason when the licence does not allow running (null = allowed).</summary>
        public static string GetBlockReason()
        {
            LicenseState state = Evaluate();
            switch (state.Status)
            {
                case LicenseStatus.Valid:
                case LicenseStatus.Trial:
                    return null;
                case LicenseStatus.Expired:
                    return "انتهت صلاحية ترخيص النظام بتاريخ " + state.Info.ExpiresAt.Value.ToString("yyyy-MM-dd") +
                        ".\nيُرجى التواصل مع مطوّر النظام للتجديد.";
                case LicenseStatus.WrongMachine:
                    return "ملف الترخيص مرتبط بجهاز آخر (رمز هذا الجهاز: " + state.MachineCode + ").\n" +
                        "يُرجى التواصل مع مطوّر النظام لإصدار ترخيص لهذا الجهاز.";
                case LicenseStatus.Invalid:
                    return "ملف الترخيص غير صالح أو تم التلاعب به.\n" +
                        "يُرجى التواصل مع مطوّر النظام للحصول على ملف ترخيص صحيح (رمز هذا الجهاز: " + state.MachineCode + ").";
                default:
                    return "النظام غير مُرخَّص على هذا الجهاز.\n" +
                        "يُرجى وضع ملف الترخيص license.key بجوار " + AppExecutableName() +
                        " أو التواصل مع مطوّر النظام.\nرمز هذا الجهاز: " + state.MachineCode;
            }
        }

        /// <summary>Hard login gate: refuses every login unless a valid licence covers this machine.</summary>
        public static void EnsureLoginAllowed()
        {
            string reason = GetBlockReason();
            if (reason != null)
            {
                throw new BusinessException(reason);
            }
        }

        /// <summary>Arabic one-line status for the splash/About screens (never throws).</summary>
        public static string StatusLine()
        {
            LicenseState state = Evaluate();
            string licensee = state.Info == null || string.IsNullOrEmpty(state.Info.Licensee)
                ? ""
                : " — " + state.Info.Licensee;
            switch (state.Status)
            {
                case LicenseStatus.Valid:
                    if (state.Info.ExpiresAt == null)
                    {
                        return "الترخيص: سارٍ" + licensee + " (غير محدود)";
                    }
                    if (state.DaysRemaining.Value == 0)
                    {
                        return "الترخيص: ينتهي اليوم" + licensee;
                    }
                    return "الترخيص: سارٍ حتى " + state.Info.ExpiresAt.Value.ToString("yyyy-MM-dd") +
                        " (باقي " + state.DaysRemaining.Value + " يومًا)" + licensee;
                case LicenseStatus.Trial:
                    return "الترخيص: نسخة تجريبية — متبقٍ " + state.DaysRemaining.Value +
                        " يوم — أضف ملف ترخيص license.key للتفعيل الكامل";
                case LicenseStatus.Expired:
                    return "الترخيص: منتهٍ منذ " + (-state.DaysRemaining.Value) + " يوم — التواصل مع المطوّر للتجديد";
                case LicenseStatus.WrongMachine:
                    return "الترخيص: مرتبط بجهاز آخر — التواصل مع المطوّر";
                case LicenseStatus.Invalid:
                    return "الترخيص: ملف غير صالح — التواصل مع المطوّر";
                default:
                    return "الترخيص: غير مُرخَّص — التواصل مع المطوّر";
            }
        }

        /// <summary>Imports a licence through the licence screen: verifies the signature
        /// BEFORE saving (permission "Settings.Manage"; the write is audited by
        /// SettingsBLL.Save). Throws BusinessException with the exact reason on failure.</summary>
        public static void SetLicenseData(string licenseText)
        {
            AppContext.RequirePermission("Settings.Manage");
            string text = (licenseText ?? "").Trim();
            if (text.Length == 0)
            {
                throw new BusinessException("لا يوجد نص ترخيص للاستيراد.");
            }
            LicenseInfo info;
            string parseError;
            if (!TryParseLicense(text, CurrentMachineCode(), out info, out parseError))
            {
                throw new BusinessException("لم يتم استيراد الترخيص: " + parseError);
            }
            SettingsBLL.Save(LicenseDataKey, text);
        }

        // ---------------- parsing + verification (pure where marked) ----------------

        /// <summary>Pure: verifies an RSA/SHA-256 signature against the embedded public key.</summary>
        public static bool VerifySignature(byte[] payload, byte[] signature)
        {
            if (payload == null || signature == null)
            {
                return false;
            }
            try
            {
                using (RSACryptoServiceProvider rsa = new RSACryptoServiceProvider())
                {
                    rsa.ImportParameters(new RSAParameters
                    {
                        Modulus = Convert.FromBase64String(LicenseKeys.ModulusBase64),
                        Exponent = Convert.FromBase64String(LicenseKeys.ExponentBase64)
                    });
                    return rsa.VerifyData(payload, new SHA256Managed(), signature);
                }
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>Pure: true when the licence machine code covers this machine
        /// (empty = any machine; otherwise case-insensitive exact match).</summary>
        public static bool MatchMachine(string licensedMachineCode, string actualMachineCode)
        {
            string licensed = (licensedMachineCode ?? "").Trim();
            if (licensed.Length == 0)
            {
                return true;
            }
            return string.Equals(licensed, (actualMachineCode ?? "").Trim(), StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Pure: parses a signed licence text (file format or raw) and fully validates it:
        /// signature, machine binding and expiry - all in one call. On failure parseError
        /// carries an Arabic reason.</summary>
        public static bool TryParseLicense(string text, string machineCode, out LicenseInfo info, out string parseError)
        {
            info = null;
            parseError = null;
            if (text == null)
            {
                parseError = "نص الترخيص فارغ.";
                return false;
            }
            string payloadBase64;
            string signatureBase64;
            if (!SplitLicenseText(text.Trim(), out payloadBase64, out signatureBase64))
            {
                parseError = "الصيغة غير معروفة — الملف يجب أن يحتوي " + FileBeginMarker + " و" + SignatureMarker + ".";
                return false;
            }
            byte[] payload;
            byte[] signature;
            try
            {
                payload = Convert.FromBase64String(payloadBase64);
                signature = Convert.FromBase64String(signatureBase64);
            }
            catch (FormatException)
            {
                parseError = "محتوى الملف ليس Base64 صالحًا.";
                return false;
            }
            if (!VerifySignature(payload, signature))
            {
                parseError = "التوقيع الرقمي غير صحيح — الملف معدَّل أو غير صادر من المطوّر.";
                return false;
            }
            LicenseInfo parsed = ParsePayload(Encoding.UTF8.GetString(payload));
            if (parsed == null)
            {
                parseError = "بنية الترخيص غير مفهومة بعد التحقق من التوقيع.";
                return false;
            }
            if (!MatchMachine(parsed.MachineCode, machineCode))
            {
                parseError = "الترخيص مرتبط بجهاز آخر (رمز هذا الجهاز: " + machineCode + ").";
                return false;
            }
            if (parsed.ExpiresAt != null && parsed.ExpiresAt.Value < DateTime.Now.Date)
            {
                parseError = "انتهت صلاحية الترخيص بتاريخ " + parsed.ExpiresAt.Value.ToString("yyyy-MM-dd") + ".";
                return false;
            }
            info = parsed;
            return true;
        }

        /// <summary>Pure: payload bytes → fields; null when the header/structure is wrong.</summary>
        public static LicenseInfo ParsePayload(string payloadText)
        {
            string[] lines = (payloadText ?? "").Replace("\r\n", "\n").Split('\n');
            if (lines.Length == 0 || lines[0].Trim() != PayloadHeader)
            {
                return null;
            }
            LicenseInfo info = new LicenseInfo();
            for (int i = 1; i < lines.Length; i++)
            {
                string line = lines[i];
                int sep = line.IndexOf(':');
                if (sep <= 0)
                {
                    continue;
                }
                string key = line.Substring(0, sep).Trim();
                string value = line.Substring(sep + 1).Trim();
                switch (key)
                {
                    case "LicenseId": info.LicenseId = value; break;
                    case "Licensee": info.Licensee = value; break;
                    case "IssuedAt": info.IssuedAt = ParseDate(value); break;
                    case "ExpiresAt": info.ExpiresAt = ParseDate(value); break;
                    case "MachineCode": info.MachineCode = value; break;
                    case "Notes": info.Notes = value; break;
                }
            }
            if (string.IsNullOrEmpty(info.Licensee))
            {
                return null;
            }
            return info;
        }

        /// <summary>Pure: yyyy-MM-dd invariant; anything else = null.</summary>
        public static DateTime? ParseDate(string raw)
        {
            string text = (raw ?? "").Trim();
            if (text.Length == 0)
            {
                return null;
            }
            DateTime parsed;
            if (!DateTime.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
            {
                return null;
            }
            return parsed.Date;
        }

        /// <summary>Pure: splits file text (with or without the PEM-like markers) into
        /// payload Base64 + signature Base64. The payload header is NOT looked for
        /// here because the payload only appears Base64-encoded in the file - the
        /// header is verified after decoding in ParsePayload.</summary>
        public static bool SplitLicenseText(string text, out string payloadBase64, out string signatureBase64)
        {
            payloadBase64 = null;
            signatureBase64 = null;
            if (text == null)
            {
                return false;
            }
            int sigIndex = text.IndexOf(SignatureMarker, StringComparison.Ordinal);
            if (sigIndex < 0)
            {
                return false;
            }
            int payloadStart = text.IndexOf(FileBeginMarker, StringComparison.Ordinal);
            payloadStart = payloadStart < 0 ? 0 : payloadStart + FileBeginMarker.Length;
            payloadBase64 = ExtractBase64(text.Substring(payloadStart, sigIndex - payloadStart));
            // cut at the END marker first: it is made of letters, which are also
            // valid Base64 characters, so ExtractBase64 alone cannot strip it
            string tail = text.Substring(sigIndex + SignatureMarker.Length);
            int endIndex = tail.IndexOf(FileEndMarker, StringComparison.Ordinal);
            if (endIndex >= 0)
            {
                tail = tail.Substring(0, endIndex);
            }
            signatureBase64 = ExtractBase64(tail);
            return payloadBase64.Length > 0 && signatureBase64.Length > 0;
        }

        /// <summary>Pure: keeps Base64 characters only (strips markers, whitespace, BOM).</summary>
        public static string ExtractBase64(string text)
        {
            StringBuilder sb = new StringBuilder();
            foreach (char c in text)
            {
                bool ok = (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9')
                    || c == '+' || c == '/' || c == '=';
                if (ok)
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }

        // ---------------- internals ----------------

        private static LicenseState EvaluateText(string text, string machineCode)
        {
            LicenseState state = new LicenseState();
            state.MachineCode = machineCode;
            LicenseInfo info;
            string parseError;
            if (!TryParseLicense(text, machineCode, out info, out parseError))
            {
                // Distinguish "bound to another machine / expired" (still authentic) from tampering.
                info = null;
                string payloadCheck;
                string signatureCheck;
                if (SplitLicenseText(text.Trim(), out payloadCheck, out signatureCheck))
                {
                    byte[] payload;
                    byte[] signature;
                    try
                    {
                        payload = Convert.FromBase64String(payloadCheck);
                        signature = Convert.FromBase64String(signatureCheck);
                        if (VerifySignature(payload, signature))
                        {
                            LicenseInfo authentic = ParsePayload(Encoding.UTF8.GetString(payload));
                            if (authentic != null)
                            {
                                if (!MatchMachine(authentic.MachineCode, machineCode))
                                {
                                    state.Status = LicenseStatus.WrongMachine;
                                }
                                else
                                {
                                    state.Status = LicenseStatus.Expired;
                                    state.Info = authentic;
                                    state.DaysRemaining = DaysBetween(DateTime.Now.Date, authentic.ExpiresAt);
                                }
                                return state;
                            }
                        }
                    }
                    catch (FormatException)
                    {
                        // fall through to Invalid
                    }
                }
                state.Status = LicenseStatus.Invalid;
                return state;
            }
            state.Status = LicenseStatus.Valid;
            state.Info = info;
            state.DaysRemaining = DaysBetween(DateTime.Now.Date, info.ExpiresAt);
            return state;
        }

        /// <summary>Pure: days from today until expiry (negative = expired; null = unlimited).</summary>
        public static int? DaysBetween(DateTime today, DateTime? expiresAt)
        {
            if (expiresAt == null)
            {
                return null;
            }
            return (int)(expiresAt.Value.Date - today.Date).TotalDays;
        }

        private static string ReadLicenceFileText()
        {
            try
            {
                string dataPath = Path.Combine(AppContext.DataFolder, "license.key");
                if (File.Exists(dataPath))
                {
                    return File.ReadAllText(dataPath, Encoding.UTF8);
                }
                string programPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "license.key");
                if (File.Exists(programPath))
                {
                    return File.ReadAllText(programPath, Encoding.UTF8);
                }
            }
            catch (Exception)
            {
                // a missing/unreadable file is not fatal - the stored licence may still exist
            }
            return null;
        }

        private static string ReadStoredLicenceText()
        {
            try
            {
                return SettingsBLL.GetString(LicenseDataKey, null);
            }
            catch (Exception)
            {
                return null;
            }
        }

        // ---------------- built-in trial (no valid licence -> 15 days) ----------------
        //
        // The trial start date is stamped in TWO independent places and the reader
        // takes the EARLIEST valid one, so deleting either record does not reset or
        // extend the trial; both records carry a SHA-256 stamp bound to the machine
        // GUID so editing the date or copying a file from another machine is ignored.

        /// <summary>Pure: first 16 hex chars of SHA-256("ModernTime-Trial-v1|" + machineGuid + "|" + dateText).</summary>
        public static string TrialStamp(string dateText, string machineGuid)
        {
            using (SHA256Managed sha = new SHA256Managed())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(
                    "ModernTime-Trial-v1|" + (machineGuid ?? "") + "|" + dateText));
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < 8; i++)
                {
                    sb.Append(hash[i].ToString("X2", CultureInfo.InvariantCulture));
                }
                return sb.ToString();
            }
        }

        /// <summary>Pure: the stored trial line is "yyyy-MM-dd;stamp16".</summary>
        public static string BuildTrialLine(string dateText, string machineGuid)
        {
            return dateText + ";" + TrialStamp(dateText, machineGuid);
        }

        /// <summary>Pure: parses a trial line for THIS machine - wrong date format,
        /// wrong stamp or another machine's guid is rejected (returns false).</summary>
        public static bool TryParseTrialLine(string line, string machineGuid, out DateTime start)
        {
            start = DateTime.MinValue;
            if (line == null)
            {
                return false;
            }
            string trimmed = line.Trim();
            if (trimmed.Length < 12 || trimmed[10] != ';')
            {
                return false;
            }
            string dateText = trimmed.Substring(0, 10);
            string stamp = trimmed.Substring(11);
            if (stamp.Length != 16 || !string.Equals(stamp, TrialStamp(dateText, machineGuid), StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            DateTime parsed;
            if (!DateTime.TryParseExact(dateText, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed))
            {
                return false;
            }
            start = parsed;
            return true;
        }

        /// <summary>Pure: days left in the trial, null when it is exhausted; a future
        /// start (clock moved back) is clamped to day one so it can never extend the trial.</summary>
        public static int? ComputeTrialDaysRemaining(DateTime start, DateTime today)
        {
            int elapsed = (int)(today.Date - start.Date).TotalDays;
            if (elapsed < 0)
            {
                elapsed = 0;
            }
            if (elapsed >= TrialDays)
            {
                return null;
            }
            return TrialDays - elapsed;
        }

        /// <summary>Computes the running trial state for this machine, lazily starting
        /// it on first use; null = no trial to apply (exhausted or storage unavailable).</summary>
        private static LicenseState ComputeTrialState(string machineCode)
        {
            try
            {
                DateTime today = DateTime.Now.Date;
                DateTime? start = ReadTrialStart();
                if (start == null)
                {
                    EnsureTrialStarted(today);
                    start = ReadTrialStart();
                }
                if (start == null)
                {
                    return null;
                }
                int? daysLeft = ComputeTrialDaysRemaining(start.Value, today);
                if (daysLeft == null)
                {
                    return null;
                }
                LicenseState trial = new LicenseState();
                trial.Status = LicenseStatus.Trial;
                trial.DaysRemaining = daysLeft;
                trial.MachineCode = machineCode;
                return trial;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>Earliest valid trial start across the registry stamp and the
        /// %APPDATA% file; every read failure is non-fatal (returns null).</summary>
        private static DateTime? ReadTrialStart()
        {
            string machineGuid = ReadMachineGuid();
            DateTime? earliest = null;
            try
            {
                object value = Microsoft.Win32.Registry.GetValue(
                    @"HKEY_CURRENT_USER\Software\ModernTime", "TrialStart", null);
                DateTime parsed;
                if (value != null && TryParseTrialLine(value.ToString(), machineGuid, out parsed)
                    && (earliest == null || parsed < earliest.Value))
                {
                    earliest = parsed;
                }
            }
            catch (Exception)
            {
            }
            try
            {
                string path = TrialFilePath();
                if (path != null && File.Exists(path))
                {
                    string text = File.ReadAllText(path, Encoding.UTF8);
                    string firstLine = text == null ? null : text.Split('\n')[0];
                    DateTime parsed;
                    if (firstLine != null && TryParseTrialLine(firstLine, machineGuid, out parsed)
                        && (earliest == null || parsed < earliest.Value))
                    {
                        earliest = parsed;
                    }
                }
            }
            catch (Exception)
            {
            }
            return earliest;
        }

        /// <summary>Writes today's stamped trial line to BOTH storage locations
        /// (best effort - Evaluate never throws even if both writes fail).</summary>
        private static void EnsureTrialStarted(DateTime today)
        {
            string dateText = today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            string line = BuildTrialLine(dateText, ReadMachineGuid());
            try
            {
                Microsoft.Win32.Registry.SetValue(
                    @"HKEY_CURRENT_USER\Software\ModernTime", "TrialStart", line);
            }
            catch (Exception)
            {
            }
            try
            {
                string path = TrialFilePath();
                if (path != null)
                {
                    string dir = Path.GetDirectoryName(path);
                    if (dir != null && !Directory.Exists(dir))
                    {
                        Directory.CreateDirectory(dir);
                    }
                    File.WriteAllText(path, line + Environment.NewLine, new UTF8Encoding(false));
                }
            }
            catch (Exception)
            {
            }
        }

        private static string TrialFilePath()
        {
            try
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "ModernTime", "trial.start");
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static string ReadMachineGuid()
        {
            try
            {
                object value = Microsoft.Win32.Registry.GetValue(
                    @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Cryptography", "MachineGuid", null);
                return value == null ? null : value.ToString();
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static string AppExecutableName()
        {
            try
            {
                return Path.GetFileName(System.Reflection.Assembly.GetEntryAssembly().Location);
            }
            catch (Exception)
            {
                return "ModernTime.exe";
            }
        }
    }
}
