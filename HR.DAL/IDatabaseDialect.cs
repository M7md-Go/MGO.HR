namespace HR.DAL
{
    /// <summary>
    /// Engine-specific SQL differences for the unified data layer.
    /// Implementations must never emit SQL belonging to the other engine.
    /// </summary>
    public interface IDatabaseDialect
    {
        /// <summary>Invariant ADO.NET provider name for the engine.</summary>
        string ProviderName { get; }

        /// <summary>Server-side current timestamp expression (Jet Now() / PostgreSQL now()).</summary>
        string NowFunction { get; }

        /// <summary>Selects the auto-generated identity value of the last insert on this connection.</summary>
        string IdentitySelect();

        /// <summary>
        /// Returns <paramref name="selectSql"/> limited to at most <paramref name="limit"/> rows.
        /// Jet injects SELECT TOP n; PostgreSQL appends LIMIT n.
        /// </summary>
        string ApplyLimit(string selectSql, int limit);

        /// <summary>Boolean literal accepted by the engine.</summary>
        string BoolLiteral(bool value);

        /// <summary>Quotes an identifier (table/column name) safely for the engine.</summary>
        string QuoteIdentifier(string name);

        /// <summary>
        /// Parameter placeholder for the n-th (0-based) parameter of a command.
        /// Jet is positional ("?"); PostgreSQL uses named markers ("@p0").
        /// Parameters must be added to the command in index order.
        /// </summary>
        string ParameterPlaceholder(int index);
    }
}
