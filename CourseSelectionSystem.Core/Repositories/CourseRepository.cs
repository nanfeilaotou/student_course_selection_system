// CourseSelectionSystem.Core/Repositories/CourseRepository.cs
using CourseSelectionSystem.Core.Data;
using CourseSelectionSystem.Core.Interfaces;
using CourseSelectionSystem.Core.Models;
using Microsoft.Data.SqlClient;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

namespace CourseSelectionSystem.Core.Repositories
{
    public class CourseRepository : ICourseRepository
    {
        private readonly Database _database;

        public CourseRepository(Database database)
        {
            _database = database;
        }

        public async Task<Course> GetCourseByIdAsync(string cno)
        {
            var sql = "SELECT * FROM Course WHERE CNO = @CNO";
            var parameters = new SqlParameter[]
            {
                new SqlParameter("@CNO", cno)
            };

            var dataTable = await _database.ExecuteQueryAsync(sql, parameters);
            if (dataTable.Rows.Count == 0)
                return null;

            var row = dataTable.Rows[0];
            return new Course
            {
                CNO = row["CNO"].ToString() ?? "",
                CNAME = row["CNAME"].ToString() ?? "",
                CTIME = (int)row["CTIME"],
                CCREDIT = (decimal)row["CCREDIT"]
            };
        }

        public async Task<List<Course>> GetAllCoursesAsync()
        {
            try
            {
                Console.WriteLine("开始查询所有课程...");
                var sql = "SELECT * FROM Course ORDER BY CNO";
                var dataTable = await _database.ExecuteQueryAsync(sql);
                Console.WriteLine($"查询到 {dataTable.Rows.Count} 条课程记录");

                var courses = new List<Course>();
                foreach (DataRow row in dataTable.Rows)
                {
                    courses.Add(new Course
                    {
                        CNO = row["CNO"].ToString() ?? "",
                        CNAME = row["CNAME"].ToString() ?? "",
                        CTIME = Convert.ToInt32(row["CTIME"]),
                        CCREDIT = Convert.ToDecimal(row["CCREDIT"])
                    });
                }

                return courses;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"查询课程时出错: {ex.Message}");
                return new List<Course>();
            }
        }

        public async Task<List<Course>> GetCoursesByCreditAsync(decimal minCredit, decimal maxCredit)
        {
            var sql = "SELECT * FROM Course WHERE CCREDIT >= @MinCredit AND CCREDIT <= @MaxCredit ORDER BY CNO";
            var parameters = new SqlParameter[]
            {
                new SqlParameter("@MinCredit", minCredit),
                new SqlParameter("@MaxCredit", maxCredit)
            };

            var dataTable = await _database.ExecuteQueryAsync(sql, parameters);
            var courses = new List<Course>();

            foreach (DataRow row in dataTable.Rows)
            {
                courses.Add(new Course
                {
                    CNO = row["CNO"].ToString() ?? "",
                    CNAME = row["CNAME"].ToString() ?? "",
                    CTIME = (int)row["CTIME"],
                    CCREDIT = (decimal)row["CCREDIT"]
                });
            }

            return courses;
        }

        public async Task<List<Course>> SearchCoursesAsync(string keyword)
        {
            var sql = "SELECT * FROM Course WHERE CNO LIKE @Keyword OR CNAME LIKE @Keyword ORDER BY CNO";
            var parameters = new SqlParameter[]
            {
                new SqlParameter("@Keyword", $"%{keyword}%")
            };

            var dataTable = await _database.ExecuteQueryAsync(sql, parameters);
            var courses = new List<Course>();

            foreach (DataRow row in dataTable.Rows)
            {
                courses.Add(new Course
                {
                    CNO = row["CNO"].ToString() ?? "",
                    CNAME = row["CNAME"].ToString() ?? "",
                    CTIME = (int)row["CTIME"],
                    CCREDIT = (decimal)row["CCREDIT"]
                });
            }

            return courses;
        }

        // 添加缺失的方法实现
        public async Task<List<Course>> GetAvailableCoursesForStudentAsync(string sno)
        {
            // 获取学生未选的课程
            // SQL: 从Course表中选择不在该学生Score表中的课程
            var sql = @"
                SELECT c.* 
                FROM Course c
                WHERE c.CNO NOT IN (
                    SELECT s.CNO 
                    FROM Score s 
                    WHERE s.SNO = @SNO
                )
                ORDER BY c.CNO";

            var parameters = new SqlParameter[]
            {
                new SqlParameter("@SNO", sno)
            };

            var dataTable = await _database.ExecuteQueryAsync(sql, parameters);
            var courses = new List<Course>();

            foreach (DataRow row in dataTable.Rows)
            {
                courses.Add(new Course
                {
                    CNO = row["CNO"].ToString() ?? "",
                    CNAME = row["CNAME"].ToString() ?? "",
                    CTIME = row["CTIME"] as int? ?? 0,
                    CCREDIT = row["CCREDIT"] as decimal? ?? 0
                });
            }

            return courses;
        }

        public async Task<int> AddCourseAsync(Course course)
        {
            var sql = @"INSERT INTO Course (CNO, CNAME, CTIME, CCREDIT) 
                       VALUES (@CNO, @CNAME, @CTIME, @CCREDIT)";

            var parameters = new SqlParameter[]
            {
                new SqlParameter("@CNO", course.CNO),
                new SqlParameter("@CNAME", course.CNAME),
                new SqlParameter("@CTIME", course.CTIME),
                new SqlParameter("@CCREDIT", course.CCREDIT)
            };

            return await _database.ExecuteNonQueryAsync(sql, parameters);
        }
    }
}