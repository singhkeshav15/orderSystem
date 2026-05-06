using System.Data;
using Microsoft.Data.SqlClient;

namespace OrderSystem.DataAccess
{
    /// <summary>
    /// ADO.NET implementation of IDbExecutor.
    /// 
    /// Design decisions:
    ///  - Opens and closes a connection per call (simple, safe for low-to-mid concurrency).
    ///  - Uses SqlParameter to prevent SQL injection.
    ///  - Does NOT use any ORM — raw SqlCommand only.
    /// </summary>
    public class SqlDbExecutor : IDbExecutor
    {
        private readonly DbConnectionFactory _factory;

        public SqlDbExecutor(DbConnectionFactory factory)
        {
            _factory = factory ?? throw new ArgumentNullException(nameof(factory));
        }

        // ── Query (SELECT) ─────────────────────────────────────────────────────────

        /// <inheritdoc/>
        public IEnumerable<T> Query<T>(string sql, Func<IDataReader, T> map, params SqlParameter[] parameters)
        {
            var results = new List<T>();

            using var connection = _factory.CreateConnection();
            connection.Open();

            using var command = BuildCommand(connection, sql, parameters);
            using var reader  = command.ExecuteReader();

            while (reader.Read())
                results.Add(map(reader));

            return results;
        }

        // ── Execute (INSERT / UPDATE / DELETE) ─────────────────────────────────────

        /// <inheritdoc/>
        public int Execute(string sql, params SqlParameter[] parameters)
        {
            using var connection = _factory.CreateConnection();
            connection.Open();

            using var command = BuildCommand(connection, sql, parameters);
            return command.ExecuteNonQuery();
        }

        // ── ExecuteScalar (INSERT … OUTPUT INSERTED.Id) ────────────────────────────

        /// <inheritdoc/>
        public int ExecuteScalar(string sql, params SqlParameter[] parameters)
        {
            using var connection = _factory.CreateConnection();
            connection.Open();

            using var command = BuildCommand(connection, sql, parameters);
            var result = command.ExecuteScalar();

            return result == null ? 0 : Convert.ToInt32(result);
        }

        // ── Shared helper ──────────────────────────────────────────────────────────

        /// <summary>
        /// Builds a SqlCommand with the given SQL text and parameters attached.
        /// </summary>
        private static SqlCommand BuildCommand(SqlConnection connection, string sql, SqlParameter[] parameters)
        {
            var command = new SqlCommand(sql, connection)
            {
                CommandType    = CommandType.Text,
                CommandTimeout = 30   // seconds
            };

            // Attach all parameters safely — prevents SQL injection
            if (parameters != null && parameters.Length > 0)
                command.Parameters.AddRange(parameters);

            return command;
        }
    }
}
