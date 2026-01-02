// CourseSelectionSystem.Core/Repositories/ScoreRepository.cs
using CourseSelectionSystem.Core.Data;
using CourseSelectionSystem.Core.Interfaces;
using CourseSelectionSystem.Core.Models;
using Microsoft.Data.SqlClient;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

namespace CourseSelectionSystem.Core.Repositories
{
    public class ScoreRepository : IScoreRepository
    {
        private readonly Database _database;

        public ScoreRepository(Database database)
        {
            _database = database;
        }

        public async Task<Score> GetScoreAsync(string sno, string cno)
        {
            var sql = "SELECT * FROM Score WHERE SNO = @SNO AND CNO = @CNO";
            var parameters = new SqlParameter[]
            {
                new SqlParameter("@SNO", sno),
                new SqlParameter("@CNO", cno)
            };

            var dataTable = await _database.ExecuteQueryAsync(sql, parameters);
            if (dataTable.Rows.Count == 0)
                return null;

            var row = dataTable.Rows[0];
            return new Score
            {
                SNO = row["SNO"].ToString() ?? "",
                CNO = row["CNO"].ToString() ?? "",
                GRADE = (int)row["GRADE"]
            };
        }

        public async Task<List<Score>> GetScoresByStudentAsync(string sno)
        {
            try
            {
                Console.WriteLine($"查询学生 {sno} 的成绩记录...");
                var sql = "SELECT * FROM Score WHERE SNO = @SNO";
                var parameters = new SqlParameter[]
                {
            new SqlParameter("@SNO", sno)
                };

                var dataTable = await _database.ExecuteQueryAsync(sql, parameters);
                Console.WriteLine($"学生 {sno} 有 {dataTable.Rows.Count} 条成绩记录");

                var scores = new List<Score>();
                foreach (DataRow row in dataTable.Rows)
                {
                    scores.Add(new Score
                    {
                        SNO = row["SNO"].ToString() ?? "",
                        CNO = row["CNO"].ToString() ?? "",
                        GRADE = Convert.ToInt32(row["GRADE"])
                    });
                }

                return scores;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"查询学生成绩时出错: {ex.Message}");
                return new List<Score>();
            }
        }

        public async Task<List<Score>> GetScoresByCourseAsync(string cno)
        {
            var sql = "SELECT * FROM Score WHERE CNO = @CNO";
            var parameters = new SqlParameter[]
            {
                new SqlParameter("@CNO", cno)
            };

            var dataTable = await _database.ExecuteQueryAsync(sql, parameters);
            var scores = new List<Score>();

            foreach (DataRow row in dataTable.Rows)
            {
                scores.Add(new Score
                {
                    SNO = row["SNO"].ToString() ?? "",
                    CNO = row["CNO"].ToString() ?? "",
                    GRADE = (int)row["GRADE"]
                });
            }

            return scores;
        }

        public async Task<int> AddOrUpdateScoreAsync(Score score)
        {
            // 检查是否已存在
            var existing = await GetScoreAsync(score.SNO, score.CNO);

            if (existing != null)
            {
                // 更新
                var sql = "UPDATE Score SET GRADE = @GRADE WHERE SNO = @SNO AND CNO = @CNO";
                var parameters = new SqlParameter[]
                {
                    new SqlParameter("@SNO", score.SNO),
                    new SqlParameter("@CNO", score.CNO),
                    new SqlParameter("@GRADE", score.GRADE)
                };

                return await _database.ExecuteNonQueryAsync(sql, parameters);
            }
            else
            {
                // 插入
                var sql = "INSERT INTO Score (SNO, CNO, GRADE) VALUES (@SNO, @CNO, @GRADE)";
                var parameters = new SqlParameter[]
                {
                    new SqlParameter("@SNO", score.SNO),
                    new SqlParameter("@CNO", score.CNO),
                    new SqlParameter("@GRADE", score.GRADE)
                };

                return await _database.ExecuteNonQueryAsync(sql, parameters);
            }
        }

        public async Task<int> DeleteScoreAsync(string sno, string cno)
        {
            var sql = "DELETE FROM Score WHERE SNO = @SNO AND CNO = @CNO";
            var parameters = new SqlParameter[]
            {
                new SqlParameter("@SNO", sno),
                new SqlParameter("@CNO", cno)
            };

            return await _database.ExecuteNonQueryAsync(sql, parameters);
        }

        public Task<List<CourseScoreInfo>> GetStudentCourseScoresAsync(string sno)
            => Task.FromResult(new List<CourseScoreInfo>());

        public Task<List<Course>> GetAvailableCoursesAsync(string sno)
            => Task.FromResult(new List<Course>());

        public Task<bool> CourseExistsAsync(string cno)
            => Task.FromResult(true);
    }
}