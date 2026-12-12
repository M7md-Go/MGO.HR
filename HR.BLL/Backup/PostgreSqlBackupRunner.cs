using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using HR.DAL;
using HR.Helpers;

namespace HR.BLL
{
    /// <summary>
    /// PostgreSQL backup/restore through the official server tools pg_dump /
    /// pg_restore (M5). The tools are located at run time — the configurable
    /// "Backup.PgToolsFolder" setting wins (rule 36), then PATH, then the
    /// standard per-version PostgreSQL install folders — because pg_dump is a
    /// deployment prerequisite, never a bundled binary. The database password
    /// travels ONLY through the child process PGPASSWORD environment variable:
    /// it never appears in the argument list (visible in process listings) and
    /// never in logs. Every dump is verified with "pg_restore --list" (exit 0,
    /// non-empty listing) before it is trusted.
    /// </summary>
    public static class PostgreSqlBackupRunner
    {
        public const string PgToolsFolderSetting = "Backup.PgToolsFolder";
        private const int DefaultPort = 5432;

        /// <summary>
        /// Locates one of the PostgreSQL command-line tools. Returns the full
        /// path, or null when the tool is not installed anywhere searched —
        /// the caller turns that into an Arabic BusinessException.
        /// </summary>
        public static string LocateTool(string toolName)
        {
            if (string.IsNullOrWhiteSpace(toolName))
            {
                throw new ArgumentException("\u0627\u0633\u0645 \u0627\u0644\u0623\u062f\u0627\u0629 \u0645\u0637\u0644\u0648\u0628.");
            }
            // Tool location must work even when no settings store is reachable
            // (first run, pre-boot, CI): a failing settings read is logged and
            // the search continues through PATH and the install folders.
            string configured = null;
            try
            {
                configured = (SettingsBLL.GetString(PgToolsFolderSetting, "") ?? "").Trim();
            }
            catch (Exception settingsUnavailable)
            {
                Logger.LogError(settingsUnavailable, "PostgreSqlBackupRunner.LocateTool settings read");
            }
            if (!string.IsNullOrWhiteSpace(configured))
            {
                string candidate = Path.Combine(configured, toolName);
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }
            string pathVariable = Environment.GetEnvironmentVariable("PATH");
            if (!string.IsNullOrEmpty(pathVariable))
            {
                foreach (string folder in pathVariable.Split(Path.PathSeparator))
                {
                    if (string.IsNullOrWhiteSpace(folder))
                    {
                        continue;
                    }
                    try
                    {
                        string candidate = Path.Combine(folder.Trim('"'), toolName);
                        if (File.Exists(candidate))
                        {
                            return candidate;
                        }
                    }
                    catch (Exception)
                    {
                        // an unparsable PATH entry is skipped, the search continues
                    }
                }
            }
            foreach (string programFiles in ProgramFilesRoots())
            {
                string root = Path.Combine(programFiles, "PostgreSQL");
                if (!Directory.Exists(root))
                {
                    continue;
                }
                List<Version> versions = new List<Version>();
                foreach (string versionFolder in Directory.GetDirectories(root))
                {
                    Version parsed;
                    string name = Path.GetFileName(versionFolder);
                    if (Version.TryParse(name, out parsed))
                    {
                        versions.Add(parsed);
                    }
                }
                versions.Sort(delegate(Version left, Version right) { return right.CompareTo(left); });
                foreach (Version version in versions)
                {
                    string candidate = Path.Combine(root, version.ToString(), "bin", toolName);
                    if (File.Exists(candidate))
                    {
                        return candidate;
                    }
                }
            }
            return null;
        }

