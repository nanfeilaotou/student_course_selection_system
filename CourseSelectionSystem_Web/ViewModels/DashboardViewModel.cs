// CourseSelectionSystem.Web/ViewModels/DashboardViewModel.cs
using System.Collections.Generic;

namespace CourseSelectionSystem.Web.ViewModels
{
    public class DashboardViewModel
    {
        public Core.Models.Student Student { get; set; }
        public int SelectedCourseCount { get; set; }
        public double AverageGrade { get; set; }
        public double TotalCredits { get; set; }
        public double CompletionRate { get; set; }
        public int AvailableCourseCount { get; set; }
        public int InProgressCourseCount { get; set; }
        public List<StudentScoreInfo> RecentScores { get; set; }
    }
}