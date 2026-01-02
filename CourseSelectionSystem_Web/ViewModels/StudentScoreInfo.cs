// CourseSelectionSystem.Web/ViewModels/StudentScoreInfo.cs
namespace CourseSelectionSystem.Web.ViewModels
{
    public class StudentScoreInfo
    {
        public string SNO { get; set; } = string.Empty;        // 学号
        public string SNAME { get; set; } = string.Empty;      // 姓名
        public string SSEX { get; set; } = string.Empty;       // 性别
        public string SDEPT { get; set; } = string.Empty;      // 院系
        public string CNO { get; set; } = string.Empty;        // 课程号
        public string CNAME { get; set; } = string.Empty;      // 课程名
        public int GRADE { get; set; } = 0;                    // 成绩
        public decimal CCREDIT { get; set; } = 0;              // 学分
        public bool CanDrop { get; set; } = false;             // 是否可以退课（用于学生端）
    }
}