using System;
using System.Collections.Generic;
using HR.DAL;
using HR.Entities;
using HR.Helpers;


using AppContext = HR.Helpers.AppContext;
namespace HR.BLL
{
    /// <summary>
    /// Administration of the fixed work-rotation templates (RotationTemplates +
    /// RotationTemplateItems): the organization configures named templates, each
    /// an ordered list of (shift code, day count) slots, used by the monthly
    /// schedule rotation fill. Reads are open to any authenticated user; writes
    /// are gated by "Schedule.RotationManage". The legacy Sch.RotationTemplates
    /// settings string is seeded into the tables once (EnsureLegacySeeded) so
    /// existing installations keep their configured templates — ENT2 decision.
    /// </summary>
    public static class RotationTemplateBLL
    {
        /// <summary>Permission key gating template management (new key, seeded to
        /// Permissions on both engines; admins always pass).</summary>
        public const string ManagePermission = "Schedule.RotationManage";

        public static List<RotationTemplate> List()
        {
            EnsureLegacySeeded();
            return RotationTemplateDAL.List();
        }

        /// <summary>Stored template names in display order (empty list when none).</summary>
        public static List<string> Names()
        {
            EnsureLegacySeeded();
            List<string> names = new List<string>();
            foreach (RotationTemplate template in RotationTemplateDAL.List())
            {
                names.Add(template.TemplateName);
            }
            return names;
        }

        /// <summary>The (shiftCode, dayCount) pattern of the named template, in
        /// stored order; null when the name is not stored. Codes are uppercased
        /// on read so ApplyRotation's case-insensitive resolution stays stable.</summary>
        public static List<KeyValuePair<string, int>> Pattern(string templateName)
        {
            EnsureLegacySeeded();
            RotationTemplate stored = RotationTemplateDAL.GetByName(templateName);
            if (stored == null || stored.Items == null || stored.Items.Count == 0)
            {
                return null;
            }
            List<KeyValuePair<string, int>> pattern = new List<KeyValuePair<string, int>>();
            foreach (RotationTemplateItem item in stored.Items)
            {
                string code = (item.ShiftCode ?? string.Empty).Trim().ToUpperInvariant();
                pattern.Add(new KeyValuePair<string, int>(code, item.DayCount));
            }
            return pattern;
        }

        public static int Create(string templateName, string notes,
            List<KeyValuePair<string, int>> items)
        {
            AppContext.RequireAnyPermission(new string[] { ManagePermission });
            Validate(templateName, items);
            if (RotationTemplateDAL.GetByName(templateName) != null)
            {
                throw new BusinessException("يوجد قالب دوري بهذا الاسم بالفعل: " + templateName);
            }
            RotationTemplate template = new RotationTemplate();
            template.TemplateName = templateName;
            template.Notes = notes;
            template.Items = ToEntityItems(0, items);
            int newId = RotationTemplateDAL.Insert(template);
            AuditBLL.Log("Schedule.RotationTemplate", "RotationTemplates", newId.ToString(), null,
                templateName + " - " + Describe(items));
            return newId;
        }

        public static void Update(int rotationTemplateId, string templateName, string notes,
            List<KeyValuePair<string, int>> items)
        {
            AppContext.RequireAnyPermission(new string[] { ManagePermission });
            Validate(templateName, items);
            RotationTemplate stored = RotationTemplateDAL.GetByName(templateName);
            if (stored != null && stored.RotationTemplateId != rotationTemplateId)
            {
                throw new BusinessException("يوجد قالب دوري آخر بهذا الاسم بالفعل: " + templateName);
            }
            RotationTemplate template = new RotationTemplate();
            template.RotationTemplateId = rotationTemplateId;
            template.TemplateName = templateName;
            template.Notes = notes;
            template.Items = ToEntityItems(rotationTemplateId, items);
            RotationTemplateDAL.Update(template);
            AuditBLL.Log("Schedule.RotationTemplate", "RotationTemplates",
                rotationTemplateId.ToString(), null, templateName + " - " + Describe(items));
        }

