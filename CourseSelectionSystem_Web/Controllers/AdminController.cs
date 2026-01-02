// CourseSelectionSystem.Web/Controllers/AdminController.cs
using CourseSelectionSystem.Core.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Data;

namespace CourseSelectionSystem.Web.Controllers
{
    public class AdminController : Controller
    {
        private readonly Database _database;
        private const string AdminPassword = "123"; // 简单密码

        public AdminController(Database database)
        {
            _database = database;
        }

        // 管理员登录页面
        public IActionResult Login()
        {
            return View();
        }

        // 管理员登录验证
        [HttpPost]
        public IActionResult Login(string password)
        {
            if (password == AdminPassword)
            {
                HttpContext.Session.SetString("IsAdmin", "true");
                return RedirectToAction("Index");
            }
            else
            {
                TempData["ErrorMessage"] = "管理员密码错误！";
                return View();
            }
        }

        // 管理员主页
        public IActionResult Index()
        {
            if (!IsAdminLoggedIn())
            {
                return RedirectToAction("Login");
            }

            return View();
        }

        // 执行SQL查询
        [HttpPost]
        public async Task<IActionResult> ExecuteQuery(int queryNumber)
        {
            if (!IsAdminLoggedIn())
            {
                return Json(new { success = false, message = "请先登录管理员" });
            }

            try
            {
                // 特殊处理需要多条SQL语句的查询
                if (queryNumber == 9)
                {
                    return await ExecuteQuery9();
                }
                else if (queryNumber == 10)
                {
                    return await ExecuteQuery10();
                }

                // 其他单条SQL语句的查询
                string sql = "";
                string message = "";

                switch (queryNumber)
                {
                    case 1:
                        sql = "SELECT SNO, SNAME, YEAR(GETDATE()) - SAGE AS 出生年份 FROM Student";
                        message = "查询全体学生的学号、姓名和出生年份";
                        break;

                    case 2:
                        sql = "SELECT SDEPT, COUNT(*) AS 学生人数 FROM Student GROUP BY SDEPT ORDER BY 学生人数 DESC";
                        message = "查询每个系的学生总人数并按降序排列";
                        break;

                    case 3:
                        sql = @"SELECT s.SNO, c.CNAME, sc.GRADE 
                               FROM Score sc 
                               INNER JOIN Student s ON sc.SNO = s.SNO 
                               INNER JOIN Course c ON sc.CNO = c.CNO 
                               WHERE sc.CNO IN ('CS101', 'CS103')";
                        message = "查询选修了课程号为CS101或CS103的学生的学号、课程名和成绩";
                        break;

                    case 4:
                        sql = @"SELECT t.TNAME 
                               FROM Teacher t 
                               INNER JOIN Course c ON t.CNO = c.CNO 
                               INNER JOIN Score sc ON c.CNO = sc.CNO 
                               GROUP BY t.TNO, t.TNAME 
                               HAVING COUNT(DISTINCT sc.SNO) > 3";
                        message = "查询选修某课程的学生人数多于3人的教师姓名";
                        break;

                    case 5:
                        sql = @"SELECT SNAME, SDEPT 
                               FROM Student 
                               WHERE SNO NOT IN (SELECT DISTINCT SNO FROM Score WHERE GRADE > 0)";
                        message = "查询所有未选课程的学生姓名和所在系";
                        break;

                    case 6:
                        sql = @"SELECT 
                               s.SNAME as 学生姓名,
                               s1.CNO as 课程号,
                               s1.GRADE as 最高分
                           FROM Student s
                           INNER JOIN Score s1 ON s.SNO = s1.SNO
                           WHERE s1.GRADE = (
                               SELECT MAX(s2.GRADE)
                               FROM Score s2
                               WHERE s2.SNO = s.SNO
                               AND s2.GRADE > 0
                           )
                           AND s1.GRADE > 0
                           ORDER BY s.SNO";
                        message = "查询每个同学的课程成绩的最高分";
                        break;

                    case 7:
                        sql = @"SELECT DISTINCT t.TNAME 
                               FROM Teacher t 
                               INNER JOIN Course c ON t.CNO = c.CNO 
                               WHERE c.CNAME = '数据结构' OR c.CNO = 'CS132'";
                        message = "查询所有讲授数据结构课程的教师姓名";
                        break;

                    case 8:
                        sql = @"SELECT s.* 
                               FROM Student s 
                               INNER JOIN Score sc ON s.SNO = sc.SNO 
                               INNER JOIN Course c ON sc.CNO = c.CNO 
                               INNER JOIN Teacher t ON c.CNO = t.CNO 
                               WHERE t.TNAME = '李正科'";
                        message = "查询所有选修了李正科老师的课程的学生信息";
                        break;

                    case 11:
                        // 新增课程和教师
                        sql = @"
                            -- 添加新课程
                            IF NOT EXISTS (SELECT * FROM Course WHERE CNO = 'CS135')
                            BEGIN
                                INSERT INTO Course (CNO, CNAME, CTIME, CCREDIT) 
                                VALUES ('CS135', '微信小程序', 32, 2)
                            END;
                            
                            -- 添加新教师
                            IF NOT EXISTS (SELECT * FROM Teacher WHERE TNO = 'T140')
                            BEGIN
                                INSERT INTO Teacher (TNO, TNAME, TSEX, TDEPT, CNO) 
                                VALUES ('T140', '王成铜', '男', '计算机系', 'CS135')
                            END
                            ELSE
                            BEGIN
                                UPDATE Teacher SET CNO = 'CS135' WHERE TNO = 'T140'
                            END";
                        message = "已添加新课程和新教师";
                        break;

                    case 12:
                        // 查找并删除
                        sql = @"
                            SELECT * FROM Teacher WHERE TNAME LIKE '%成%';
                            
                            DELETE FROM Teacher WHERE TNAME LIKE '%成%'";
                        message = "已查找并删除所有名字中带'成'字的教师";
                        break;

                    default:
                        return Json(new { success = false, message = "无效的查询编号" });
                }

                // 执行SQL
                var dataTable = await _database.ExecuteQueryAsync(sql);

                // 将DataTable转换为HTML表格
                string htmlTable = ConvertDataTableToHtml(dataTable, message);

                return Json(new
                {
                    success = true,
                    message = message,
                    tableHtml = htmlTable
                });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = $"执行失败：{ex.Message}"
                });
            }
        }
        // 单独处理查询10
        private async Task<JsonResult> ExecuteQuery10()
        {
            try
            {
                // 删除视图（如果存在）
                string dropViewSql = "IF EXISTS (SELECT * FROM sys.views WHERE name = 'STUDENT_CS') DROP VIEW STUDENT_CS";
                await _database.ExecuteNonQueryAsync(dropViewSql);

                // 创建视图
                string createViewSql = "CREATE VIEW STUDENT_CS AS SELECT * FROM Student WHERE SDEPT = '计算机系'";
                await _database.ExecuteNonQueryAsync(createViewSql);

                // 更新成绩
                string updateGradeSql = @"
                UPDATE Score 
                SET GRADE = CASE WHEN GRADE + 5 > 100 THEN 100 ELSE GRADE + 5 END
                WHERE CNO = 'CS101' 
                AND SNO IN (SELECT SNO FROM STUDENT_CS)";
                await _database.ExecuteNonQueryAsync(updateGradeSql);

                // 验证结果
                var checkSql = "SELECT COUNT(*) as 更新人数 FROM Score WHERE CNO = 'CS101' AND GRADE > 0";
                var dataTable = await _database.ExecuteQueryAsync(checkSql);
                int updatedCount = Convert.ToInt32(dataTable.Rows[0][0]);

                return Json(new
                {
                    success = true,
                    message = $"已创建计算机系学生视图并更新{updatedCount}条成绩记录",
                    tableHtml = $"<div class='query-result'><h4>创建视图并更新成绩</h4><div class='no-data'>操作执行成功！视图已创建，共更新了{updatedCount}条成绩记录。</div></div>"
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"执行失败：{ex.Message}" });
            }
        }

        // 也可以类似处理查询9
        private async Task<JsonResult> ExecuteQuery9()
        {
            try
            {
                // 创建表
                string createTableSql = @"
                IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='S1' AND xtype='U')
                BEGIN
                    CREATE TABLE S1(
                        SNO CHAR(20) PRIMARY KEY,
                        SNAME NVARCHAR(20) NOT NULL,
                        SD NVARCHAR(50) NOT NULL,
                        SA INT NOT NULL
                    )
                END";
                await _database.ExecuteNonQueryAsync(createTableSql);

                // 清空表
                string clearTableSql = "DELETE FROM S1";
                await _database.ExecuteNonQueryAsync(clearTableSql);

                // 插入数据
                string insertDataSql = @"
                INSERT INTO S1 (SNO, SNAME, SD, SA)
                SELECT SNO, SNAME, SDEPT, SAGE 
                FROM Student 
                WHERE SDEPT = '计算机系'";
                await _database.ExecuteNonQueryAsync(insertDataSql);

                // 查看结果
                string checkSql = "SELECT * FROM S1";
                var dataTable = await _database.ExecuteQueryAsync(checkSql);

                string htmlTable = ConvertDataTableToHtml(dataTable, "S1表数据（计算机系学生）");

                return Json(new
                {
                    success = true,
                    message = "已创建表S1并插入计算机系学生数据",
                    tableHtml = htmlTable
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"执行失败：{ex.Message}" });
            }
        }


        // 退出管理员
        public IActionResult Logout()
        {
            HttpContext.Session.Remove("IsAdmin");
            return RedirectToAction("Login", "Account");
        }

        // 检查是否管理员登录
        private bool IsAdminLoggedIn()
        {
            return HttpContext.Session.GetString("IsAdmin") == "true";
        }

        // 将DataTable转换为HTML表格
        private string ConvertDataTableToHtml(DataTable dt, string title)
        {
            if (dt == null || dt.Rows.Count == 0)
            {
                return $"<div class='query-result'><h4>{title}</h4><div class='no-data'>无数据</div></div>";
            }

            var html = new System.Text.StringBuilder();
            html.Append($"<div class='query-result'><h4>{title}</h4>");
            html.Append($"<div class='row-count'>共 {dt.Rows.Count} 行数据</div>");
            html.Append("<table class='admin-table'>");

            // 表头
            html.Append("<thead><tr>");
            foreach (DataColumn col in dt.Columns)
            {
                html.Append($"<th>{col.ColumnName}</th>");
            }
            html.Append("</tr></thead>");

            // 数据行
            html.Append("<tbody>");
            foreach (DataRow row in dt.Rows)
            {
                html.Append("<tr>");
                foreach (DataColumn col in dt.Columns)
                {
                    html.Append($"<td>{row[col]}</td>");
                }
                html.Append("</tr>");
            }
            html.Append("</tbody></table></div>");

            return html.ToString();
        }
    }
}