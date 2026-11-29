namespace HR.Entities
{
    /// <summary>
    /// UI-side database setup request (the three-engine model). The password
    /// is plaintext in memory only while the user edits it; the BLL converts
    /// it to a DPAPI cipher before anything is stored. It is never logged.
    /// </summary>
    public class DatabaseSetupModel
    {
        /// <summary>0 = Access, 1 = PostgreSQL local, 2 = PostgreSQL network.</summary>
        public int EngineCode { get; set; }
        public string MdbPath { get; set; }
        public string Host { get; set; }
        public int Port { get; set; }
        public string DatabaseName { get; set; }
        public string Username { get; set; }

        /// <summary>Plaintext password as typed by the user (never persisted, never logged).</summary>
        public string Password { get; set; }

        public string SslMode { get; set; }
        public int TimeoutSeconds { get; set; }
    }
}
