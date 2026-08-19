// Program.cs
using CourseSelectionSystem.Core.Data;
using CourseSelectionSystem.Core.Interfaces;
using CourseSelectionSystem.Core.Repositories;
using CourseSelectionSystem.Core.Services;
using CourseSelectionSystem.Web.Configuration;

var builder = WebApplication.CreateBuilder(args);

// 添加服务到容器
builder.Services.AddControllersWithViews();


// 添加Session支持
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

builder.Services.Configure<AdminCredentialsOptions>(
    builder.Configuration.GetSection(AdminCredentialsOptions.SectionName));

// 注册Database（单例）
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("缺少 ConnectionStrings:DefaultConnection 配置。");
builder.Services.AddSingleton<Database>(sp => new Database(connectionString));

// 注册仓储和服务
builder.Services.AddScoped<IStudentRepository, StudentRepository>();
builder.Services.AddScoped<LoginService>();  // 确保这行存在
// Program.cs
// 在现有的服务注册后添加
builder.Services.AddScoped<ICourseRepository, CourseRepository>();
builder.Services.AddScoped<IScoreRepository, ScoreRepository>();
builder.Services.AddScoped<ITeacherRepository, TeacherRepository>();

var app = builder.Build();

// 配置HTTP请求管道
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();
app.UseSession();

app.MapControllerRoute(
    name: "admin",
    pattern: "Admin/{action=Login}/{id?}",
    defaults: new { controller = "Admin" }
);

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}");

app.Run();