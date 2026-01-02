// CourseSelectionSystem.Web/ViewModels/TeacherDashboardViewModel.cs
using CourseSelectionSystem.Core.Models;
using System.Collections.Generic;

namespace CourseSelectionSystem.Web.ViewModels
{
    public class TeacherDashboardViewModel
    {
        public Teacher Teacher { get; set; }
        public Course TeachingCourse { get; set; }
        public List<StudentScoreInfo> StudentScores { get; set; }
        public int StudentCount { get; set; }
        public double AverageGrade { get; set; }  // 当前平均分
    }
}