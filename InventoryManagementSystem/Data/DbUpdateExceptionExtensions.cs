using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace InventoryManagementSystem.Data
{
    public static class DbUpdateExceptionExtensions
    {
        /// <summary>
        /// True only when PostgreSQL rejected the statement with a foreign-key violation (SQLSTATE 23503).
        /// Other database failures (connection loss, timeouts, ...) must not be reported as conflicts.
        /// </summary>
        public static bool IsForeignKeyViolation(this DbUpdateException ex) =>
            ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation };
    }
}
