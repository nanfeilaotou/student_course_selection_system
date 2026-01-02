using System;

namespace CourseSelectionSystem.Core.Models
{
    public class Student
    {
        public string SNO { get; set; } = string.Empty;  // 学号
        public string SNAME { get; set; } = string.Empty;  // 姓名
        public string SSEX { get; set; } = string.Empty;  // 性别
        public int SAGE { get; set; }  // 年龄
        public string SDEPT { get; set; } = string.Empty;  // 系别
    }
}