using CourseSelectionSystem.Core.Interfaces;
using CourseSelectionSystem.Core.Models;
using CourseSelectionSystem.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

public class StudentController : Controller
{
    private readonly IStudentRepository _studentRepository;
    private readonly ICourseRepository _courseRepository;
    private readonly IScoreRepository _scoreRepository;

    public StudentController(
        IStudentRepository studentRepository,
        ICourseRepository courseRepository,
        IScoreRepository scoreRepository)
    {
        _studentRepository = studentRepository;
        _courseRepository = courseRepository;
        _scoreRepository = scoreRepository;
    }

    private async Task<Student> GetCurrentStudentAsync()
    {
        var userId = HttpContext.Session.GetString("UserId");
        if (string.IsNullOrEmpty(userId))
            return null;

        return await _studentRepository.GetStudentByIdAsync(userId);
    }

    public async Task<IActionResult> Index()
    {
        // 检查是否已登录
        var userId = HttpContext.Session.GetString("UserId");
        var userRole = HttpContext.Session.GetString("UserRole");

        if (string.IsNullOrEmpty(userId) || userRole != "Student")
        {
            return RedirectToAction("Login", "Account");
        }

        // 获取学生信息
        var student = await _studentRepository.GetStudentByIdAsync(userId);
        if (student == null)
        {
            return RedirectToAction("Logout", "Account");
        }

        // 获取统计信息
        var scores = await _scoreRepository.GetScoresByStudentAsync(userId);
        var allCourses = await _courseRepository.GetAllCoursesAsync();
        var selectedCourses = scores?.ToList() ?? new List<Score>();

        // 计算统计信息
        var completedScores = selectedCourses.Where(s => s.GRADE > 0).ToList();
        var inProgressScores = selectedCourses.Where(s => s.GRADE == 0).ToList();

        double totalCredits = 0;
        if (completedScores.Count > 0)
        {
            foreach (var score in completedScores)
            {
                var course = allCourses.FirstOrDefault(c => c.CNO == score.CNO);
                if (course != null)
                {
                    totalCredits += (double)course.CCREDIT;
                }
            }
        }

        var dashboard = new DashboardViewModel
        {
            Student = student,
            SelectedCourseCount = selectedCourses.Count,
            AverageGrade = completedScores.Count > 0 ? completedScores.Average(s => s.GRADE) : 0,
            TotalCredits = totalCredits,
            CompletionRate = selectedCourses.Count > 0 ? (double)completedScores.Count / selectedCourses.Count * 100 : 0,
            AvailableCourseCount = allCourses.Count - selectedCourses.Count,
            InProgressCourseCount = inProgressScores.Count
        };

        return View(dashboard);
    }

    // 选课页面 - 修改：添加学生信息到ViewBag
    public async Task<IActionResult> CourseSelect()
    {
        var studentId = HttpContext.Session.GetString("UserId");
        if (string.IsNullOrEmpty(studentId))
        {
            return RedirectToAction("Login", "Account");
        }

        // 获取学生信息并设置到ViewBag
        var student = await _studentRepository.GetStudentByIdAsync(studentId);
        if (student == null)
        {
            return RedirectToAction("Logout", "Account");
        }

        ViewBag.Student = student;

        // 获取所有课程信息
        var courseInfos = await GetAvailableCoursesAsync(studentId);
        return View(courseInfos);
    }

    // 成绩查询页面 - 修改：添加学生信息到ViewBag
    public async Task<IActionResult> Scores()
    {
        var studentId = HttpContext.Session.GetString("UserId");
        if (string.IsNullOrEmpty(studentId))
        {
            return RedirectToAction("Login", "Account");
        }

        // 获取学生信息并设置到ViewBag
        var student = await _studentRepository.GetStudentByIdAsync(studentId);
        if (student == null)
        {
            return RedirectToAction("Logout", "Account");
        }

        ViewBag.Student = student;

        // 获取学生所有成绩
        var studentScores = await GetStudentScoresAsync(studentId);
        return View(studentScores);
    }

    // 选课操作 - 修改：添加学生信息到ViewBag
    [HttpPost]
    public async Task<IActionResult> SelectCourse(string courseId)
    {
        var studentId = HttpContext.Session.GetString("UserId");
        var student = await _studentRepository.GetStudentByIdAsync(studentId);
        ViewBag.Student = student;

        try
        {
            // 检查课程是否存在
            var course = await _courseRepository.GetCourseByIdAsync(courseId);
            if (course == null)
            {
                TempData["ErrorMessage"] = "课程不存在！";
                return RedirectToAction("CourseSelect");
            }

            // 检查是否已选该课程
            var existingScore = await _scoreRepository.GetScoreAsync(studentId, courseId);
            if (existingScore != null)
            {
                TempData["ErrorMessage"] = "您已选择该课程！";
                return RedirectToAction("CourseSelect");
            }

            // 添加选课记录
            var result = await _scoreRepository.AddOrUpdateScoreAsync(new Score
            {
                SNO = studentId,
                CNO = courseId,
                GRADE = 0 // 刚选课程成绩为0
            });

            TempData["SuccessMessage"] = "选课成功！";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"选课失败：{ex.Message}";
        }

        return RedirectToAction("CourseSelect");
    }

