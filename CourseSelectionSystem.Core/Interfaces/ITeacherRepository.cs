// CourseSelectionSystem.Core/Interfaces/ITeacherRepository.cs
using CourseSelectionSystem.Core.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CourseSelectionSystem.Core.Interfaces
{
    public interface ITeacherRepository
    {
        Task<Teacher> GetTeacherByIdAsync(string tno);
        Task<List<Teacher>> GetAllTeachersAsync();
        Task<Teacher> GetTeacherByCourseAsync(string cno);
        Task<List<TeacherStudentInfo>> GetTeacherCourseStudentsAsync(string tno);
    }
}