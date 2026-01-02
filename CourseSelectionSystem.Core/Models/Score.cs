namespace CourseSelectionSystem.Core.Models
{
    public class Score
    {
        public string SNO { get; set; } = string.Empty;  // 学号
        public string CNO { get; set; } = string.Empty;  // 课程号
        public int GRADE { get; set; }  // 成绩
    }
}