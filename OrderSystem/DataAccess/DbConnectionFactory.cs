using Microsoft.Data.SqlClient;

namespace OrderSystem.DataAccess
{
    /// <summary>
    /// Manages creation of SqlConnection instances.
    /// Swap the connection string here to point at any SQL Server / LocalDB instance.
    /// </summary>
    public class DbConnectionFactory
    {
        private readonly string _connectionString;

        public DbConnectionFactory(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new ArgumentNullException(nameof(connectionString), "Connection string cannot be empty.");

            _connectionString = connectionString;
        }

        /// <summary>Returns a new (unopened) SqlConnection.</summary>
        public SqlConnection CreateConnection() => new SqlConnection(_connectionString);
    }
}
