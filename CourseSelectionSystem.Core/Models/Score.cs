namespace CourseSelectionSystem.Core.Models
{
    public class Score
    {
        public string SNO { get; set; }
        public string CNO { get; set; }
        public int GRADE { get; set; }

        // --- 新增：抽签状态（0待抽签，1已中签，2未中签） ---
        public int SelectStatus { get; set; }
    }
}