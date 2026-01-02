using CourseSelectionSystem.Core.Interfaces;
using CourseSelectionSystem.Core.Models;
using CourseSelectionSystem.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using System.Linq;

namespace CourseSelectionSystem.Web.Controllers
{
    public class TeacherController : Controller
    {
        private readonly ITeacherRepository _teacherRepository;
        private readonly ICourseRepository _courseRepository;
        private readonly IScoreRepository _scoreRepository;

        public TeacherController(
            ITeacherRepository teacherRepository,
            ICourseRepository courseRepository,
            IScoreRepository scoreRepository)
        {
            _teacherRepository = teacherRepository;
            _courseRepository = courseRepository;
            _scoreRepository = scoreRepository;
        }

        // 教师主页
        public async Task<IActionResult> Index()
        {
            // 检查是否已登录
            var userId = HttpContext.Session.GetString("UserId");
            var userRole = HttpContext.Session.GetString("UserRole");

            if (string.IsNullOrEmpty(userId) || userRole != "Teacher")
            {
                return RedirectToAction("Login", "Account");
            }

            // 获取教师信息
            var teacher = await _teacherRepository.GetTeacherByIdAsync(userId);
            if (teacher == null)
            {
                return RedirectToAction("Logout", "Account");
            }

            // 获取教师所教课程
            Course teachingCourse = null;
            if (!string.IsNullOrEmpty(teacher.CNO))
            {
                teachingCourse = await _courseRepository.GetCourseByIdAsync(teacher.CNO);
            }

            // 获取学生成绩信息
            var teacherStudentInfos = await _teacherRepository.GetTeacherCourseStudentsAsync(userId);

            // 转换为 ViewModel
            var studentScores = teacherStudentInfos.Select(info => new StudentScoreInfo
            {
                SNO = info.SNO,
                SNAME = info.SNAME,
                SSEX = info.SSEX,
                SDEPT = info.SDEPT,
                CNO = info.CNO,
                CNAME = info.CNAME,
                GRADE = info.GRADE,
                CCREDIT = info.CCREDIT,
                CanDrop = false
            }).ToList();

            // 计算平均分
            double averageGrade = 0;
            var validGrades = studentScores.Where(s => s.GRADE > 0).Select(s => s.GRADE).ToList();
            if (validGrades.Count > 0)
            {
                averageGrade = Math.Round(validGrades.Average(), 1);
            }

            var viewModel = new TeacherDashboardViewModel
            {
                Teacher = teacher,
                TeachingCourse = teachingCourse,
                StudentScores = studentScores,
                StudentCount = studentScores.Count,
                AverageGrade = averageGrade
            };

            return View(viewModel);
        }

        // 更新学生成绩
        [HttpPost]
        public async Task<IActionResult> UpdateGrade(string studentId, string courseId, int grade)
        {
            var teacherId = HttpContext.Session.GetString("UserId");

            try
            {
                // 验证教师是否教授此课程
                var teacher = await _teacherRepository.GetTeacherByIdAsync(teacherId);
                if (teacher == null || teacher.CNO != courseId)
                {
                    TempData["ErrorMessage"] = "您没有权限修改此课程成绩！";
                    return RedirectToAction("Index");
                }

                // 验证成绩范围 (0-120)
                if (grade < 0 || grade > 120)
                {
                    TempData["ErrorMessage"] = "成绩必须在0-120之间！";
                    return RedirectToAction("Index");
                }

                // 更新成绩
                var result = await _scoreRepository.AddOrUpdateScoreAsync(new Score
                {
                    SNO = studentId,
                    CNO = courseId,
                    GRADE = grade
                });

                TempData["SuccessMessage"] = "成绩更新成功！";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"更新失败：{ex.Message}";
            }

            return RedirectToAction("Index");
        }
    }
}