using System;
using System.Collections.Generic;

namespace HR.Entities
{
    /// <summary>Maps to table [RotationTemplates] — a named fixed work-rotation
    /// template configured by the organization (header row). Replaces the
    /// legacy Sch.RotationTemplates settings string (ENT2 decision); legacy
    /// values are seeded into this table on first read.</summary>
    public class RotationTemplate
    {
        /// <summary>Primary key (AUTOINCREMENT: RotationTemplateId).</summary>
        public int RotationTemplateId { get; set; }
        /// <summary>TemplateName — unique Arabic display name (the name the monthly schedule dropdown shows).</summary>
        public string TemplateName { get; set; }
        /// <summary>Notes (optional free text).</summary>
        public string Notes { get; set; }
        /// <summary>Ordered detail rows (RotationTemplateItems by SlotPosition).</summary>
        public List<RotationTemplateItem> Items { get; set; }
    }

    /// <summary>Maps to table [RotationTemplateItems] — one ordered slot of a
    /// rotation template: a shift code repeated DayCount consecutive days.</summary>
    public class RotationTemplateItem
    {
        /// <summary>Primary key (AUTOINCREMENT: ItemId).</summary>
        public int ItemId { get; set; }
        /// <summary>FK to RotationTemplates.RotationTemplateId.</summary>
        public int TemplateId { get; set; }
        /// <summary>SlotPosition — 1-based order of this slot inside the template cycle (named to avoid the Jet/PostgreSQL reserved word POSITION).</summary>
        public int SlotPosition { get; set; }
        /// <summary>ShiftCode — Shifts.ShiftCode, or DEF (default fill) / REST (rest).</summary>
        public string ShiftCode { get; set; }
        /// <summary>DayCount — how many consecutive days this slot lasts (>= 1).</summary>
        public int DayCount { get; set; }
    }
}
