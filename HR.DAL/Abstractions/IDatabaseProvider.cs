using System.Collections.Generic;
using System.Data.Common;

namespace HR.DAL
{
    /// <summary>Opens an engine-native connection already opened.</summary>
    public interface IDatabaseConnectionFactory
    {
        DbConnection CreateOpenConnection();
    }

    /// <summary>Schema bootstrap for the engine (idempotent).</summary>
    public interface IDatabaseInitializer
    {
        bool IsInitialized();
        void Initialize();
    }

    /// <summary>
    /// One engine behind the unified data layer. Engine-specific SQL lives
    /// inside the implementation only; callers use ADO.NET base classes and
    /// the dialect for engine differences.
    /// </summary>
    public interface IDatabaseProvider : IDatabaseConnectionFactory, IDatabaseInitializer
    {
        DatabaseEngine Engine { get; }
        IDatabaseDialect Dialect { get; }
        string ConnectionString { get; }

        bool DatabaseExists();
        void CreateDatabase();
        bool TableExists(string tableName);
        void ExecuteInTransaction(IList<string> statements);
        void EnsureSchemaVersionTable();
    }

    /// <summary>Ordered, logged, idempotent execution of SchemaVersion migrations.</summary>
    public interface IDatabaseMigrationService
    {
        List<int> GetAppliedVersions();
        MigrationPlan BuildPlan(IList<SchemaMigration> availableMigrations);
        void ApplyPending(IList<SchemaMigration> availableMigrations);
    }
}
