using System;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace HR.DAL
{
    /// <summary>
    /// Translates the Access/Jet-dialect SQL the repositories emit into
    /// PostgreSQL syntax at runtime. Repositories stay engine-agnostic: they
    /// keep writing positional "?", bracketed identifiers, Now(), SELECT TOP
    /// n, @@IDENTITY and True/False literals — this class converts every
    /// construct outside string literals and fails loudly when anything
    /// untranslatable remains, so Access SQL can never silently reach
    /// PostgreSQL and PostgreSQL SQL never appears in the repositories.
    /// </summary>
    public static class PostgreSqlSqlTranslator
    {
        /// <summary>Translates one Access-dialect statement to PostgreSQL.</summary>
        public static string ToPostgreSql(string accessSql)
        {
            if (string.IsNullOrEmpty(accessSql))
            {
                return accessSql;
            }
            string translated = TranslateSegments(accessSql);
            translated = MoveLeadingTopToLimit(translated);
            AssertFullyTranslatable(translated);
            return translated;
        }

        /// <summary>
        /// Walks the statement once, transforming code and copying string
        /// literals ('...' with '' escape) verbatim so ? or Now() inside a
        /// literal value is never touched.
        /// </summary>
        private static string TranslateSegments(string sql)
        {
            StringBuilder output = new StringBuilder(sql.Length + 32);
            StringBuilder code = new StringBuilder(64);
            int placeholderIndex = 0;
            bool inLiteral = false;
            for (int i = 0; i < sql.Length; i++)
            {
                char current = sql[i];
                if (inLiteral)
                {
                    output.Append(current);
                    if (current == '\'')
                    {
                        if (i + 1 < sql.Length && sql[i + 1] == '\'')
                        {
                            output.Append('\'');
                            i++;
                        }
                        else
                        {
                            inLiteral = false;
                        }
                    }
                    continue;
                }
                if (current == '\'')
                {
                    placeholderIndex = FlushCode(code, output, placeholderIndex);
                    output.Append(current);
                    inLiteral = true;
                    continue;
                }
                code.Append(current);
            }
            placeholderIndex = FlushCode(code, output, placeholderIndex);
            return output.ToString();
        }

        /// <summary>Applies every code translation to one literal-free run.</summary>
        private static int FlushCode(StringBuilder code, StringBuilder output, int placeholderIndex)
        {
            if (code.Length == 0)
            {
                return placeholderIndex;
            }
            string segment = code.ToString();
            // The generated PostgreSQL schema declares every table and column
            // UNQUOTED, so the server folds all identifiers to lowercase; a
            // case-preserving quoted identifier would therefore not match the
            // actual catalog. Access identifiers are case-insensitive, so
            // folding to lowercase preserves the meaning and matches the
            // schema exactly (M5 regression fix).
            segment = BracketedIdentifiers.Replace(segment, delegate(Match match)
            {
                return "\"" + match.Groups[1].Value.ToLowerInvariant() + "\"";
            });
            segment = IdentityToken.Replace(segment, "LASTVAL()");
            segment = NowFunction.Replace(segment, "now()");
            segment = TrueLiteral.Replace(segment, "TRUE");
            segment = FalseLiteral.Replace(segment, "FALSE");
            segment = PositionalPlaceholder.Replace(segment, delegate(Match match)
            {
                string replacement = "@p" + placeholderIndex.ToString(CultureInfo.InvariantCulture)
                    + match.Groups[1].Value;
                placeholderIndex++;
                return replacement;
            });
            output.Append(segment);
            code.Length = 0;
            return placeholderIndex;
        }

        /// <summary>Rewrites a leading SELECT [DISTINCT] TOP n into a trailing LIMIT n.</summary>
        private static string MoveLeadingTopToLimit(string sql)
        {
            Match top = LeadingTop.Match(sql);
            if (!top.Success)
            {
                return sql;
            }
            int limit = int.Parse(top.Groups[2].Value, CultureInfo.InvariantCulture);
            string head = top.Groups[1].Value;
            string body = sql.Substring(top.Index + top.Length);
            string tail = string.Empty;
            string trimmedBody = body.TrimEnd();
            if (trimmedBody.EndsWith(";", StringComparison.Ordinal))
            {
                tail = body.Substring(trimmedBody.Length - 1);
                body = trimmedBody.Substring(0, trimmedBody.Length - 1);
            }
            return head + body + " LIMIT " + limit.ToString(CultureInfo.InvariantCulture) + tail;
        }

        /// <summary>
        /// Fails loudly when an Access-only construct survives translation
        /// (outside literals) — a new repository construct must be added to
        /// the translator and its tests, never shipped half-translated.
        /// </summary>
        private static void AssertFullyTranslatable(string sql)
        {
            string codeOnly = StripLiterals(sql);
            Match leftover = Untranslated.Match(codeOnly);
            if (leftover.Success)
            {
                throw new InvalidOperationException(
                    "\u0623\u0645\u0631 SQL \u064a\u062d\u062a\u0648\u064a \u0628\u0646\u062f\u064b\u0627 \u062e\u0627\u0635\u0651\u064b\u0627 \u0628\u0640 Access \u0644\u0627 \u064a\u064f\u062a\u0631\u062c\u0645 \u0625\u0644\u0649 PostgreSQL: "
                    + leftover.Value + " \u2014 " + TrimForMessage(sql));
            }
        }

        private static string StripLiterals(string sql)
        {
            StringBuilder code = new StringBuilder(sql.Length);
            bool inLiteral = false;
            for (int i = 0; i < sql.Length; i++)
            {
                char current = sql[i];
                if (inLiteral)
                {
                    if (current == '\'')
                    {
                        if (i + 1 < sql.Length && sql[i + 1] == '\'')
                        {
                            i++;
                        }
                        else
                        {
                            inLiteral = false;
                        }
                    }
                    continue;
                }
                if (current == '\'')
                {
                    inLiteral = true;
                    continue;
                }
                code.Append(current);
            }
            return code.ToString();
        }

        private static string TrimForMessage(string sql)
        {
            string trimmed = sql.Trim();
            if (trimmed.Length > 120)
            {
                return trimmed.Substring(0, 120) + "\u2026";
            }
            return trimmed;
        }

        /// <summary>[Ident] (Jet quoting) — content cannot contain ']' in Access.</summary>
        private static readonly Regex BracketedIdentifiers = new Regex(
            @"\[([^\]]+)\]", RegexOptions.Compiled);

        private static readonly Regex IdentityToken = new Regex(
            @"@@IDENTITY", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex NowFunction = new Regex(
            @"\bNow\s*\(\s*\)", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex TrueLiteral = new Regex(
            @"\bTrue\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex FalseLiteral = new Regex(
            @"\bFalse\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        /// <summary>
        /// Positional Jet placeholder. A following digit (never produced by the
        /// repositories) is preserved so @p-style SQL stays stable if ever seen.
        /// </summary>
        private static readonly Regex PositionalPlaceholder = new Regex(
            @"\?(\d*)", RegexOptions.Compiled);

        private static readonly Regex LeadingTop = new Regex(
            @"^\s*(SELECT\s+(?:DISTINCT\s+)?)TOP\s+(\d+)\s+",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex Untranslated = new Regex(
            @"\[|\?|@@IDENTITY|\bTOP\s+\d|\bNow\s*\(|\bIIf\s*\(",
            RegexOptions.Compiled);
    }
}
