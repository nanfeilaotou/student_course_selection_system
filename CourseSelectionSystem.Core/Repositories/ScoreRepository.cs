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

        // === 实验要求 10: 判断是否通过了先修课 ===
        public async Task<bool> HasPassedPreCourseAsync(string sno, string preCno)
        {
            if (string.IsNullOrEmpty(preCno)) return true; // 如果没有先修课，直接放行

            var sql = "SELECT GRADE FROM Score WHERE SNO = @SNO AND CNO = @PreCNO";
            var parameters = new SqlParameter[]
            {
                new SqlParameter("@SNO", sno),
                new SqlParameter("@PreCNO", preCno)
            };

            var dataTable = await _database.ExecuteQueryAsync(sql, parameters);
            if (dataTable.Rows.Count == 0) return false; // 根本没选这门课

            // 假设大于等于 60 分算通过
            int grade = Convert.ToInt32(dataTable.Rows[0]["GRADE"]);
            return grade >= 60;
        }

        // === 实验要求 4: 学院一键抽签 (这招极其好用) ===
        // capacity 是这门课的中签容量限制
        public async Task<int> ExecuteLotteryAsync(string cno, int capacity)
        {
            // 第一步：先把所有选了这门课的、且状态为 0 (待抽签) 的人，随机打乱，取前 N 名更新为 1 (已中签)
            // SQL Server 中的 ORDER BY NEWID() 是实现随机抽签的神器
            var sqlWin = @"
                UPDATE Score 
                SET SelectStatus = 1 
                WHERE SNO IN (
                    SELECT TOP (@Capacity) SNO 
                    FROM Score 
                    WHERE CNO = @CNO AND SelectStatus = 0 
                    ORDER BY NEWID()
                ) AND CNO = @CNO";

            var p1 = new SqlParameter[] {
                new SqlParameter("@CNO", cno),
                new SqlParameter("@Capacity", capacity)
            };
            await _database.ExecuteNonQueryAsync(sqlWin, p1);

            // 第二步：把剩下的状态还是 0 的人，全部更新为 2 (未中签)
            var sqlLose = "UPDATE Score SET SelectStatus = 2 WHERE CNO = @CNO AND SelectStatus = 0";
            var p2 = new SqlParameter[] { new SqlParameter("@CNO", cno) };
            await _database.ExecuteNonQueryAsync(sqlLose, p2);

            return 1; // 抽签完成
        }
    }
}