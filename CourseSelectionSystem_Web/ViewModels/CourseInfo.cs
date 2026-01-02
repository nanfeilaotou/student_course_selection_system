// CourseSelectionSystem.Web/ViewModels/CourseInfo.cs
namespace CourseSelectionSystem.Web.ViewModels
{
    public class CourseInfo
    {
        public string CNO { get; set; } = "";      // 课程号
        public string CNAME { get; set; } = "";    // 课程名
        public decimal CCREDIT { get; set; }       // 学分
        public int CTIME { get; set; }            // 学时
        public bool IsSelected { get; set; }      // 是否已选
        public int Grade { get; set; }            // 成绩
        public int StudentCount { get; set; }     // 选课人数
    }
}