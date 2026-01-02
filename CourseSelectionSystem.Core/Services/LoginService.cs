// CourseSelectionSystem.Core/Services/LoginService.cs
using CourseSelectionSystem.Core.Data;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Threading.Tasks;

namespace CourseSelectionSystem.Core.Services
{
    public class LoginService
    {
        private readonly Database _database;

        public LoginService(Database database)
        {
            _database = database;
        }

        public async Task<UserInfo> ValidateLoginAsync(string userId, string role)
        {
            // 根据角色查询不同的表
            if (role == "Student")
            {
                return await ValidateStudentAsync(userId);
            }
            else if (role == "Teacher")
            {
                return await ValidateTeacherAsync(userId);
            }

            return null;
        }

        private async Task<UserInfo> ValidateStudentAsync(string studentId)
        {
            var sql = "SELECT SNO, SNAME, SDEPT FROM Student WHERE SNO = @StudentId";
            var parameters = new SqlParameter[]
            {
                new SqlParameter("@StudentId", studentId)
            };

            var dataTable = await _database.ExecuteQueryAsync(sql, parameters);
            if (dataTable.Rows.Count == 0)
                return null;

            var row = dataTable.Rows[0];
            return new UserInfo
            {
                UserId = row["SNO"].ToString() ?? "",
                UserName = row["SNAME"].ToString() ?? "",
                Department = row["SDEPT"].ToString() ?? "",
                Role = "Student"
            };
        }

        private async Task<UserInfo> ValidateTeacherAsync(string teacherId)
        {
            var sql = "SELECT TNO, TNAME, TDEPT FROM Teacher WHERE TNO = @TeacherId";
            var parameters = new SqlParameter[]
            {
                new SqlParameter("@TeacherId", teacherId)
            };

            var dataTable = await _database.ExecuteQueryAsync(sql, parameters);
            if (dataTable.Rows.Count == 0)
                return null;

            var row = dataTable.Rows[0];
            return new UserInfo
            {
                UserId = row["TNO"].ToString() ?? "",
                UserName = row["TNAME"].ToString() ?? "",
                Department = row["TDEPT"].ToString() ?? "",
                Role = "Teacher"
            };
        }
    }

    public class UserInfo
    {
        public string UserId { get; set; } = "";
        public string UserName { get; set; } = "";
        public string Department { get; set; } = "";
        public string Role { get; set; } = "";
    }
}