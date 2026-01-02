// CourseSelectionSystem.Core/Models/Course.cs
using System;

namespace CourseSelectionSystem.Core.Models
{
    public class Course
    {
        public string CNO { get; set; } = string.Empty;      // 课程号
        public string CNAME { get; set; } = string.Empty;    // 课程名
        public int CTIME { get; set; }                       // 学时
        public decimal CCREDIT { get; set; }                 // 学分
    }
}