        /// <summary>
        /// Pure pg_dump argument builder (unit-testable): custom-format archive
        /// written to targetPath, connection details from the configuration.
        /// Never contains the password.
        /// </summary>
        public static string[] BuildDumpArguments(DatabaseConfiguration configuration, string targetPath)
        {
            VerifyConfiguration(configuration);
            if (string.IsNullOrWhiteSpace(targetPath))
            {
                throw new ArgumentException("\u0645\u0633\u0627\u0631 \u0645\u0644\u0641 \u0627\u0644\u0646\u0633\u062e\u0629 \u0627\u0644\u0627\u062d\u062a\u064a\u0627\u0637\u064a\u0629 \u0645\u0637\u0644\u0648\u0628.");
            }
            return new string[]
            {
                "--format=custom",
                "--file=" + targetPath,
                "--host=" + configuration.GetEffectiveHost(),
                "--port=" + EffectivePort(configuration).ToString(CultureInfo.InvariantCulture),
                "--username=" + configuration.Username.Trim(),
                "--dbname=" + configuration.DatabaseName.Trim()
            };
        }

        /// <summary>
        /// Pure pg_restore argument builder (unit-testable): --clean --if-exists
        /// restore into the configured database from backupPath. Never contains
        /// the password.
        /// </summary>
        public static string[] BuildRestoreArguments(DatabaseConfiguration configuration, string backupPath)
        {
            VerifyConfiguration(configuration);
            if (string.IsNullOrWhiteSpace(backupPath))
            {
                throw new ArgumentException("\u0645\u0633\u0627\u0631 \u0645\u0644\u0641 \u0627\u0644\u0646\u0633\u062e\u0629 \u0627\u0644\u0627\u062d\u062a\u064a\u0627\u0637\u064a\u0629 \u0645\u0637\u0644\u0648\u0628.");
            }
            return new string[]
            {
                "--clean",
                "--if-exists",
                "--host=" + configuration.GetEffectiveHost(),
                "--port=" + EffectivePort(configuration).ToString(CultureInfo.InvariantCulture),
                "--username=" + configuration.Username.Trim(),
                "--dbname=" + configuration.DatabaseName.Trim(),
                backupPath
            };
        }

        /// <summary>
        /// Runs pg_dump and verifies the produced archive. Returns null when
        /// the backup is trusted, otherwise an Arabic verification reason
        /// (the caller records a Failed BackupLog row and refuses to claim
        /// success — mirroring the Access backup contract).
        /// </summary>
        public static string Dump(DatabaseConfiguration configuration, string targetPath)
        {
            string tool = RequireTool("pg_dump.exe");
            RunTool(tool, BuildDumpArguments(configuration, targetPath), ProtectedConfig.Unprotect(
                configuration.EncryptedPassword ?? string.Empty), "pg_dump");
            return VerifyDumpFile(targetPath);
        }

