using CourseSelectionSystem.Core.Interfaces;
using CourseSelectionSystem.Core.Models;
using CourseSelectionSystem.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using System;
using System.Data;
using System.IO;
using System.Threading.Tasks;

namespace CourseSelectionSystem.Web.Controllers
{
    public class TeacherController : Controller
    {
        private static readonly HashSet<string> AllowedCourseFileExtensions =
            new(StringComparer.OrdinalIgnoreCase)
            {
                ".pdf", ".doc", ".docx", ".ppt", ".pptx", ".xls", ".xlsx", ".txt", ".zip"
            };

        private readonly ITeacherRepository _teacherRepository;
        private readonly CourseSelectionSystem.Core.Data.Database _database;

        public TeacherController(
            ITeacherRepository teacherRepository,
            CourseSelectionSystem.Core.Data.Database database)
        {
            _teacherRepository = teacherRepository;
            _database = database;
        }

        // 1. 教师首页看板
        public async Task<IActionResult> Index()
        {
            var userId = HttpContext.Session.GetString("UserId");
            var userRole = HttpContext.Session.GetString("UserRole");
            if (string.IsNullOrEmpty(userId) || userRole != "Teacher") return RedirectToAction("Login", "Account");

            var teacher = await _teacherRepository.GetTeacherByIdAsync(userId);
            if (teacher == null) return RedirectToAction("Logout", "Account");

            var viewModel = new TeacherDashboardViewModel
            {
                Teacher = teacher,
                StudentCount = 0,
                AverageGrade = 0
            };

            // 【唯一判定】：只计算录入了自己的 TNO 且有真实期末结课总分（GRADE > 0）的修读指标
            var statsSql = @"
                SELECT COUNT(*) as TotalStudents, 
                       ISNULL(AVG(CAST(sc.GRADE AS DECIMAL(5,2))), 0) as AvgGrade,
                       MAX(c.CNAME) as CourseName, MAX(c.CNO) as CourseNo
                FROM Teacher t
                INNER JOIN Course c ON RTRIM(t.CNO) = RTRIM(c.CNO)
                INNER JOIN Score sc ON RTRIM(t.TNO) = RTRIM(sc.TNO) AND RTRIM(c.CNO) = RTRIM(sc.CNO)
                WHERE RTRIM(t.TNO) = RTRIM(@TNO) AND sc.GRADE > 0";

            var dt = await _database.ExecuteQueryAsync(statsSql, new SqlParameter("@TNO", userId));
            if (dt.Rows.Count > 0 && Convert.ToInt32(dt.Rows[0]["TotalStudents"]) > 0)
            {
                var row = dt.Rows[0];
                viewModel.StudentCount = Convert.ToInt32(row["TotalStudents"]);
                viewModel.AverageGrade = Math.Round(Convert.ToDouble(row["AvgGrade"]), 1);
                viewModel.TeachingCourse = new Course { CNAME = row["CourseName"].ToString().Trim(), CNO = row["CourseNo"].ToString().Trim() };
            }
            else
            {
                var courseDt = await _database.ExecuteQueryAsync("SELECT c.CNO, c.CNAME FROM Teacher t INNER JOIN Course c ON t.CNO = c.CNO WHERE t.TNO = @TNO", new SqlParameter("@TNO", userId));
                if (courseDt.Rows.Count > 0)
                {
                    viewModel.TeachingCourse = new Course { CNO = courseDt.Rows[0]["CNO"].ToString().Trim(), CNAME = courseDt.Rows[0]["CNAME"].ToString().Trim() };
                }
            }

            return View(viewModel);
        }

        // 2. 名单管理与成绩录入（加入唯一教师工号隔离）
        [HttpGet]
        public async Task<IActionResult> GradeManage()
        {
            var teacherId = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(teacherId)) return RedirectToAction("Login", "Account");

            var sql = @"
                SELECT s.SNO, s.SNAME, s.SDEPT, sc.GRADE, sc.SelectStatus, c.CNO, c.CNAME
                FROM Teacher t
                INNER JOIN Course c ON RTRIM(t.CNO) = RTRIM(c.CNO)
                INNER JOIN Score sc ON RTRIM(t.TNO) = RTRIM(sc.TNO) AND RTRIM(c.CNO) = RTRIM(sc.CNO)
                INNER JOIN Student s ON RTRIM(sc.SNO) = RTRIM(s.SNO)
                WHERE RTRIM(t.TNO) = RTRIM(@TNO)
                ORDER BY sc.SelectStatus DESC, sc.GRADE DESC, s.SNO ASC";