    // 退课操作 - 修改：添加学生信息到ViewBag
    [HttpPost]
    public async Task<IActionResult> DropCourse(string courseId)
    {
        var studentId = HttpContext.Session.GetString("UserId");
        var student = await _studentRepository.GetStudentByIdAsync(studentId);
        ViewBag.Student = student;

        try
        {
            // 检查课程是否存在
            var score = await _scoreRepository.GetScoreAsync(studentId, courseId);
            if (score == null)
            {
                TempData["ErrorMessage"] = "未找到该课程记录！";
                return RedirectToAction("Scores");
            }

            // 检查成绩是否为0（可退课）
            if (score.GRADE > 0)
            {
                TempData["ErrorMessage"] = "已有成绩的课程不能退课！";
                return RedirectToAction("Scores");
            }

            // 删除选课记录
            var result = await _scoreRepository.DeleteScoreAsync(studentId, courseId);
            TempData["SuccessMessage"] = "退课成功！";
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"退课失败：{ex.Message}";
        }

        return RedirectToAction("Scores");
    }

// ... 保持原有的 GetAvailableCoursesAsync 和 GetStudentScoresAsync 方法不变
// 获取所有课程信息（包括是否已选和选课人数）
private async Task<List<CourseInfo>> GetAvailableCoursesAsync(string studentId)
        {
            try
            {
                // 获取所有课程
                var allCourses = await _courseRepository.GetAllCoursesAsync();
                if (allCourses == null || allCourses.Count == 0)
                {
                    Console.WriteLine("从数据库获取课程为空");
                    return new List<CourseInfo>();
                }

                Console.WriteLine($"从数据库获取到 {allCourses.Count} 门课程");

                // 获取学生已选的课程
                var studentScores = await _scoreRepository.GetScoresByStudentAsync(studentId);
                var selectedCourseIds = studentScores?.Select(s => s.CNO).ToList() ?? new List<string>();

                Console.WriteLine($"学生已选 {selectedCourseIds.Count} 门课程");

                var courseInfos = new List<CourseInfo>();

                foreach (var course in allCourses)
                {
                    try
                    {
                        // 获取该课程的选课人数
                        var courseScores = await _scoreRepository.GetScoresByCourseAsync(course.CNO);
                        var studentScore = studentScores?.FirstOrDefault(s => s.CNO == course.CNO);

                        courseInfos.Add(new CourseInfo
                        {
                            CNO = course.CNO,
                            CNAME = course.CNAME,
                            CCREDIT = course.CCREDIT,
                            CTIME = course.CTIME,
                            IsSelected = selectedCourseIds.Contains(course.CNO),
                            StudentCount = courseScores?.Count ?? 0,
                            Grade = studentScore?.GRADE ?? 0
                        });
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"处理课程 {course.CNO} 时出错: {ex.Message}");
                        continue;
                    }
                }

                return courseInfos;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"获取课程信息时出错: {ex.Message}");
                return new List<CourseInfo>();
            }
        }

        // 获取学生成绩信息
        private async Task<List<StudentScoreInfo>> GetStudentScoresAsync(string studentId)
        {
            try
            {
                // 获取学生的所有成绩记录
                var scores = await _scoreRepository.GetScoresByStudentAsync(studentId);
                if (scores == null || scores.Count == 0)
                {
                    Console.WriteLine("学生没有成绩记录");
                    return new List<StudentScoreInfo>();
                }

                Console.WriteLine($"获取到 {scores.Count} 条成绩记录");

                var scoreInfos = new List<StudentScoreInfo>();

                foreach (var score in scores)
                {
                    try
                    {
                        // 获取课程信息
                        var course = await _courseRepository.GetCourseByIdAsync(score.CNO);
                        if (course != null)
                        {
                            scoreInfos.Add(new StudentScoreInfo
                            {
                                CNO = score.CNO,
                                CNAME = course.CNAME,
                                GRADE = score.GRADE,
                                CCREDIT = course.CCREDIT,
                                // 成绩为0的课程可以退课
                                CanDrop = score.GRADE == 0
                            });
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"处理成绩记录 {score.CNO} 时出错: {ex.Message}");
                        continue;
                    }
                }

                return scoreInfos;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"获取成绩信息时出错: {ex.Message}");
                return new List<StudentScoreInfo>();
            }
        }
}
