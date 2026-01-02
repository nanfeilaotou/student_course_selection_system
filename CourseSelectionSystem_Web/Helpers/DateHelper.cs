// CourseSelectionSystem.Web/Helpers/DateHelper.cs
namespace CourseSelectionSystem.Web.Helpers
{
    public static class DateHelper
    {
        private static readonly Dictionary<DayOfWeek, string> ChineseDays = new Dictionary<DayOfWeek, string>
        {
            { DayOfWeek.Monday, "一" },
            { DayOfWeek.Tuesday, "二" },
            { DayOfWeek.Wednesday, "三" },
            { DayOfWeek.Thursday, "四" },
            { DayOfWeek.Friday, "五" },
            { DayOfWeek.Saturday, "六" },
            { DayOfWeek.Sunday, "日" }
        };

        public static string GetChineseDayOfWeek(DayOfWeek dayOfWeek)
        {
            return ChineseDays.TryGetValue(dayOfWeek, out var chineseDay) ? chineseDay : dayOfWeek.ToString();
        }
    }
}