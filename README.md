# Student Course Selection System

一个基于 ASP.NET Core MVC 与 SQL Server 的本科课程项目，覆盖学生选课、教师成绩管理和教务管理等基本流程。

## 📚 Overview

项目以学校选课场景为背景，Web 层使用 Razor Views 呈现学生端、教师端和管理员端，业务数据通过 `Microsoft.Data.SqlClient` 访问 SQL Server。代码没有使用 Entity Framework；`CourseSelectionSystem.Core` 中的 Repository 负责执行参数化 SQL，Web 项目负责 Session 登录、页面路由和表单处理。

当前版本除了基础课程与成绩管理，还实现了先修课检查、按任课教师提交选课申请、学院管理员抽签、课件上传下载和师生消息。它仍是课程项目：登录与权限模型较轻量，不适合作为真实教务系统直接部署到公网。

## 📷 Screenshots

学生端首页汇总已选课程、学分与成绩，选课页会展示任课教师、先修要求和当前申请状态。

![学生端首页](docs/screenshots/student-dashboard.png)

![学生选课页面](docs/screenshots/student-course-selection.png)

教师端用于查看授课数据、录入成绩，并维护课程简介和课件；管理员端集中维护学生、教师、课程与选课记录。

![教师端首页](docs/screenshots/teacher-dashboard.png)

![教师成绩管理](docs/screenshots/teacher-grade-management.png)

![管理员数据看板](docs/screenshots/admin-dashboard.png)

![管理员选课管理](docs/screenshots/admin-enrollment-management.png)

其余页面截图保存在 [`docs/screenshots`](docs/screenshots) 中。

## Tech Stack

| 层次 | 实际使用的技术 |
| --- | --- |
| Web | ASP.NET Core MVC 8、Razor Views、Session |
| 前端 | HTML、CSS、Bootstrap、jQuery、Chart.js |
| 数据访问 | `Microsoft.Data.SqlClient`、ADO.NET、Repository |
| 数据库 | Microsoft SQL Server |
| 开发环境 | .NET 8 SDK、Visual Studio 或其他 .NET IDE |

## 🧩 Architecture

解决方案分为两个项目。`CourseSelectionSystem.Core` 保存实体模型、数据库访问封装和 Repository；`CourseSelectionSystem_Web` 保存 Controller、ViewModel、Razor Views 与静态资源。Controller 通过依赖注入使用 Repository 或 `Database`，登录状态保存在 ASP.NET Core Session 中。

```text
StudentCourseSelectionSystem/
├─ CourseSelectionSystem.Core/     # 模型、ADO.NET 封装、Repository
├─ CourseSelectionSystem_Web/      # MVC 控制器、Razor 页面、静态资源
├─ database/init.sql               # 数据库结构与少量演示数据
├─ docs/screenshots/               # 页面截图
└─ StudentCourseSelectionSystem_Web.sln
```

学生登录后可查询课程、提交或撤销尚未结课的选课申请、查看成绩与下载课件。教师端按当前教师编号隔离授课数据，可维护课程信息、上传课件、录入成绩并发送消息。管理员端分为系统管理员和学院管理员，后者的数据范围按院系过滤，并负责对待处理的选课申请执行抽签。

## 🚀 Getting Started

需要准备 Windows、.NET 8 SDK 和可访问的 SQL Server 实例。先在 SQL Server Management Studio 或 `sqlcmd` 中执行 [`database/init.sql`](database/init.sql)。脚本面向新建数据库，创建 `Student`、`Teacher`、`Course`、`Score` 和 `Message` 表，并写入少量虚构演示数据。

默认连接字符串使用本机 SQL Server 与 Windows 身份验证：

```json
"DefaultConnection": "Server=.;Database=DatabasePrinciplesXSCJ;Trusted_Connection=True;TrustServerCertificate=True;"
```

如果实例名或认证方式不同，可修改 `CourseSelectionSystem_Web/appsettings.json`，也可以通过环境变量 `ConnectionStrings__DefaultConnection` 覆盖。随后在仓库根目录执行：

```powershell
dotnet restore .\StudentCourseSelectionSystem_Web.sln
dotnet run --project .\CourseSelectionSystem_Web\CourseSelectionSystem_Web.csproj
```

终端会输出本地访问地址。首次使用可用以下演示身份验证页面：

| 入口 | 演示标识 | 密码 |
| --- | --- | --- |
| 学生 | `S2026001`，角色选择 Student | 无密码字段 |
| 教师 | `T1001`，角色选择 Teacher | 无密码字段 |
| 学院管理员 | `T1001` | `123` |
| 系统管理员 | 无需管理员编号 | `666` |

## Notes and Limitations

学生与教师登录目前只校验数据库中的编号，没有密码、账号锁定或 ASP.NET Core Identity；管理员口令也只是课程演示配置。`appsettings.json` 中的 `123` 与 `666` 不是私人凭据，但若把项目部署到共享网络，必须先替换并补充正式认证机制。

课件文件保存在 `wwwroot/uploads`，仓库只保留空目录，运行时上传内容不会提交到 Git。上传接口限制为常见文档、PDF 与 ZIP，并验证当前教师和课程的对应关系。项目没有自动化测试，数据库联调仍需本机 SQL Server。