        /// <summary>
        /// Integrity check of a candidate PostgreSQL custom-format archive:
        /// the file exists, is non-trivial, and "pg_restore --list" (which
        /// needs NO server connection) exits 0 with a non-empty listing.
        /// Returns null when the archive is usable, otherwise an Arabic reason.
        /// </summary>
        public static string VerifyDumpFile(string backupPath)
        {
            if (string.IsNullOrWhiteSpace(backupPath) || !File.Exists(backupPath))
            {
                return "\u0627\u0644\u0645\u0644\u0641 \u063a\u064a\u0631 \u0645\u0648\u062c\u0648\u062f.";
            }
            try
            {
                if (new FileInfo(backupPath).Length == 0)
                {
                    return "\u062d\u062c\u0645 \u0627\u0644\u0645\u0644\u0641 \u0635\u0641\u0631 \u2014 \u0627\u0644\u0646\u0633\u062e\u0629 \u0627\u0644\u0627\u062d\u062a\u064a\u0627\u0637\u064a\u0629 \u062a\u0627\u0644\u0641\u0629.";
                }
                string tool = RequireTool("pg_restore.exe");
                string listing;
                int exitCode = RunTool(tool, new string[] { "--list", backupPath }, null, "pg_restore", out listing);
                if (exitCode != 0)
                {
                    return "\u0627\u0644\u0645\u0644\u0641 \u0644\u064a\u0633 \u0623\u0631\u0634\u064a\u0641 pg_dump \u0635\u0627\u0644\u062d\u064b\u0627 (\u0641\u0634\u0644 \u0642\u0631\u0627\u0621\u0629 \u0642\u0627\u0626\u0645\u0629 \u0627\u0644\u0645\u062d\u062a\u0648\u0649).";
                }
                if (string.IsNullOrWhiteSpace(listing))
                {
                    return "\u0642\u0627\u0626\u0645\u0629 \u0645\u062d\u062a\u0648\u0649 \u0627\u0644\u0623\u0631\u0634\u064a\u0641 \u0641\u0627\u0631\u063a\u0629 \u2014 \u0627\u0644\u0646\u0633\u062e\u0629 \u0627\u0644\u0627\u062d\u062a\u064a\u0627\u0637\u064a\u0629 \u0644\u0627 \u062a\u062d\u062a\u0648\u064a \u0628\u064a\u0627\u0646\u0627\u062a.";
                }
                return null;
            }
            catch (BusinessException)
            {
                throw;
            }
            catch (Exception verificationFailure)
            {
                Logger.LogError(verificationFailure, "PostgreSqlBackupRunner.VerifyDumpFile");
                return "\u062a\u0639\u0630\u0651\u0631 \u0627\u0644\u062a\u062d\u0642\u0642 \u0645\u0646 \u0633\u0644\u0627\u0645\u0629 \u0627\u0644\u0623\u0631\u0634\u064a\u0641.";
            }
        }

        /// <summary>Runs pg_restore --clean --if-exists into the configured database.</summary>
        public static void Restore(DatabaseConfiguration configuration, string backupPath)
        {
            string tool = RequireTool("pg_restore.exe");
            RunTool(tool, BuildRestoreArguments(configuration, backupPath), ProtectedConfig.Unprotect(
                configuration.EncryptedPassword ?? string.Empty), "pg_restore");
        }

        private static string RequireTool(string toolName)
        {
            string tool = LocateTool(toolName);
            if (tool == null)
            {
                throw new BusinessException(
                    "\u062a\u0639\u0630\u0651\u0631 \u0627\u0644\u0639\u062b\u0648\u0631 \u0639\u0644\u0649 " + toolName + " \u0639\u0644\u0649 \u0647\u0630\u0627 \u0627\u0644\u062c\u0647\u0627\u0632. "
                    + "\u0623\u062f\u0648\u0627\u062a PostgreSQL \u0645\u0637\u0644\u0648\u0628\u0629 \u0644\u0644\u0646\u0633\u062e \u0627\u0644\u0627\u062d\u062a\u064a\u0627\u0637\u064a \u0639\u0646\u062f \u0627\u0633\u062a\u062e\u062f\u0627\u0645 \u0645\u062d\u0631\u0643 PostgreSQL. "
                    + "\u062b\u0628\u0651\u062a PostgreSQL \u0623\u0648 \u0636\u0639 \u0645\u062c\u0644\u062f bin \u0641\u064a \u0625\u0639\u062f\u0627\u062f \u0627\u0644\u0646\u0638\u0627\u0645 \"" + PgToolsFolderSetting + "\".");
            }
            return tool;
        }

        private static void RunTool(string toolPath, string[] arguments, string passwordPlain, string toolLabel)
        {
            string output;
            int exitCode = RunTool(toolPath, arguments, passwordPlain, toolLabel, out output);
            if (exitCode != 0)
            {
                throw new BusinessException("\u0641\u0634\u0644 " + toolLabel + " (\u0631\u0645\u0632 \u0627\u0644\u062e\u0631\u0648\u062c "
                    + exitCode.ToString(CultureInfo.InvariantCulture) + "): " + Summarize(output));
            }
        }

