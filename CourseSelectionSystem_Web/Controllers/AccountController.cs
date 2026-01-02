// Controllers/AccountController.cs
using CourseSelectionSystem.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace CourseSelectionSystem.Web.Controllers
{
    public class AccountController : Controller
    {
        private readonly LoginService _loginService;

        public AccountController(LoginService loginService)
        {
            _loginService = loginService;
        }

        // GET: /Account/Login
        public IActionResult Login()
        {
            return View();
        }

        // POST: /Account/Login
        [HttpPost]
        public async Task<IActionResult> Login(string userId, string role)
        {
            try
            {
                // 1. 验证登录
                var userInfo = await _loginService.ValidateLoginAsync(userId, role);

                if (userInfo != null)
                {
                    // 2. 存储Session
                    HttpContext.Session.SetString("UserId", userInfo.UserId);
                    HttpContext.Session.SetString("UserName", userInfo.UserName);
                    HttpContext.Session.SetString("UserRole", userInfo.Role);
                    HttpContext.Session.SetString("Department", userInfo.Department ?? "");

                    // 3. 根据角色重定向
                    if (userInfo.Role == "Student")
                    {
                        return RedirectToAction("Index", "Student");
                    }
                    else if (userInfo.Role == "Teacher")
                    {
                        return RedirectToAction("Index", "Teacher");
                    }
                    else
                    {
                        return RedirectToAction("Index", "Home");
                    }
                }
                else
                {
                    // 登录失败
                    ViewBag.ErrorMessage = "登录失败，请检查用户ID和身份！";
                    return View();
                }
            }
            catch (Exception ex)
            {
                // 异常处理
                ViewBag.ErrorMessage = $"登录时发生错误：{ex.Message}";
                return View();
            }
        }

        // GET: /Account/Logout
        public IActionResult Logout()
        {
            // 清除Session
            HttpContext.Session.Clear();

            // 重定向到登录页面
            return RedirectToAction("Login");
        }
    }
}