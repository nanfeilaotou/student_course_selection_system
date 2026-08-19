// CourseSelectionSystem.Core/Interfaces/IScoreRepository.cs
using CourseSelectionSystem.Core.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CourseSelectionSystem.Core.Interfaces
{
    public interface IScoreRepository
    {
        Task<Score> GetScoreAsync(string sno, string cno);
        Task<List<Score>> GetScoresByStudentAsync(string sno);
        Task<List<Score>> GetScoresByCourseAsync(string cno);
        Task<int> AddOrUpdateScoreAsync(Score score);
        Task<int> DeleteScoreAsync(string sno, string cno);

        // 新增方法
        Task<List<CourseScoreInfo>> GetStudentCourseScoresAsync(string sno);
        Task<List<Course>> GetAvailableCoursesAsync(string sno);
        Task<bool> CourseExistsAsync(string cno);
        Task<bool> HasPassedPreCourseAsync(string studentId, string preCNO);
    }

    public class CourseScoreInfo
    {
        public string CNO { get; set; } = "";
        public string CNAME { get; set; } = "";
        public int GRADE { get; set; }
        public decimal CCREDIT { get; set; }
        public int CTIME { get; set; }
    }
}