        private static int RunTool(string toolPath, string[] arguments, string passwordPlain,
            string toolLabel, out string output)
        {
            ProcessStartInfo start = new ProcessStartInfo();
            start.FileName = toolPath;
            start.UseShellExecute = false;
            start.CreateNoWindow = true;
            start.RedirectStandardOutput = true;
            start.RedirectStandardError = true;
            // ProcessStartInfo.ArgumentList does not exist on .NET Framework;
            // the command line is joined with Windows quoting rules instead.
            start.Arguments = JoinArguments(arguments);
            if (passwordPlain != null)
            {
                start.EnvironmentVariables["PGPASSWORD"] = passwordPlain;
            }
            StringBuilderOutputReceiver receiver = new StringBuilderOutputReceiver();
            using (Process process = Process.Start(start))
            {
                process.OutputDataReceived += delegate(object sender, DataReceivedEventArgs line)
                {
                    receiver.Append(line.Data);
                };
                process.ErrorDataReceived += delegate(object sender, DataReceivedEventArgs line)
                {
                    receiver.Append(line.Data);
                };
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();
                process.WaitForExit();
                output = receiver.ToString();
                return process.ExitCode;
            }
        }

        /// <summary>Windows command-line joining: quotes only arguments that need it.</summary>
        private static string JoinArguments(string[] arguments)
        {
            StringBuilder line = new StringBuilder();
            for (int index = 0; index < arguments.Length; index++)
            {
                if (index > 0)
                {
                    line.Append(' ');
                }
                string argument = arguments[index];
                if (argument.Length > 0 && argument.IndexOfAny(new char[] { ' ', '\t', '"' }) < 0)
                {
                    line.Append(argument);
                }
                else
                {
                    line.Append('"').Append(argument.Replace("\"", "\\\"")).Append('"');
                }
            }
            return line.ToString();
        }

        private static string Summarize(string toolOutput)
        {
            if (string.IsNullOrWhiteSpace(toolOutput))
            {
                return "\u0644\u0645 \u064a\u064f\u0639\u062f\u0651 \u0623\u064a \u0648\u0635\u0641 \u0644\u0644\u062e\u0637\u0623 \u0645\u0646 \u0627\u0644\u0623\u062f\u0627\u0629.";
            }
            string trimmed = toolOutput.Trim();
            if (trimmed.Length <= 800)
            {
                return trimmed;
            }
            return trimmed.Substring(trimmed.Length - 800) + " \u2026";
        }

        private static int EffectivePort(DatabaseConfiguration configuration)
        {
            return configuration.Port > 0 ? configuration.Port : DefaultPort;
        }

        private static void VerifyConfiguration(DatabaseConfiguration configuration)
        {
            if (configuration == null)
            {
                throw new ArgumentNullException("configuration");
            }
            if (!configuration.IsPostgreSql)
            {
                throw new ArgumentException("\u0627\u0644\u0625\u0639\u062f\u0627\u062f \u0627\u0644\u0645\u0639\u0637\u0649 \u0644\u064a\u0633 \u0644\u0648\u0636\u0639 PostgreSQL.");
            }
        }

        private static IEnumerable<string> ProgramFilesRoots()
        {
            string main = Environment.GetEnvironmentVariable("ProgramFiles");
            string x86 = Environment.GetEnvironmentVariable("ProgramFiles(x86)");
            if (!string.IsNullOrEmpty(x86))
            {
                yield return x86;
            }
            if (!string.IsNullOrEmpty(main))
            {
                yield return main;
            }
        }

        /// <summary>Thread-safe accumulator for the async output readers.</summary>
        private class StringBuilderOutputReceiver
        {
            private readonly System.Text.StringBuilder _builder = new System.Text.StringBuilder();

            public void Append(string line)
            {
                if (string.IsNullOrEmpty(line))
                {
                    return;
                }
                lock (_builder)
                {
                    _builder.AppendLine(line);
                }
            }

            public override string ToString()
            {
                lock (_builder)
                {
                    return _builder.ToString();
                }
            }
        }
    }
}
