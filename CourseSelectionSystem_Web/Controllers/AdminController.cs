using CourseSelectionSystem.Core.Data;
using CourseSelectionSystem.Web.Configuration;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

namespace CourseSelectionSystem.Web.Controllers
{
    public class AdminController : Controller
    {
        private readonly Database _database;
        private readonly AdminCredentialsOptions _credentials;

        public AdminController(
            Database database,
            IOptions<AdminCredentialsOptions> credentials)
        {
            _database = database;
            _credentials = credentials.Value;
        }

        private bool IsAdminLoggedIn()
        {
            return HttpContext.Session.GetString("IsAdmin") == "true";
        }

        [HttpGet]
        public IActionResult Login() => View();

        [HttpPost]
        public async Task<IActionResult> Login(string adminType, string adminId, string password)
        {
            try
            {
                if (adminType == "SystemAdmin")
                {
                    if (PasswordMatches(password, _credentials.SystemAdminPassword))
                    {
                        HttpContext.Session.SetString("IsAdmin", "true");
                        HttpContext.Session.SetString("AdminRole", "SystemAdmin");
                        HttpContext.Session.SetString("UserName", "总系统管理员");
                        HttpContext.Session.SetString("Department", "全校各院系");
                        return RedirectToAction("Index");
                    }
                    TempData["ErrorMessage"] = "系统管理员超级密钥验证失败！";
                    return View();
                }
                else
                {
                    if (string.IsNullOrWhiteSpace(adminId) ||
                        !PasswordMatches(password, _credentials.CollegeAdminPassword))
                    {
                        TempData["ErrorMessage"] = "学院管理员凭证或密码不正确！";
                        return View();
                    }

                    var sql = "SELECT TNAME, TDEPT FROM Teacher WHERE RTRIM(TNO) = RTRIM(@TNO)";
                    var dt = await _database.ExecuteQueryAsync(sql, new SqlParameter("@TNO", adminId.Trim()));

                    if (dt != null && dt.Rows.Count > 0)
                    {
                        HttpContext.Session.SetString("IsAdmin", "true");
                        HttpContext.Session.SetString("AdminRole", "CollegeAdmin");
                        HttpContext.Session.SetString("AdminId", adminId.Trim());
                        HttpContext.Session.SetString("UserName", dt.Rows[0]["TNAME"].ToString() + " (教务长)");
                        HttpContext.Session.SetString("Department", dt.Rows[0]["TDEPT"].ToString());
                        return RedirectToAction("Index");
                    }
                    TempData["ErrorMessage"] = "未能在编制内检索到该学院管理员的教务工号！";
                    return View();
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"认证异常: {ex.Message}";
                return View();
            }
        }

        private static bool PasswordMatches(string? supplied, string configured) =>
            !string.IsNullOrWhiteSpace(configured) &&
            string.Equals(supplied, configured, StringComparison.Ordinal);


        [HttpGet]
        public IActionResult Index()
        {
            if (!IsAdminLoggedIn()) return RedirectToAction("Login");
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> GetAdminChartData()
        {
            if (!IsAdminLoggedIn()) return Unauthorized();
            string role = HttpContext.Session.GetString("AdminRole");
            string dept = HttpContext.Session.GetString("Department");
            string sql;
            List<SqlParameter> parameters = new List<SqlParameter>();

            if (role == "SystemAdmin")
            {
                sql = @"SELECT RTRIM(c.CNAME) AS CNAME, COUNT(s.SNO) AS StudentCount 
                        FROM Course c 
                        INNER JOIN Score s ON RTRIM(c.CNO) = RTRIM(s.CNO) AND s.SelectStatus = 0
                        GROUP BY c.CNO, c.CNAME HAVING COUNT(s.SNO) > 0";
            }
            else
            {
                sql = @"SELECT RTRIM(c.CNAME) AS CNAME, COUNT(s.SNO) AS StudentCount 
                        FROM Course c 
                        INNER JOIN Teacher t ON RTRIM(c.CNO) = RTRIM(t.CNO)
                        INNER JOIN Score s ON RTRIM(c.CNO) = RTRIM(s.CNO) AND s.SelectStatus = 0
                        WHERE RTRIM(t.TDEPT) = RTRIM(@Dept)
                        GROUP BY c.CNO, c.CNAME HAVING COUNT(s.SNO) > 0";
                parameters.Add(new SqlParameter("@Dept", dept));
            }

            DataTable dt = await _database.ExecuteQueryAsync(sql, parameters.ToArray());
            var labels = new List<string>();
            var values = new List<int>();
            foreach (DataRow row in dt.Rows)
            {
                labels.Add(row["CNAME"].ToString());
                values.Add(Convert.ToInt32(row["StudentCount"]));
            }
            return Json(new { labels = labels, values = values });
        }

        // ==================== 学生学籍维护 (CRUD) ====================
        [HttpGet]
        public async Task<IActionResult> StudentManage(string searchKey)
        {
            if (!IsAdminLoggedIn()) return RedirectToAction("Login");
            string role = HttpContext.Session.GetString("AdminRole");
            string dept = HttpContext.Session.GetString("Department");

            string sql = "SELECT SNO, SNAME, SSEX, SAGE, SDEPT FROM Student WHERE 1=1";
            List<SqlParameter> p = new List<SqlParameter>();

            if (role == "CollegeAdmin")
            {
                sql += " AND RTRIM(SDEPT) = RTRIM(@Dept)";
                p.Add(new SqlParameter("@Dept", dept));
            }
            if (!string.IsNullOrEmpty(searchKey))
            {
                sql += " AND (RTRIM(SNO) LIKE @Search OR SNAME LIKE @Search)";
                p.Add(new SqlParameter("@Search", $"%{searchKey.Trim()}%"));
            }

            DataTable dt = await _database.ExecuteQueryAsync(sql, p.ToArray());
            ViewBag.SearchKey = searchKey;
            return View(dt);
        }

        [HttpPost]
        public async Task<IActionResult> AddStudent(string sno, string sname, string ssex, int sage, string sdept)
        {
            if (!IsAdminLoggedIn()) return Unauthorized();
            try
            {
                string sql = "INSERT INTO Student (SNO, SNAME, SSEX, SAGE, SDEPT) VALUES (@SNO, @SNAME, @SSEX, @SAGE, @SDEPT)";
                await _database.ExecuteNonQueryAsync(sql, new SqlParameter("@SNO", sno.Trim()), new SqlParameter("@SNAME", sname), new SqlParameter("@SSEX", ssex), new SqlParameter("@SAGE", sage), new SqlParameter("@SDEPT", sdept));
                TempData["SuccessMessage"] = "成功建立该生学籍学信档案！";
            }
            catch (Exception ex) { TempData["ErrorMessage"] = "新增失败：" + ex.Message; }
            return RedirectToAction("StudentManage");
        }

        [HttpPost]
        public async Task<IActionResult> DeleteStudent(string sno)
        {
            if (!IsAdminLoggedIn()) return Unauthorized();
            try
            {
                await _database.ExecuteNonQueryAsync("DELETE FROM Student WHERE RTRIM(SNO) = RTRIM(@SNO)", new SqlParameter("@SNO", sno.Trim()));
                TempData["SuccessMessage"] = "该学籍档案已被安全销户移除！";
            }
            catch (Exception ex) { TempData["ErrorMessage"] = "注销失败，可能存在活跃选课约束关系：" + ex.Message; }
            return RedirectToAction("StudentManage");
        }

        // ==================== 教师编制维护 (CRUD) - 核心修复 ====================
        [HttpGet]
        public async Task<IActionResult> TeacherManage(string searchKey)
        {
            if (!IsAdminLoggedIn()) return RedirectToAction("Login");
            string role = HttpContext.Session.GetString("AdminRole");
            string dept = HttpContext.Session.GetString("Department");

            string sql = "SELECT TNO, TNAME, TSEX, TDEPT, CNO FROM Teacher WHERE 1=1";
            List<SqlParameter> p = new List<SqlParameter>();

            if (role == "CollegeAdmin")
            {
                sql += " AND RTRIM(TDEPT) = RTRIM(@Dept)";
                p.Add(new SqlParameter("@Dept", dept));
            }
            if (!string.IsNullOrEmpty(searchKey))
            {
                sql += " AND (RTRIM(TNO) LIKE @Search OR TNAME LIKE @Search)";
                p.Add(new SqlParameter("@Search", $"%{searchKey.Trim()}%"));
            }

            DataTable dt = await _database.ExecuteQueryAsync(sql, p.ToArray());
            ViewBag.SearchKey = searchKey;
            return View(dt);
        }

        [HttpPost]
        public async Task<IActionResult> AddTeacher(string tno, string tname, string tsex, string tdept, string cno)
        {
            if (!IsAdminLoggedIn()) return Unauthorized();
            try
            {
                // 核心修复点：防外键爆破检验。如果输入了主讲课程，必须先检验该课程是否存在于库中
                if (!string.IsNullOrWhiteSpace(cno))
                {
                    var checkDt = await _database.ExecuteQueryAsync("SELECT CNO FROM Course WHERE RTRIM(CNO) = RTRIM(@CNO)", new SqlParameter("@CNO", cno.Trim()));
                    if (checkDt == null || checkDt.Rows.Count == 0)
                    {
                        TempData["ErrorMessage"] = $"录入失败：系统培养方案中未包含代码为 [{cno.Trim()}] 的课程！请先开设该课程。";
                        return RedirectToAction("TeacherManage");
                    }
                }

                string sql = "INSERT INTO Teacher (TNO, TNAME, TSEX, TDEPT, CNO) VALUES (@TNO, @TNAME, @TSEX, @TDEPT, @CNO)";
                await _database.ExecuteNonQueryAsync(sql,
                    new SqlParameter("@TNO", tno.Trim()),
                    new SqlParameter("@TNAME", tname),
                    new SqlParameter("@TSEX", tsex),
                    new SqlParameter("@TDEPT", tdept),
                    new SqlParameter("@CNO", string.IsNullOrWhiteSpace(cno) ? (object)DBNull.Value : cno.Trim()));

                TempData["SuccessMessage"] = "成功建立新教师编制档案及授课映射关系！";
            }
            catch (Exception ex) { TempData["ErrorMessage"] = "录入异常：" + ex.Message; }
            return RedirectToAction("TeacherManage");
        }

        [HttpPost]
        public async Task<IActionResult> DeleteTeacher(string tno)
        {
            if (!IsAdminLoggedIn()) return Unauthorized();
            try
            {
                await _database.ExecuteNonQueryAsync("DELETE FROM Teacher WHERE RTRIM(TNO) = RTRIM(@TNO)", new SqlParameter("@TNO", tno.Trim()));
                TempData["SuccessMessage"] = "教师档案已被安全移除！";
            }
            catch (Exception ex) { TempData["ErrorMessage"] = "注销失败：" + ex.Message; }
            return RedirectToAction("TeacherManage");
        }

        // ==================== 课程大纲维护 (CRUD) - 核心修复 ====================
        [HttpGet]
        public async Task<IActionResult> CourseManage(string searchKey)
        {
            if (!IsAdminLoggedIn()) return RedirectToAction("Login");
            string role = HttpContext.Session.GetString("AdminRole");
            string dept = HttpContext.Session.GetString("Department");

            // 1. 查询课程方案
            string sql = "SELECT DISTINCT c.CNO, c.CNAME, c.CTIME, c.CCREDIT, c.PreCNO, c.Description, t.TNO, t.TNAME FROM Course c LEFT JOIN Teacher t ON RTRIM(c.CNO) = RTRIM(t.CNO) ";
            List<SqlParameter> p = new List<SqlParameter>();

            if (role == "CollegeAdmin")
            {
                sql = @"SELECT DISTINCT c.CNO, c.CNAME, c.CTIME, c.CCREDIT, c.PreCNO, c.Description, t.TNO, t.TNAME 
                        FROM Course c 
                        INNER JOIN Teacher t ON RTRIM(c.CNO) = RTRIM(t.CNO) WHERE RTRIM(t.TDEPT) = RTRIM(@Dept) ";
                p.Add(new SqlParameter("@Dept", dept));
            }
            else { sql += " WHERE 1=1 "; }

            if (!string.IsNullOrEmpty(searchKey))
            {
                sql += " AND (RTRIM(c.CNO) LIKE @Search OR c.CNAME LIKE @Search)";
                p.Add(new SqlParameter("@Search", $"%{searchKey.Trim()}%"));
            }

            DataTable dt = await _database.ExecuteQueryAsync(sql, p.ToArray());
            ViewBag.SearchKey = searchKey;

            // 2. 核心补全：查出全校所有教师，供前端下拉单选，实现开课绑定
            // 【修正】：把 CNO 也查出来，用于前端判断该老师是否已有任教科目
            string teacherSql = "SELECT TNO, TNAME, TDEPT, CNO FROM Teacher";
            if (role == "CollegeAdmin")
            {
                teacherSql += " WHERE RTRIM(TDEPT) = RTRIM('" + dept.Replace("'", "''") + "')";
            }
            ViewBag.Teachers = await _database.ExecuteQueryAsync(teacherSql);

            return View(dt);
        }

        [HttpPost]
        public async Task<IActionResult> AddCourse(string cno, string cname, int ctime, decimal ccredit, string preCno, string description, string tno)
        {
            if (!IsAdminLoggedIn()) return Unauthorized();
            try
            {
                if (!string.IsNullOrWhiteSpace(preCno))
                {
                    var checkPre = await _database.ExecuteQueryAsync("SELECT CNO FROM Course WHERE RTRIM(CNO) = RTRIM(@CNO)", new SqlParameter("@CNO", preCno.Trim()));
                    if (checkPre == null || checkPre.Rows.Count == 0)
                    {
                        TempData["ErrorMessage"] = $"录入失败：您指定的先修课程 [{preCno.Trim()}] 不存在！";
                        return RedirectToAction("CourseManage");
                    }
                }

                // 写入 Course 表
                string sql = "INSERT INTO Course (CNO, CNAME, CTIME, CCREDIT, PreCNO, Description) VALUES (@CNO, @CNAME, @CTIME, @CCREDIT, @PreCNO, @Description)";
                await _database.ExecuteNonQueryAsync(sql,
                    new SqlParameter("@CNO", cno.Trim()), new SqlParameter("@CNAME", cname),
                    new SqlParameter("@CTIME", ctime), new SqlParameter("@CCREDIT", ccredit),
                    new SqlParameter("@PreCNO", string.IsNullOrWhiteSpace(preCno) ? (object)DBNull.Value : preCno.Trim()),
                    new SqlParameter("@Description", string.IsNullOrWhiteSpace(description) ? (object)DBNull.Value : description));

                // 核心解耦绑定：如果选择了教师，则反向更新该教师的 CNO 字段，使其出现在选课网络中
                if (!string.IsNullOrEmpty(tno))
                {
                    await _database.ExecuteNonQueryAsync("UPDATE Teacher SET CNO = @CNO WHERE RTRIM(TNO) = RTRIM(@TNO)",
                        new SqlParameter("@CNO", cno.Trim()), new SqlParameter("@TNO", tno.Trim()));
                }

                TempData["SuccessMessage"] = "新课程方案开设成功，并已成功指派任课教师！";
            }
            catch (Exception ex) { TempData["ErrorMessage"] = "方案增设失败：" + ex.Message; }
            return RedirectToAction("CourseManage");
        }

        [HttpPost]
        public async Task<IActionResult> DeleteCourse(string cno)
        {
            if (!IsAdminLoggedIn()) return Unauthorized();
            try
            {
                await _database.ExecuteNonQueryAsync("DELETE FROM Course WHERE RTRIM(CNO) = RTRIM(@CNO)", new SqlParameter("@CNO", cno.Trim()));
                TempData["SuccessMessage"] = "所选课程大纲方案已被安全下线移除！";
            }
            catch (Exception ex) { TempData["ErrorMessage"] = "解绑失败：" + ex.Message; }
            return RedirectToAction("CourseManage");
        }

        // ==================== 选课成绩综合大表与大抽签 ====================
        [HttpGet]
        public async Task<IActionResult> SelectManage(string searchKey)
        {
            if (!IsAdminLoggedIn()) return RedirectToAction("Login");
            string role = HttpContext.Session.GetString("AdminRole");
            string dept = HttpContext.Session.GetString("Department");

            string sql = @"
                SELECT s.SNO, st.SNAME, s.CNO, c.CNAME, s.TNO, t.TNAME, s.SelectStatus, s.GRADE 
                FROM Score s
                INNER JOIN Student st ON RTRIM(s.SNO) = RTRIM(st.SNO)
                INNER JOIN Course c ON RTRIM(s.CNO) = RTRIM(c.CNO)
                INNER JOIN Teacher t ON RTRIM(s.TNO) = RTRIM(t.TNO)
                WHERE 1=1 ";

            List<SqlParameter> p = new List<SqlParameter>();
            if (role == "CollegeAdmin")
            {
                sql += " AND RTRIM(t.TDEPT) = RTRIM(@Dept) ";
                p.Add(new SqlParameter("@Dept", dept));
            }
            if (!string.IsNullOrEmpty(searchKey))
            {
                sql += " AND (RTRIM(s.SNO) LIKE @Search OR st.SNAME LIKE @Search OR c.CNAME LIKE @Search) ";
                p.Add(new SqlParameter("@Search", $"%{searchKey.Trim()}%"));
            }
            sql += " ORDER BY s.SelectStatus ASC, s.CNO, s.SNO";

            DataTable dt = await _database.ExecuteQueryAsync(sql, p.ToArray());
            ViewBag.SearchKey = searchKey;
            return View(dt);
        }

        [HttpPost]
        public async Task<IActionResult> ExecuteLottery(string cno, string tno, int capacity)
        {
            if (!IsAdminLoggedIn()) return Unauthorized();
            if (HttpContext.Session.GetString("AdminRole") == "SystemAdmin")
            {
                TempData["ErrorMessage"] = "越权拦截：系统最高管理员仅可审计大表，大抽签请换至对应学院教务长账号执行！";
                return RedirectToAction("SelectManage");
            }

            try
            {
                string sqlWait = "SELECT SNO FROM Score WHERE RTRIM(CNO) = RTRIM(@CNO) AND RTRIM(TNO) = RTRIM(@TNO) AND SelectStatus = 0";
                DataTable dtWait = await _database.ExecuteQueryAsync(sqlWait, new SqlParameter("@CNO", cno.Trim()), new SqlParameter("@TNO", tno.Trim()));

                if (dtWait.Rows.Count == 0) { TempData["ErrorMessage"] = "当前科目队列中无等待抽签的学生！"; return RedirectToAction("SelectManage"); }

                var snoList = new List<string>();
                foreach (DataRow row in dtWait.Rows) snoList.Add(row["SNO"].ToString().Trim());

                var rng = new Random();
                int n = snoList.Count;
                while (n > 1) { n--; int k = rng.Next(n + 1); var value = snoList[k]; snoList[k] = snoList[n]; snoList[n] = value; }

                for (int i = 0; i < snoList.Count; i++)
                {
                    int newStatus = (i < capacity) ? 1 : 2;
                    await _database.ExecuteNonQueryAsync("UPDATE Score SET SelectStatus = @Status WHERE RTRIM(SNO)=RTRIM(@SNO) AND RTRIM(CNO)=RTRIM(@CNO) AND RTRIM(TNO)=RTRIM(@TNO)",
                        new SqlParameter("@Status", newStatus), new SqlParameter("@SNO", snoList[i]), new SqlParameter("@CNO", cno.Trim()), new SqlParameter("@TNO", tno.Trim()));
                }
                TempData["SuccessMessage"] = $"盲抽摇号分发完毕！共 {snoList.Count} 人参与，{Math.Min(capacity, snoList.Count)} 人顺利中签。";
            }
            catch (Exception ex) { TempData["ErrorMessage"] = "大抽签内核闪退：" + ex.Message; }
            return RedirectToAction("SelectManage");
        }

        [HttpPost]
        public async Task<IActionResult> UpdateGrade(string sno, string cno, string tno, int grade)
        {
            if (!IsAdminLoggedIn()) return Unauthorized();
            try
            {
                string sql = "UPDATE Score SET GRADE = @Grade WHERE RTRIM(SNO)=RTRIM(@SNO) AND RTRIM(CNO)=RTRIM(@CNO) AND RTRIM(TNO)=RTRIM(@TNO)";
                await _database.ExecuteNonQueryAsync(sql, new SqlParameter("@Grade", grade), new SqlParameter("@SNO", sno.Trim()), new SqlParameter("@CNO", cno.Trim()), new SqlParameter("@TNO", tno.Trim()));
                TempData["SuccessMessage"] = "已激活高级教务签章，成绩强制改写修正完成！";
            }
            catch (Exception ex) { TempData["ErrorMessage"] = "改分覆写失败：" + ex.Message; }
            return RedirectToAction("SelectManage");
        }

        [HttpPost]
        public async Task<IActionResult> DeleteScore(string sno, string cno, string tno)
        {
            if (!IsAdminLoggedIn()) return Unauthorized();
            try { await _database.ExecuteNonQueryAsync("DELETE FROM Score WHERE RTRIM(SNO)=RTRIM(@SNO) AND RTRIM(CNO)=RTRIM(@CNO) AND RTRIM(TNO)=RTRIM(@TNO)", new SqlParameter("@SNO", sno.Trim()), new SqlParameter("@CNO", cno.Trim()), new SqlParameter("@TNO", tno.Trim())); TempData["SuccessMessage"] = "该选课记录及对应分数痕迹已被完全注销清除！"; }
            catch (Exception ex) { TempData["ErrorMessage"] = "注销失败：" + ex.Message; }
            return RedirectToAction("SelectManage");
        }

        // ==================== 三大实体底层强行修改 (Update) 引擎 ====================

        // 1. 修改学生学籍
        [HttpPost]
        public async Task<IActionResult> UpdateStudent(string sno, string sname, string ssex, int sage, string sdept)
        {
            if (!IsAdminLoggedIn()) return Unauthorized();
            try
            {
                string sql = "UPDATE Student SET SNAME = @SNAME, SSEX = @SSEX, SAGE = @SAGE, SDEPT = @SDEPT WHERE RTRIM(SNO) = RTRIM(@SNO)";
                await _database.ExecuteNonQueryAsync(sql,
                    new SqlParameter("@SNO", sno.Trim()), new SqlParameter("@SNAME", sname),
                    new SqlParameter("@SSEX", ssex), new SqlParameter("@SAGE", sage), new SqlParameter("@SDEPT", sdept));
                TempData["SuccessMessage"] = "学生学籍档案数据修改成功！";
            }
            catch (Exception ex) { TempData["ErrorMessage"] = "修改失败：" + ex.Message; }
            return RedirectToAction("StudentManage");
        }

        // 2. 修改教师编制
        [HttpPost]
        public async Task<IActionResult> UpdateTeacher(string tno, string tname, string tsex, string tdept, string cno)
        {
            if (!IsAdminLoggedIn()) return Unauthorized();
            try
            {
                if (!string.IsNullOrWhiteSpace(cno))
                {
                    var checkDt = await _database.ExecuteQueryAsync("SELECT CNO FROM Course WHERE RTRIM(CNO) = RTRIM(@CNO)", new SqlParameter("@CNO", cno.Trim()));
                    if (checkDt == null || checkDt.Rows.Count == 0)
                    {
                        TempData["ErrorMessage"] = $"修改失败：指定的课程代码 [{cno.Trim()}] 在总库中不存在！";
                        return RedirectToAction("TeacherManage");
                    }
                }

                string sql = "UPDATE Teacher SET TNAME = @TNAME, TSEX = @TSEX, TDEPT = @TDEPT, CNO = @CNO WHERE RTRIM(TNO) = RTRIM(@TNO)";
                await _database.ExecuteNonQueryAsync(sql,
                    new SqlParameter("@TNO", tno.Trim()), new SqlParameter("@TNAME", tname),
                    new SqlParameter("@TSEX", tsex), new SqlParameter("@TDEPT", tdept),
                    new SqlParameter("@CNO", string.IsNullOrWhiteSpace(cno) ? (object)DBNull.Value : cno.Trim()));
                TempData["SuccessMessage"] = "教师编制档案数据修改成功！";
            }
            catch (Exception ex) { TempData["ErrorMessage"] = "修改失败：" + ex.Message; }
            return RedirectToAction("TeacherManage");
        }

        // 3. 修改课程大纲与教师绑定
        [HttpPost]
        public async Task<IActionResult> UpdateCourse(string cno, string cname, int ctime, decimal ccredit, string preCno, string description, string tno)
        {
            if (!IsAdminLoggedIn()) return Unauthorized();
            try
            {
                // 更新课程主表
                string sql = "UPDATE Course SET CNAME = @CNAME, CTIME = @CTIME, CCREDIT = @CCREDIT, PreCNO = @PreCNO, Description = @Description WHERE RTRIM(CNO) = RTRIM(@CNO)";
                await _database.ExecuteNonQueryAsync(sql,
                    new SqlParameter("@CNO", cno.Trim()), new SqlParameter("@CNAME", cname),
                    new SqlParameter("@CTIME", ctime), new SqlParameter("@CCREDIT", ccredit),
                    new SqlParameter("@PreCNO", string.IsNullOrWhiteSpace(preCno) ? (object)DBNull.Value : preCno.Trim()),
                    new SqlParameter("@Description", string.IsNullOrWhiteSpace(description) ? (object)DBNull.Value : description));

                // 重新校对教师绑定关系
                if (!string.IsNullOrEmpty(tno))
                {
                    // 先把这门课从其他老师身上解绑（确保一师一课）
                    await _database.ExecuteNonQueryAsync("UPDATE Teacher SET CNO = NULL WHERE RTRIM(CNO) = RTRIM(@CNO)", new SqlParameter("@CNO", cno.Trim()));
                    // 绑定到当前新指定的老师身上
                    await _database.ExecuteNonQueryAsync("UPDATE Teacher SET CNO = @CNO WHERE RTRIM(TNO) = RTRIM(@TNO)", new SqlParameter("@CNO", cno.Trim()), new SqlParameter("@TNO", tno.Trim()));
                }

                TempData["SuccessMessage"] = "课程方案大纲及授课教师绑定修改成功！";
            }
            catch (Exception ex) { TempData["ErrorMessage"] = "修改失败：" + ex.Message; }
            return RedirectToAction("CourseManage");
        }
    }
}