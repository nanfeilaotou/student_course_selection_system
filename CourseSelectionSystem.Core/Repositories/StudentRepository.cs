// CourseSelectionSystem.Core/Repositories/StudentRepository.cs
using CourseSelectionSystem.Core.Data;
using CourseSelectionSystem.Core.Interfaces;
using CourseSelectionSystem.Core.Models;
using Microsoft.Data.SqlClient;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

namespace CourseSelectionSystem.Core.Repositories
{
    public class StudentRepository : IStudentRepository
    {
        private readonly Database _database;

        public StudentRepository(Database database)
        {
            _database = database;
        }

        private Student MapDataRowToStudent(DataRow row)
        {
            return new Student
            {
                SNO = row["SNO"].ToString() ?? "",
                SNAME = row["SNAME"].ToString() ?? "",
                SSEX = row["SSEX"].ToString() ?? "",
                SAGE = (int)row["SAGE"],
                SDEPT = row["SDEPT"].ToString() ?? ""
            };
        }

        public async Task<Student> GetStudentByIdAsync(string sno)
        {
            var sql = "SELECT * FROM Student WHERE SNO = @SNO";
            var parameters = new SqlParameter[]
            {
                new SqlParameter("@SNO", sno)
            };

            var dataTable = await _database.ExecuteQueryAsync(sql, parameters);
            if (dataTable.Rows.Count == 0)
                return null;

            return MapDataRowToStudent(dataTable.Rows[0]);
        }

        public async Task<List<Student>> GetAllStudentsAsync()
        {
            var sql = "SELECT * FROM Student ORDER BY SNO";
            var dataTable = await _database.ExecuteQueryAsync(sql);

            var students = new List<Student>();
            foreach (DataRow row in dataTable.Rows)
            {
                students.Add(MapDataRowToStudent(row));
            }
            return students;
        }

        public async Task<List<Student>> GetStudentsByDepartmentAsync(string department)
        {
            var sql = "SELECT * FROM Student WHERE SDEPT = @Department ORDER BY SNO";
            var parameters = new SqlParameter[]
            {
                new SqlParameter("@Department", department)
            };

            var dataTable = await _database.ExecuteQueryAsync(sql, parameters);
            var students = new List<Student>();

            foreach (DataRow row in dataTable.Rows)
            {
                students.Add(MapDataRowToStudent(row));
            }

            return students;
        }

        public async Task<List<Student>> SearchStudentsAsync(string keyword)
        {
            var sql = "SELECT * FROM Student WHERE SNO LIKE @Keyword OR SNAME LIKE @Keyword ORDER BY SNO";
            var parameters = new SqlParameter[]
            {
                new SqlParameter("@Keyword", $"%{keyword}%")
            };

            var dataTable = await _database.ExecuteQueryAsync(sql, parameters);
            var students = new List<Student>();

            foreach (DataRow row in dataTable.Rows)
            {
                students.Add(MapDataRowToStudent(row));
            }

            return students;
        }

        public async Task<int> AddStudentAsync(Student student)
        {
            var sql = @"INSERT INTO Student (SNO, SNAME, SSEX, SAGE, SDEPT) 
                       VALUES (@SNO, @SNAME, @SSEX, @SAGE, @SDEPT)";

            var parameters = new SqlParameter[]
            {
                new SqlParameter("@SNO", student.SNO),
                new SqlParameter("@SNAME", student.SNAME),
                new SqlParameter("@SSEX", student.SSEX),
                new SqlParameter("@SAGE", student.SAGE),
                new SqlParameter("@SDEPT", student.SDEPT)
            };

            return await _database.ExecuteNonQueryAsync(sql, parameters);
        }

        public async Task<int> UpdateStudentAsync(Student student)
        {
            var sql = @"UPDATE Student SET 
                       SNAME = @SNAME, 
                       SSEX = @SSEX, 
                       SAGE = @SAGE, 
                       SDEPT = @SDEPT 
                       WHERE SNO = @SNO";

            var parameters = new SqlParameter[]
            {
                new SqlParameter("@SNO", student.SNO),
                new SqlParameter("@SNAME", student.SNAME),
                new SqlParameter("@SSEX", student.SSEX),
                new SqlParameter("@SAGE", student.SAGE),
                new SqlParameter("@SDEPT", student.SDEPT)
            };

            return await _database.ExecuteNonQueryAsync(sql, parameters);
        }

        public async Task<int> DeleteStudentAsync(string sno)
        {
            var sql = "DELETE FROM Student WHERE SNO = @SNO";
            var parameters = new SqlParameter[]
            {
                new SqlParameter("@SNO", sno)
            };

            return await _database.ExecuteNonQueryAsync(sql, parameters);
        }
    }
}