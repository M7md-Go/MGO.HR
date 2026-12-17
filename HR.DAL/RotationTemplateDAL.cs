using System;
using System.Collections.Generic;
using HR.Entities;

using System.Data.Common;
namespace HR.DAL
{
    /// <summary>
    /// RotationTemplates + RotationTemplateItems table access: organization-
    /// configured fixed work-rotation templates (header + ordered detail rows
    /// with a per-slot day count). ENT2 decision — the templates moved out of
    /// the Sch.RotationTemplates settings string into dedicated tables; the
    /// legacy string is seeded here once (RotationTemplateBLL.EnsureLegacySeeded).
    /// </summary>
    public static class RotationTemplateDAL
    {
        public static List<RotationTemplate> List()
        {
            List<RotationTemplate> templates = Db.ReadList(
                "SELECT RotationTemplateId, TemplateName, Notes " +
                "FROM RotationTemplates ORDER BY TemplateName",
                MapTemplate);
            if (templates.Count == 0)
            {
                return templates;
            }
            // one detail query for all headers, attached by TemplateId
            Dictionary<int, RotationTemplate> byId = new Dictionary<int, RotationTemplate>();
            foreach (RotationTemplate template in templates)
            {
                template.Items = new List<RotationTemplateItem>();
                byId[template.RotationTemplateId] = template;
            }
            List<RotationTemplateItem> items = Db.ReadList(
                "SELECT ItemId, TemplateId, SlotPosition, ShiftCode, DayCount " +
                "FROM RotationTemplateItems ORDER BY TemplateId, SlotPosition",
                MapItem);
            foreach (RotationTemplateItem item in items)
            {
                RotationTemplate owner;
                if (byId.TryGetValue(item.TemplateId, out owner))
                {
                    owner.Items.Add(item);
                }
            }
            return templates;
        }

        public static RotationTemplate GetByName(string templateName)
        {
            List<RotationTemplate> rows = Db.ReadList(
                "SELECT RotationTemplateId, TemplateName, Notes " +
                "FROM RotationTemplates WHERE TemplateName = ?",
                MapTemplate, Db.P(templateName));
            if (rows.Count == 0)
            {
                return null;
            }
            RotationTemplate template = rows[0];
            template.Items = Db.ReadList(
                "SELECT ItemId, TemplateId, SlotPosition, ShiftCode, DayCount " +
                "FROM RotationTemplateItems WHERE TemplateId = ? ORDER BY SlotPosition",
                MapItem, Db.P(template.RotationTemplateId));
            return template;
        }

        /// <summary>Number of stored templates (legacy-seeding idempotence check).</summary>
        public static int Count()
        {
            return Convert.ToInt32(Db.Count("SELECT COUNT(*) FROM RotationTemplates"));
        }

        public static int Insert(RotationTemplate template)
        {
            return Db.ExecuteInTransaction(delegate(DbConnection connection, DbTransaction transaction)
            {
                int templateId;
                using (DbCommand command = Db.CreateCommand(
                    "INSERT INTO RotationTemplates (TemplateName, Notes) VALUES (?, ?)",
                    connection, transaction))
                {
                    Db.Add(command, Db.P(template.TemplateName));
                    Db.Add(command, Db.P(template.Notes));
                    command.ExecuteNonQuery();
                }
                using (DbCommand identity = Db.CreateCommand("SELECT @@IDENTITY", connection, transaction))
                {
                    templateId = Convert.ToInt32(identity.ExecuteScalar());
                }
                InsertItems(connection, transaction, templateId, template.Items);
                return templateId;
            });
        }

        public static void Update(RotationTemplate template)
        {
            Db.ExecuteInTransaction(delegate(DbConnection connection, DbTransaction transaction)
            {
                using (DbCommand command = Db.CreateCommand(
                    "UPDATE RotationTemplates SET TemplateName = ?, Notes = ? WHERE RotationTemplateId = ?",
                    connection, transaction))
                {
                    Db.Add(command, Db.P(template.TemplateName));
                    Db.Add(command, Db.P(template.Notes));
                    Db.Add(command, Db.P(template.RotationTemplateId));
                    command.ExecuteNonQuery();
                }
                using (DbCommand delete = Db.CreateCommand(
                    "DELETE FROM RotationTemplateItems WHERE TemplateId = ?",
                    connection, transaction))
                {
                    Db.Add(delete, Db.P(template.RotationTemplateId));
                    delete.ExecuteNonQuery();
                }
                InsertItems(connection, transaction, template.RotationTemplateId, template.Items);
                return 0;
            });
        }

        public static void Delete(int rotationTemplateId)
        {
            Db.ExecuteInTransaction(delegate(DbConnection connection, DbTransaction transaction)
            {
                using (DbCommand items = Db.CreateCommand(
                    "DELETE FROM RotationTemplateItems WHERE TemplateId = ?",
                    connection, transaction))
                {
                    Db.Add(items, Db.P(rotationTemplateId));
                    items.ExecuteNonQuery();
                }
                using (DbCommand header = Db.CreateCommand(
                    "DELETE FROM RotationTemplates WHERE RotationTemplateId = ?",
                    connection, transaction))
                {
                    Db.Add(header, Db.P(rotationTemplateId));
                    header.ExecuteNonQuery();
                }
                return 0;
            });
        }

        private static void InsertItems(DbConnection connection, DbTransaction transaction,
            int templateId, List<RotationTemplateItem> items)
        {
            if (items == null)
            {
                return;
            }
            int position = 0;
            foreach (RotationTemplateItem item in items)
            {
                position++;
                using (DbCommand command = Db.CreateCommand(
                    "INSERT INTO RotationTemplateItems (TemplateId, SlotPosition, ShiftCode, DayCount) " +
                    "VALUES (?, ?, ?, ?)",
                    connection, transaction))
                {
                    Db.Add(command, Db.P(templateId));
                    Db.Add(command, Db.P(position));
                    Db.Add(command, Db.P(item.ShiftCode));
                    Db.Add(command, Db.P(item.DayCount));
                    command.ExecuteNonQuery();
                }
            }
        }

        private static RotationTemplate MapTemplate(DbDataReader r)
        {
            RotationTemplate row = new RotationTemplate();
            row.RotationTemplateId = r.GetInt32(0);
            row.TemplateName = r.IsDBNull(1) ? null : r.GetString(1);
            row.Notes = r.IsDBNull(2) ? null : r.GetString(2);
            row.Items = new List<RotationTemplateItem>();
            return row;
        }

        private static RotationTemplateItem MapItem(DbDataReader r)
        {
            RotationTemplateItem row = new RotationTemplateItem();
            row.ItemId = r.GetInt32(0);
            row.TemplateId = r.GetInt32(1);
            row.SlotPosition = r.GetInt32(2);
            row.ShiftCode = r.IsDBNull(3) ? null : r.GetString(3);
            row.DayCount = r.GetInt32(4);
            return row;
        }
    }
}
