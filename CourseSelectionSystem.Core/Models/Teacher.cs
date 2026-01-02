namespace CourseSelectionSystem.Core.Models
{
    public class Teacher
    {
        public string TNO { get; set; } = string.Empty;  // 教师编号
        public string TNAME { get; set; } = string.Empty;  // 教师名
        public string TSEX { get; set; } = string.Empty;  // 性别
        public string TDEPT { get; set; } = string.Empty;  // 所在系
        public string? CNO { get; set; }  // 课程号（可为空）
    }
}