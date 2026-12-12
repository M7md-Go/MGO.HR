namespace HR.DAL
{
    /// <summary>Supported database engines for ModernTime 2.0.</summary>
    public enum DatabaseEngine
    {
        /// <summary>Microsoft Access MDB (Jet OLEDB 4.0) on the local machine — current behavior.</summary>
        Access = 0,

        /// <summary>PostgreSQL Server running on the same machine (localhost).</summary>
        PostgreSqlLocal = 1,

        /// <summary>Central PostgreSQL Server reached over LAN/VPN — no local server required.</summary>
        PostgreSqlNetwork = 2
    }
}
