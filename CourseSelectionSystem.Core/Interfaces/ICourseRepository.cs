// CourseSelectionSystem.Core/Interfaces/ICourseRepository.cs
using CourseSelectionSystem.Core.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CourseSelectionSystem.Core.Interfaces
{
    public interface ICourseRepository
    {
        Task<Course> GetCourseByIdAsync(string cno);
        Task<List<Course>> GetAllCoursesAsync();
        Task<List<Course>> GetAvailableCoursesForStudentAsync(string sno); // 学生未选的课程
        Task<int> AddCourseAsync(Course course);
    }
}