        public static void Delete(int rotationTemplateId)
        {
            AppContext.RequireAnyPermission(new string[] { ManagePermission });
            RotationTemplateDAL.Delete(rotationTemplateId);
            AuditBLL.Log("Schedule.RotationTemplateDelete", "RotationTemplates",
                rotationTemplateId.ToString(), null, null);
        }

        /// <summary>ONE-TIME legacy migration: when the tables are empty and the
        /// legacy Sch.RotationTemplates settings string holds templates, they are
        /// parsed (same rules as the settings parser) and inserted verbatim.
        /// Idempotent by the Count() == 0 guard; invalid single templates are
        /// skipped without blocking the rest. Not a user operation — a data
        /// migration on the read path, documented in DATABASE_COMPATIBILITY.md.</summary>
        public static void EnsureLegacySeeded()
        {
            if (RotationTemplateDAL.Count() > 0)
            {
                return;
            }
            string raw = SettingsBLL.GetString("Sch.RotationTemplates", "");
            if (string.IsNullOrEmpty(raw))
            {
                return;
            }
            foreach (string name in ScheduleBLL.ParseRotationTemplateNames(raw))
            {
                try
                {
                    List<KeyValuePair<string, int>> pattern = ScheduleBLL.ParseRotationTemplateSpec(raw, name);
                    RotationTemplate template = new RotationTemplate();
                    template.TemplateName = name;
                    template.Notes = "مُرحَّل من إعدادات Sch.RotationTemplates تلقائيًا";
                    template.Items = ToEntityItems(0, pattern);
                    RotationTemplateDAL.Insert(template);
                }
                catch (BusinessException invalidTemplate)
                {
                    // keep the valid templates; the invalid one stays in settings only
                    Logger.LogError(invalidTemplate, "RotationTemplateBLL.EnsureLegacySeeded skip");
                }
            }
        }

        private static List<RotationTemplateItem> ToEntityItems(int templateId,
            List<KeyValuePair<string, int>> items)
        {
            List<RotationTemplateItem> rows = new List<RotationTemplateItem>();
            foreach (KeyValuePair<string, int> pair in items)
            {
                RotationTemplateItem row = new RotationTemplateItem();
                row.TemplateId = templateId;
                row.ShiftCode = pair.Key.Trim().ToUpperInvariant();
                row.DayCount = pair.Value;
                rows.Add(row);
            }
            return rows;
        }

        private static void Validate(string templateName, List<KeyValuePair<string, int>> items)
        {
            if (string.IsNullOrEmpty(templateName) || templateName.Trim().Length == 0)
            {
                throw new BusinessException("اسم القالب الدوري مطلوب.");
            }
            if (templateName.Trim().Length > 60)
            {
                throw new BusinessException("اسم القالب الدوري حتى 60 حرفًا.");
            }
            if (items == null || items.Count == 0)
            {
                throw new BusinessException("القالب الدوري يحتاج صفًّا واحدًا على الأقل (رمز وردية + عدد الأيام).");
            }
            if (items.Count > 60)
            {
                throw new BusinessException("القالب الدوري حتى 60 صفًّا.");
            }
            foreach (KeyValuePair<string, int> pair in items)
            {
                string code = (pair.Key ?? string.Empty).Trim();
                if (code.Length == 0 || code.Length > 20)
                {
                    throw new BusinessException("رمز الوردية في القالب مطلوب (حتى 20 حرفًا) — استخدم رمزًا من شاشة الورديات أو DEF أو REST.");
                }
                if (pair.Value < 1 || pair.Value > 366)
                {
                    throw new BusinessException("عدد أيام الوردية '" + code + "' يجب أن يكون بين 1 و 366.");
                }
            }
        }

        private static string Describe(List<KeyValuePair<string, int>> items)
        {
            List<string> parts = new List<string>();
            foreach (KeyValuePair<string, int> pair in items)
            {
                parts.Add(pair.Key + "x" + pair.Value);
            }
            return string.Join(", ", parts.ToArray());
        }
    }
}
