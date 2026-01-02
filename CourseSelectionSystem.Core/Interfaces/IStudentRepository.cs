// CourseSelectionSystem.Core/Interfaces/IStudentRepository.cs
using CourseSelectionSystem.Core.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CourseSelectionSystem.Core.Interfaces
{
    public interface IStudentRepository
    {
        Task<Student> GetStudentByIdAsync(string sno);
        Task<List<Student>> GetAllStudentsAsync();
        Task<List<Student>> GetStudentsByDepartmentAsync(string department);
        Task<List<Student>> SearchStudentsAsync(string keyword);
        Task<int> AddStudentAsync(Student student);
        Task<int> UpdateStudentAsync(Student student);
        Task<int> DeleteStudentAsync(string sno);
    }
}