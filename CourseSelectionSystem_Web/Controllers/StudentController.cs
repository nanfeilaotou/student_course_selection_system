using CourseSelectionSystem.Core.Interfaces;
using CourseSelectionSystem.Core.Models;
using CourseSelectionSystem.Web.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System;
using System.Data;
using System.IO;
using System.Threading.Tasks;

namespace CourseSelectionSystem.Web.Controllers
{
    public class StudentController : Controller
    {
        private readonly IStudentRepository _studentRepository;
        private readonly CourseSelectionSystem.Core.Data.Database _database;

        public StudentController(
            IStudentRepository studentRepository,
            CourseSelectionSystem.Core.Data.Database database)
        {
            _studentRepository = studentRepository;
            _database = database;
        }

        // 1. 学生首页看板
        public async Task<IActionResult> Index()
        {
            var userId = HttpContext.Session.GetString("UserId");
            var userRole = HttpContext.Session.GetString("UserRole");

            if (string.IsNullOrEmpty(userId) || userRole != "Student") return RedirectToAction("Login", "Account");

            var student = await _studentRepository.GetStudentByIdAsync(userId);
            if (student == null) return RedirectToAction("Logout", "Account");

            var viewModel = new ViewModels.DashboardViewModel
            {
                Student = student,
                TotalCredits = 0,
                SelectedCourseCount = 0,
                AverageGrade = 0,
                InProgressCourseCount = 0
            };

            var dt = await _database.ExecuteQueryAsync("SELECT GRADE, SelectStatus, CNO FROM Score WHERE RTRIM(SNO) = RTRIM(@SNO)", new SqlParameter("@SNO", userId));
            double totalGradePoints = 0;
            int gradedCount = 0;

            foreach (DataRow row in dt.Rows)
            {
                int status = Convert.ToInt32(row["SelectStatus"]);
                int grade = Convert.ToInt32(row["GRADE"]);
                string cno = row["CNO"].ToString().Trim();

                var courseDt = await _database.ExecuteQueryAsync("SELECT CCREDIT FROM Course WHERE RTRIM(CNO) = RTRIM(@CNO)", new SqlParameter("@CNO", cno));
                double credit = courseDt.Rows.Count > 0 ? Convert.ToDouble(courseDt.Rows[0]["CCREDIT"]) : 0;

                if (status == 1 || grade > 0)
                {
                    viewModel.SelectedCourseCount++;
                    viewModel.TotalCredits += credit;
                    if (grade > 0)
                    {
                        totalGradePoints += grade;
                        gradedCount++;
                    }
                }
                else if (status == 0)
                {
                    viewModel.InProgressCourseCount++;
                }
            }
            viewModel.AverageGrade = gradedCount > 0 ? Math.Round(totalGradePoints / gradedCount, 1) : 0;
            return View(viewModel);
        }

        // 2. 选课大厅（多老师开课隔离展示）
        [HttpGet]
        public async Task<IActionResult> CourseSelect()
        {
            try
            {
                var studentId = HttpContext.Session.GetString("UserId");
                if (string.IsNullOrEmpty(studentId)) return RedirectToAction("Login", "Account");

                // 【核心对齐】：SQL 别名必须与前端 row["列名"] 保持绝对一致
                var sql = @"
                    SELECT c.CNO, c.CNAME, c.CCREDIT, c.CTIME, c.Description,
                           ISNULL(c.PreCNO, '') as PreCNO, 
                           ISNULL(t.TNO, '') as TNO, 
                           ISNULL(t.TNAME, '未分配') as TNAME,
           
                           -- 【核心修复】：外层必须有 () 包裹子查询，否则就会报 as 语法错误
                           (SELECT COUNT(SNO) FROM Score subS WHERE RTRIM(subS.CNO) = RTRIM(c.CNO) AND RTRIM(subS.TNO) = RTRIM(t.TNO) AND (subS.GRADE = 0 OR subS.GRADE IS NULL)) as StudentCount,
           
                           -- 1. 当前学生是否选择了这位老师
                           (SELECT CASE WHEN COUNT(*) > 0 THEN 1 ELSE 0 END FROM Score WHERE RTRIM(SNO)=RTRIM(@SNO) AND RTRIM(CNO)=RTRIM(c.CNO) AND RTRIM(TNO)=RTRIM(t.TNO)) as IsSelectedThisTeacher,
           
                           -- 2. 当前学生在当前老师这里的修读状态与成绩
                           ISNULL((SELECT TOP 1 SelectStatus FROM Score WHERE RTRIM(SNO)=RTRIM(@SNO) AND RTRIM(CNO)=RTRIM(c.CNO) AND RTRIM(TNO)=RTRIM(t.TNO)), -1) as MyStatusThisTeacher,
                           ISNULL((SELECT TOP 1 GRADE FROM Score WHERE RTRIM(SNO)=RTRIM(@SNO) AND RTRIM(CNO)=RTRIM(c.CNO) AND RTRIM(TNO)=RTRIM(t.TNO)), 0) as MyGradeThisTeacher,
           
                           -- 3. 全局统计：该课程是否有任意给分记录（禁重修判定）
                           (SELECT COUNT(*) FROM Score WHERE RTRIM(SNO)=RTRIM(@SNO) AND RTRIM(CNO)=RTRIM(c.CNO) AND GRADE > 0) as TotalGradedCount,
           
                           -- 4. 全局统计：该课程是否正处于排队或修读中 (兼容 GRADE 为 NULL)
                           (SELECT COUNT(*) FROM Score WHERE RTRIM(SNO)=RTRIM(@SNO) AND RTRIM(CNO)=RTRIM(c.CNO) AND SelectStatus IN (0, 1) AND (GRADE = 0 OR GRADE IS NULL)) as TotalActiveCount
                    FROM Course c
                    INNER JOIN Teacher t ON RTRIM(c.CNO) = RTRIM(t.CNO)
                    ORDER BY c.CNO ASC";

                var dt = await _database.ExecuteQueryAsync(sql, new Microsoft.Data.SqlClient.SqlParameter("@SNO", studentId));
                ViewBag.Student = await _studentRepository.GetStudentByIdAsync(studentId);

                return View(dt);
            }
            catch (Exception ex)
            {
                return Content($"<h3 style='color:red;'>选课中心加载失败：</h3><p>{ex.Message}</p>", "text/html;charset=utf-8");
            }
        }

