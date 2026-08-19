namespace CourseSelectionSystem.Core.Models
{
    public class Course
    {
        public string CNO { get; set; }
        public string CNAME { get; set; }
        public int CTIME { get; set; }
        public decimal CCREDIT { get; set; }

        // --- 下面是为满足实验要求新增的字段 ---
        public string PreCNO { get; set; }      // 先修课程号
        public string Description { get; set; } // 课程介绍
        public string FilePath { get; set; }    // 课件下载路径
    }
}