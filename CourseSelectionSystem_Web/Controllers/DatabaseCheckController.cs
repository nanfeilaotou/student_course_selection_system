// Controllers/DatabaseCheckController.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace CourseSelectionSystem.Web.Controllers
{
    public class DatabaseCheckController : Controller
    {
        private readonly IConfiguration _configuration;

        public DatabaseCheckController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public IActionResult Index()
        {
            var connectionString = _configuration.GetConnectionString("DefaultConnection");

            try
            {
                using (var connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    // 检查数据库表
                    var tables = new Dictionary<string, int>();

                    // 检查Student表
                    var studentCount = GetTableCount(connection, "Student");
                    tables.Add("Student", studentCount);

                    // 检查Course表
                    var courseCount = GetTableCount(connection, "Course");
                    tables.Add("Course", courseCount);

                    // 检查Score表
                    var scoreCount = GetTableCount(connection, "Score");
                    tables.Add("Score", scoreCount);

                    ViewBag.Tables = tables;
                    ViewBag.ConnectionString = connectionString;
                    ViewBag.IsConnected = true;
                    ViewBag.ServerVersion = connection.ServerVersion;

                    connection.Close();
                }
            }
            catch (Exception ex)
            {
                ViewBag.IsConnected = false;
                ViewBag.ErrorMessage = ex.Message;
            }

            return View();
        }

        private int GetTableCount(SqlConnection connection, string tableName)
        {
            var sql = $"SELECT COUNT(*) FROM {tableName}";
            using (var command = new SqlCommand(sql, connection))
            {
                return Convert.ToInt32(command.ExecuteScalar());
            }
        }
    }
}