        // 3. 选课保存（绑定特定唯一老师的 TNO）
        [HttpPost]
        public async Task<IActionResult> SelectCourse(string courseId, string tno)
        {
            var studentId = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(studentId)) return RedirectToAction("Login", "Account");

            var sqlExist = "SELECT COUNT(*) FROM Score WHERE RTRIM(SNO) = RTRIM(@SNO) AND RTRIM(CNO) = RTRIM(@CNO)";
            var countExist = Convert.ToInt32(await _database.ExecuteScalarAsync(sqlExist, new SqlParameter("@SNO", studentId), new SqlParameter("@CNO", courseId.Trim())));
            if (countExist > 0)
            {
                TempData["ErrorMessage"] = "您已申请或修读过该门课程，请勿重复选择！";
                return RedirectToAction("CourseSelect");
            }

            // 先修课严密拦截
            var sqlCourse = "SELECT PreCNO FROM Course WHERE RTRIM(CNO) = RTRIM(@CNO)";
            var dtCourse = await _database.ExecuteQueryAsync(sqlCourse, new SqlParameter("@CNO", courseId.Trim()));
            if (dtCourse.Rows.Count > 0)
            {
                var preCno = dtCourse.Rows[0]["PreCNO"]?.ToString()?.Trim();
                if (!string.IsNullOrEmpty(preCno))
                {
                    var sqlCheck = "SELECT COUNT(*) FROM Score WHERE RTRIM(SNO) = RTRIM(@SNO) AND RTRIM(CNO) = RTRIM(@PreCNO) AND GRADE >= 60";
                    var passedCount = Convert.ToInt32(await _database.ExecuteScalarAsync(sqlCheck, new SqlParameter("@SNO", studentId), new SqlParameter("@PreCNO", preCno)));

                    if (passedCount == 0)
                    {
                        var dtPreName = await _database.ExecuteQueryAsync("SELECT CNAME FROM Course WHERE RTRIM(CNO) = RTRIM(@PreCNO)", new SqlParameter("@PreCNO", preCno));
                        string preName = dtPreName.Rows.Count > 0 ? dtPreName.Rows[0]["CNAME"].ToString().Trim() : preCno;
                        TempData["ErrorMessage"] = $"选课拦截！您未通过该课程的先修课【{preName}】！";
                        return RedirectToAction("CourseSelect");
                    }
                }
            }

            // 写入选课表，同时锁定特定教师的 TNO
            var sqlInsert = "INSERT INTO Score (SNO, CNO, GRADE, SelectStatus, TNO) VALUES (@SNO, @CNO, 0, 0, @TNO)";
            await _database.ExecuteNonQueryAsync(sqlInsert, new SqlParameter("@SNO", studentId), new SqlParameter("@CNO", courseId.Trim()), new SqlParameter("@TNO", tno.Trim()));
            TempData["SuccessMessage"] = "选课申请已提交，已绑定对应任课老师，请等待抽签！";
            return RedirectToAction("CourseSelect");
        }

        // 4. 我的成绩与课件下载中心
        [HttpGet]
        public async Task<IActionResult> Scores()
        {
            var studentId = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(studentId)) return RedirectToAction("Login", "Account");

            var sql = @"
                SELECT sc.CNO, c.CNAME, sc.GRADE, c.CCREDIT, sc.SelectStatus, c.FilePath
                FROM Score sc 
                INNER JOIN Course c ON RTRIM(sc.CNO) = RTRIM(c.CNO)
                WHERE RTRIM(sc.SNO) = RTRIM(@SNO) ORDER BY sc.CNO ASC";

