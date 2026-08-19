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
        public string PreCNO { get; set; }      // 先修课程号
        public string Description { get; set; } // 课程介绍描述
        public int SelectStatus { get; set; }   // 抽签状态：0待抽签，1已中签，2未中签
        public string FilePath { get; set; }    // 课件下载路径
        public string TeacherName { get; set; }
        public int MyStatusThisTeacher { get; set; } // -1:未选, 0:待抽签, 1:已中签, 2:未中签
        public int MyGradeThisTeacher { get; set; }  // 当前老师的给分

        // --- 全局状态拦截器（跨所有老师） ---
        public bool IsGlobalPassed { get; set; }     // 是否在任意老师那里及格了
        public bool IsGlobalActive { get; set; }     // 是否在任意老师那里正处于待抽签或修读中
        public string TNO { get; internal set; }
    }
}