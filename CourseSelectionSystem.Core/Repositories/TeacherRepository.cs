// CourseSelectionSystem.Core/Repositories/TeacherRepository.cs
using CourseSelectionSystem.Core.Data;
using CourseSelectionSystem.Core.Interfaces;
using CourseSelectionSystem.Core.Models;
using Microsoft.Data.SqlClient;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

namespace CourseSelectionSystem.Core.Repositories
{
    public class TeacherRepository : ITeacherRepository
    {
        private readonly Database _database;

        public TeacherRepository(Database database)
        {
            _database = database;
        }

        private Teacher MapDataRowToTeacher(DataRow row)
        {
            return new Teacher
            {
                TNO = row["TNO"].ToString() ?? "",
                TNAME = row["TNAME"].ToString() ?? "",
                TSEX = row["TSEX"].ToString() ?? "",
                TDEPT = row["TDEPT"].ToString() ?? "",
                CNO = row["CNO"]?.ToString() ?? ""
            };
        }

        public async Task<Teacher> GetTeacherByIdAsync(string tno)
        {
            var sql = "SELECT * FROM Teacher WHERE TNO = @TNO";
            var parameters = new SqlParameter[]
            {
                new SqlParameter("@TNO", tno)
            };

            var dataTable = await _database.ExecuteQueryAsync(sql, parameters);
            if (dataTable.Rows.Count == 0)
                return null;

            return MapDataRowToTeacher(dataTable.Rows[0]);
        }

        public async Task<List<Teacher>> GetAllTeachersAsync()
        {
            var sql = "SELECT * FROM Teacher ORDER BY TNO";
            var dataTable = await _database.ExecuteQueryAsync(sql);

            var teachers = new List<Teacher>();
            foreach (DataRow row in dataTable.Rows)
            {
                teachers.Add(MapDataRowToTeacher(row));
            }
            return teachers;
        }

        public async Task<Teacher> GetTeacherByCourseAsync(string cno)
        {
            var sql = "SELECT * FROM Teacher WHERE CNO = @CNO";
            var parameters = new SqlParameter[]
            {
                new SqlParameter("@CNO", cno)
            };

            var dataTable = await _database.ExecuteQueryAsync(sql, parameters);
            if (dataTable.Rows.Count == 0)
                return null;

            return MapDataRowToTeacher(dataTable.Rows[0]);
        }

        // 获取教师所教课程的所有学生成绩
        public async Task<List<TeacherStudentInfo>> GetTeacherCourseStudentsAsync(string tno)
        {
            var sql = @"
                SELECT s.SNO, s.SNAME, s.SSEX, s.SDEPT, sc.CNO, c.CNAME, sc.GRADE, c.CCREDIT
                FROM Teacher t
                INNER JOIN Course c ON t.CNO = c.CNO
                INNER JOIN Score sc ON c.CNO = sc.CNO
                INNER JOIN Student s ON sc.SNO = s.SNO
                WHERE t.TNO = @TNO
                ORDER BY s.SNO";

            var parameters = new SqlParameter[]
            {
                new SqlParameter("@TNO", tno)
            };

            var dataTable = await _database.ExecuteQueryAsync(sql, parameters);
            var studentScores = new List<TeacherStudentInfo>();

            foreach (DataRow row in dataTable.Rows)
            {
                studentScores.Add(new TeacherStudentInfo
                {
                    SNO = row["SNO"].ToString() ?? "",
                    SNAME = row["SNAME"].ToString() ?? "",
                    SSEX = row["SSEX"].ToString() ?? "",
                    SDEPT = row["SDEPT"].ToString() ?? "",
                    CNO = row["CNO"].ToString() ?? "",
                    CNAME = row["CNAME"].ToString() ?? "",
                    GRADE = row["GRADE"] as int? ?? 0,
                    CCREDIT = row["CCREDIT"] as decimal? ?? 0
                });
            }

            return studentScores;
        }
    }
}