            var dt = await _database.ExecuteQueryAsync(sql, new SqlParameter("@TNO", teacherId));
            ViewBag.CourseId = dt.Rows.Count > 0 ? dt.Rows[0]["CNO"].ToString().Trim() : "";
            return View(dt);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateGrade(string studentId, string courseId, int grade)
        {
            var teacherId = HttpContext.Session.GetString("UserId");
            var sql = "UPDATE Score SET GRADE = @Grade, SelectStatus = 1 WHERE RTRIM(SNO) = RTRIM(@SNO) AND RTRIM(CNO) = RTRIM(@CNO) AND RTRIM(TNO) = RTRIM(@TNO)";
            await _database.ExecuteNonQueryAsync(sql, new SqlParameter("@Grade", grade), new SqlParameter("@SNO", studentId.Trim()), new SqlParameter("@CNO", courseId.Trim()), new SqlParameter("@TNO", teacherId));
            return RedirectToAction("GradeManage");
        }

        // 教师端：课程大纲与课件管理页面渲染
        [HttpGet]
        public async Task<IActionResult> CourseManage()
        {
            var userId = HttpContext.Session.GetString("UserId");
            var userRole = HttpContext.Session.GetString("UserRole");
            if (string.IsNullOrEmpty(userId) || userRole != "Teacher") return RedirectToAction("Login", "Account");

            // 核心修复：查出当前老师对应的课程信息，打包成 DataTable 传给前端，完美契合 @model DataTable
            string sql = @"
                SELECT c.CNO, c.CNAME, c.FilePath, c.PreCNO, c.Description 
                FROM Course c 
                INNER JOIN Teacher t ON RTRIM(c.CNO) = RTRIM(t.CNO) 
                WHERE RTRIM(t.TNO) = RTRIM(@TNO)";

            var dt = await _database.ExecuteQueryAsync(sql, new Microsoft.Data.SqlClient.SqlParameter("@TNO", userId.Trim()));

            return View(dt);
        }

        [HttpPost]
        // 【防崩锁1】：强制解除 Kestrel 和表单的上传体积拦截 (100MB)
        [RequestSizeLimit(104857600)]
        [RequestFormLimits(MultipartBodyLengthLimit = 104857600)]
        public async Task<IActionResult> UploadCourseFile(string courseId, IFormFile courseFile)
        {
            try
            {
                var userId = HttpContext.Session.GetString("UserId");
                var userRole = HttpContext.Session.GetString("UserRole");
                if (string.IsNullOrEmpty(userId) || userRole != "Teacher")
                {
                    return RedirectToAction("Login", "Account");
                }

                if (string.IsNullOrEmpty(courseId) || courseFile == null || courseFile.Length == 0)
                {
                    TempData["ErrorMessage"] = "上传失败：未能成功接收到有效的课件数据！";
                    return RedirectToAction("CourseManage");
                }

                var ownsCourse = Convert.ToInt32(await _database.ExecuteScalarAsync(
                    "SELECT COUNT(*) FROM Teacher WHERE RTRIM(TNO) = RTRIM(@TNO) AND RTRIM(CNO) = RTRIM(@CNO)",
                    new SqlParameter("@TNO", userId),
                    new SqlParameter("@CNO", courseId.Trim()))) > 0;
                if (!ownsCourse)
                {
                    return Forbid();
                }

                var originalFileName = Path.GetFileName(courseFile.FileName);
                var extension = Path.GetExtension(originalFileName);
                if (string.IsNullOrWhiteSpace(originalFileName) ||
                    !AllowedCourseFileExtensions.Contains(extension))
                {
                    TempData["ErrorMessage"] = "上传失败：仅支持常见文档、压缩包和 PDF 课件。";
                    return RedirectToAction("CourseManage");
                }

                var rootPath = Directory.GetCurrentDirectory();
                var uploadsFolder = Path.Combine(rootPath, "wwwroot", "uploads");

                // 【防崩锁2】：如果文件夹被误删或没建，系统自动在底层建出目录，防止抛出 IO 异常
                if (!Directory.Exists(uploadsFolder))
                {
                    Directory.CreateDirectory(uploadsFolder);
                }

                // 完美实现你的需求：课程号_原文件名的重命名策略
                var uniqueFileName = $"{courseId.Trim()}_{originalFileName}";
                var finalSavingPath = Path.Combine(uploadsFolder, uniqueFileName);

                // 【防崩锁3】：使用 FileShare.ReadWrite 防止杀毒软件或文件索引抢占导致闪退
                using (var fileStream = new FileStream(finalSavingPath, FileMode.Create, FileAccess.Write, FileShare.ReadWrite))
                {
                    await courseFile.CopyToAsync(fileStream);
                    await fileStream.FlushAsync(); // 强行刷盘
                }

                // 写入数据库
                var sqlUpdate = "UPDATE Course SET FilePath = @Path WHERE RTRIM(CNO) = RTRIM(@CNO)";
                await _database.ExecuteNonQueryAsync(sqlUpdate,
                    new SqlParameter("@Path", uniqueFileName),
                    new SqlParameter("@CNO", courseId.Trim()));

                TempData["SuccessMessage"] = "教学课件已顺畅上传并成功发布！";
            }
            catch (Exception ex)
            {
                // 任何未知崩溃都会被拦截，并以红框提示返回给前端，不会导致 .exe 进程死亡
                TempData["ErrorMessage"] = $"文件IO处理引发异常：{ex.Message}";
            }

            return RedirectToAction("CourseManage");
        }

