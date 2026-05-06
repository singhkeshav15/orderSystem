using System.Data;
using Microsoft.Data.SqlClient;

namespace OrderSystem.DataAccess
{
    /// <summary>
    /// Core abstraction for all database operations.
    /// Keeps ADO.NET plumbing out of repositories and services.
    /// </summary>
    public interface IDbExecutor
    {
        /// <summary>
        /// Executes a SELECT query and maps each row to type T.
        /// </summary>
        /// <typeparam name="T">The type to map each row to.</typeparam>
        /// <param name="sql">Parameterised SQL query string.</param>
        /// <param name="map">Mapping function from IDataReader → T.</param>
        /// <param name="parameters">Zero or more SqlParameters.</param>
        IEnumerable<T> Query<T>(string sql, Func<IDataReader, T> map, params SqlParameter[] parameters);

        /// <summary>
        /// Executes an INSERT / UPDATE / DELETE and returns rows affected.
        /// </summary>
        /// <param name="sql">Parameterised SQL command string.</param>
        /// <param name="parameters">Zero or more SqlParameters.</param>
        int Execute(string sql, params SqlParameter[] parameters);

        /// <summary>
        /// Executes a scalar INSERT with OUTPUT INSERTED.Id and returns the new identity value.
        /// </summary>
        /// <param name="sql">SQL command that returns a single scalar (e.g. the new PK).</param>
        /// <param name="parameters">Zero or more SqlParameters.</param>
        int ExecuteScalar(string sql, params SqlParameter[] parameters);
    }
}
