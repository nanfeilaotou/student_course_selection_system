// CourseSelectionSystem.Core/Data/Database.cs
using System.Data;
using Microsoft.Data.SqlClient;
using System.Threading.Tasks;

namespace CourseSelectionSystem.Core.Data
{
    public class Database
    {
        private readonly string _connectionString;

        public Database(string connectionString)
        {
            _connectionString = connectionString;
        }

        private async Task<SqlConnection> GetOpenConnectionAsync()
        {
            var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();
            return connection;
        }

        private async Task<T> ExecuteCoreAsync<T>(
            string sql, 
            SqlParameter[]? parameters, 
            Func<SqlCommand, Task<T>> func)
        {
            using var connection = await GetOpenConnectionAsync();
            using var command = new SqlCommand(sql, connection);
            
            if (parameters != null) 
                command.Parameters.AddRange(parameters);

            return await func(command);
        }

        // 执行非查询操作（INSERT, UPDATE, DELETE）
        public async Task<int> ExecuteNonQueryAsync(string sql, params SqlParameter[]? parameters)
        {
            return await ExecuteCoreAsync(sql, parameters, async (command) => 
            { 
                return await command.ExecuteNonQueryAsync(); 
            });
        }

        // 执行查询并返回DataTable
        public async Task<DataTable> ExecuteQueryAsync(string sql, params SqlParameter[]? parameters)
        {
            return await ExecuteCoreAsync(sql, parameters, (command) =>
            {
                using var adapter = new SqlDataAdapter(command);
                DataTable dataTable = new DataTable();
                adapter.Fill(dataTable);
                return Task.FromResult(dataTable);
            });
        }

        // 执行存储过程
        public async Task<DataTable> ExecuteProcedureAsync(string procedureName, params SqlParameter[]? parameters)
        {
            return await ExecuteCoreAsync(procedureName, parameters, (command) =>
            {
                command.CommandType = CommandType.StoredProcedure;
                using var adapter = new SqlDataAdapter(command);
                DataTable dataTable = new DataTable();
                adapter.Fill(dataTable);
                return Task.FromResult(dataTable);
            });
        }

        // 执行标量查询
        public async Task<object> ExecuteScalarAsync(string sql, params SqlParameter[]? parameters)
        {
            return await ExecuteCoreAsync(sql, parameters, async (command) =>
            {
                return await command.ExecuteScalarAsync();
            });
        }

        // 执行查询并返回SqlDataReader（注意：需要手动关闭连接）
        public async Task<SqlDataReader> ExecuteReaderAsync(string sql, params SqlParameter[]? parameters)
        {
            var connection = await GetOpenConnectionAsync();
            using var command = new SqlCommand(sql, connection);
            
            if (parameters != null)
                command.Parameters.AddRange(parameters);

            // 注意：这里返回SqlDataReader后，调用者需要负责关闭连接
            return await command.ExecuteReaderAsync(CommandBehavior.CloseConnection);
        }
    }
}