        [HttpPost]
        public async Task<IActionResult> UpdateCourseInfo(string courseId, string preCno, string description)
        {
            var userId = HttpContext.Session.GetString("UserId");
            var userRole = HttpContext.Session.GetString("UserRole");
            if (string.IsNullOrEmpty(userId) || userRole != "Teacher") return RedirectToAction("Login", "Account");

            try
            {
                if (string.IsNullOrEmpty(courseId))
                {
                    TempData["ErrorMessage"] = "配置失败：无法确认当前操作的科目代码！";
                    return RedirectToAction("CourseManage");
                }

                // 执行严密的更新逻辑（对先修课留空进行容错）
                string sql = @"UPDATE Course 
                       SET PreCNO = @PreCNO, Description = @Desc 
                       WHERE RTRIM(CNO) = RTRIM(@CNO)";

                await _database.ExecuteNonQueryAsync(sql,
                    new SqlParameter("@PreCNO", string.IsNullOrWhiteSpace(preCno) ? (object)DBNull.Value : preCno.Trim()),
                    new SqlParameter("@Desc", string.IsNullOrWhiteSpace(description) ? (object)DBNull.Value : description),
                    new SqlParameter("@CNO", courseId.Trim()));

                TempData["SuccessMessage"] = "大纲摘要与先修课程限制指标更新成功！";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"数据库写回引发异常: {ex.Message}";
            }
            return RedirectToAction("CourseManage");
        }

        [HttpGet]
        public async Task<JsonResult> GetGradeChartData()
        {
            var teacherId = HttpContext.Session.GetString("UserId");
            var sql = @"SELECT 
                        SUM(CASE WHEN GRADE >= 90 THEN 1 ELSE 0 END) as Excellent,
                        SUM(CASE WHEN GRADE >= 80 AND GRADE < 90 THEN 1 ELSE 0 END) as Good,
                        SUM(CASE WHEN GRADE >= 60 AND GRADE < 80 THEN 1 ELSE 0 END) as Pass,
                        SUM(CASE WHEN GRADE > 0 AND GRADE < 60 THEN 1 ELSE 0 END) as Fail
                        FROM Score 
                        WHERE RTRIM(TNO) = RTRIM(@TNO) AND GRADE > 0";

            var dt = await _database.ExecuteQueryAsync(sql, new SqlParameter("@TNO", teacherId));
            var row = dt.Rows[0];

            return Json(new
            {
                labels = new string[] { "优秀(>=90)", "良好(80-89)", "及格(60-79)", "不及格(<60)" },
                values = new int[] {
                    row["Excellent"] == DBNull.Value ? 0 : Convert.ToInt32(row["Excellent"]),
                    row["Good"] == DBNull.Value ? 0 : Convert.ToInt32(row["Good"]),
                    row["Pass"] == DBNull.Value ? 0 : Convert.ToInt32(row["Pass"]),
                    row["Fail"] == DBNull.Value ? 0 : Convert.ToInt32(row["Fail"])
                }
            });
        }
        // ================= 教师端补齐：消息与留言中心 =================
        [HttpGet]
        public async Task<IActionResult> Messages()
        {
            var teacherId = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(teacherId)) return RedirectToAction("Login", "Account");