            var dt = await _database.ExecuteQueryAsync(sql, new SqlParameter("@SNO", studentId));
            ViewBag.Student = await _studentRepository.GetStudentByIdAsync(studentId);
            return View(dt);
        }

        // 5. 办理退课
        [HttpPost]
        public async Task<IActionResult> DropCourse(string courseId)
        {
            var studentId = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(studentId)) return RedirectToAction("Login", "Account");

            var sqlDelete = "DELETE FROM Score WHERE RTRIM(SNO) = RTRIM(@SNO) AND RTRIM(CNO) = RTRIM(@CNO) AND GRADE = 0";
            await _database.ExecuteNonQueryAsync(sqlDelete, new SqlParameter("@SNO", studentId), new SqlParameter("@CNO", courseId.Trim()));

            TempData["SuccessMessage"] = "撤销选课申请手续完成！";
            return RedirectToAction("Scores");
        }

        // 6. 师生交互信箱
        [HttpGet]
        public async Task<IActionResult> Messages()
        {
            var studentId = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(studentId)) return RedirectToAction("Login", "Account");

            // 修复会话流：用自查询精准显示 SenderName，防止将自己发出的消息误判为系统管理员
            var sqlMsg = @"
                SELECT m.*, 
                       CASE WHEN RTRIM(m.SenderID) = RTRIM(@SNO) THEN '我'
                            ELSE ISNULL((SELECT TOP 1 TNAME FROM Teacher WHERE RTRIM(TNO) = RTRIM(m.SenderID)), '系统管理员')
                       END as SenderName
                FROM Message m 
                WHERE RTRIM(m.ReceiverID) = RTRIM(@SNO) OR RTRIM(m.SenderID) = RTRIM(@SNO) 
                ORDER BY m.SendTime DESC";
            var dataTable = await _database.ExecuteQueryAsync(sqlMsg, new SqlParameter("@SNO", studentId));

            // 精准锁定：只能联系已经“确定中签”或者“已经具有历史结课成绩”的【唯一对应任课老师】
            var teacherSql = @"
                SELECT DISTINCT t.TNO, t.TNAME, c.CNAME 
                FROM Score s 
                INNER JOIN Teacher t ON RTRIM(s.TNO) = RTRIM(t.TNO) 
                INNER JOIN Course c ON RTRIM(t.CNO) = RTRIM(c.CNO) 
                WHERE RTRIM(s.SNO) = RTRIM(@SNO) AND (s.SelectStatus = 1 OR s.GRADE > 0)";

            ViewBag.MyTeachers = await _database.ExecuteQueryAsync(teacherSql, new SqlParameter("@SNO", studentId));
            await _database.ExecuteNonQueryAsync(
                "UPDATE Message SET IsRead = 1 WHERE RTRIM(ReceiverID) = RTRIM(@Id)",
                new SqlParameter("@Id", studentId)
            );
            return View(dataTable);
        }

        [HttpPost]
        public async Task<IActionResult> SendMessageToTeacher(string teacherId, string content)
        {
            var studentId = HttpContext.Session.GetString("UserId");

            // 【核心防御】：防止全空格或空内容击穿数据库
            if (string.IsNullOrWhiteSpace(content) || string.IsNullOrWhiteSpace(teacherId))
            {
                TempData["ErrorMessage"] = "发送失败：留言内容或收件人不能为空！";
                return RedirectToAction("Messages");
            }

            var sql = "INSERT INTO Message (SenderID, ReceiverID, Content, SendTime, IsRead) VALUES (@SenderID, @ReceiverID, @Content, GETDATE(), 0)";
            await _database.ExecuteNonQueryAsync(sql, new SqlParameter("@SenderID", studentId), new SqlParameter("@ReceiverID", teacherId.Trim()), new SqlParameter("@Content", content));
            return RedirectToAction("Messages");
        }

        // 7. 动态无损下载（解决 doc 后缀不配对崩溃的 Bug）
        [HttpGet]
        public IActionResult DownloadFile(string fileName)
        {
            var studentId = HttpContext.Session.GetString("UserId");
            var userRole = HttpContext.Session.GetString("UserRole");
            if (string.IsNullOrEmpty(studentId) || userRole != "Student")
            {
                return RedirectToAction("Login", "Account");
            }

            if (string.IsNullOrEmpty(fileName)) return BadRequest("文件名无效");

            var safeFileName = Path.GetFileName(fileName);
            if (!string.Equals(safeFileName, fileName, StringComparison.Ordinal))
            {
                return BadRequest("文件名无效");
            }

            var filePath = Path.Combine(
                Directory.GetCurrentDirectory(),
                "wwwroot",
                "uploads",
                safeFileName);

            if (!System.IO.File.Exists(filePath))
            {
                return Content("<script>alert('该科目教师尚未上传电子课件！');history.go(-1);</script>", "text/html;charset=utf-8");
            }

            return PhysicalFile(filePath, "application/octet-stream", safeFileName);
        }
    }
}