            // 1. 查询所有与我相关的消息记录（包括我发出的和学生发给我的）
            var sqlMsg = @"
                SELECT m.*, 
                       CASE WHEN RTRIM(m.SenderID) = RTRIM(@TNO) THEN '我'
                            ELSE ISNULL((SELECT TOP 1 SNAME FROM Student WHERE RTRIM(SNO) = RTRIM(m.SenderID)), '系统管理员')
                       END as SenderName
                FROM Message m 
                WHERE RTRIM(m.ReceiverID) = RTRIM(@TNO) OR RTRIM(m.SenderID) = RTRIM(@TNO) 
                ORDER BY m.SendTime DESC";
            var dataTable = await _database.ExecuteQueryAsync(sqlMsg, new SqlParameter("@TNO", teacherId));

            // 2. 查出我教的所有中签学生，供下拉框选择发送
            var stuSql = @"
                SELECT s.SNO, s.SNAME, c.CNAME 
                FROM Score sc
                INNER JOIN Student s ON RTRIM(sc.SNO) = RTRIM(s.SNO)
                INNER JOIN Course c ON RTRIM(sc.CNO) = RTRIM(c.CNO)
                WHERE RTRIM(sc.TNO) = RTRIM(@TNO) AND sc.SelectStatus = 1";
            ViewBag.MyStudents = await _database.ExecuteQueryAsync(stuSql, new SqlParameter("@TNO", teacherId));
            await _database.ExecuteNonQueryAsync(
                "UPDATE Message SET IsRead = 1 WHERE RTRIM(ReceiverID) = RTRIM(@Id)",
                new SqlParameter("@Id", teacherId)
            );
            return View(dataTable);
        }

        [HttpPost]
        public async Task<IActionResult> SendMessageToStudent(string studentId, string content)
        {
            var teacherId = HttpContext.Session.GetString("UserId");

            if (string.IsNullOrWhiteSpace(content) || string.IsNullOrWhiteSpace(studentId))
            {
                TempData["ErrorMessage"] = "通知发送失败：内容或目标学生不能为空！";
                return RedirectToAction("Messages");
            }

            var sql = "INSERT INTO Message (SenderID, ReceiverID, Content, SendTime, IsRead) VALUES (@SenderID, @ReceiverID, @Content, GETDATE(), 0)";
            await _database.ExecuteNonQueryAsync(sql, new SqlParameter("@SenderID", teacherId), new SqlParameter("@ReceiverID", studentId.Trim()), new SqlParameter("@Content", content));
            TempData["SuccessMessage"] = "消息已成功发送给该学生！";
            return RedirectToAction("Messages");
        }

        [HttpPost]
        public async Task<IActionResult> BroadcastMessage(string content)
        {
            var teacherId = HttpContext.Session.GetString("UserId");

            if (string.IsNullOrWhiteSpace(content))
            {
                TempData["ErrorMessage"] = "群发失败：广播内容不能为空！";
                return RedirectToAction("Messages");
            }

            // 查出所有我教的中签学生
            var stuSql = "SELECT SNO FROM Score WHERE RTRIM(TNO) = RTRIM(@TNO) AND SelectStatus = 1";
            var dt = await _database.ExecuteQueryAsync(stuSql, new SqlParameter("@TNO", teacherId));

            // 循环遍历，给每个人发一条
            foreach (DataRow row in dt.Rows)
            {
                var sql = "INSERT INTO Message (SenderID, ReceiverID, Content, SendTime, IsRead) VALUES (@SenderID, @ReceiverID, @Content, GETDATE(), 0)";
                await _database.ExecuteNonQueryAsync(sql, new SqlParameter("@SenderID", teacherId), new SqlParameter("@ReceiverID", row["SNO"].ToString().Trim()), new SqlParameter("@Content", content));
            }
            TempData["SuccessMessage"] = $"已成功向班级内 {dt.Rows.Count} 名同学群发了课程通知！";
            return RedirectToAction("Messages");
        }
    }
}