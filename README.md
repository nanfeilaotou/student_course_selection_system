# [CourseSelectionSystem_Web] - [基于ASP.NET Core的学生成绩管理系统]

![ASP.NET Core](https://img.shields.io/badge/ASP.NET_Core-8.0-blue)
![SQL Server](https://img.shields.io/badge/SQL_Server-2022-red)
![Status](https://img.shields.io/badge/Status-Finished-green)

## 📖 项目介绍 | Project Overview

* **数据库项目:** 这是一个基于ASP.NET Core 8.0和SQL Server 2022的学生成绩管理系统。项目实现了一个完整的大学学校系统，包含学生管理、课程管理、教师管理、成绩管理等核心功能。系统采用标准的MVC架构，数据库设计符合第三范式规范，支持多用户角色（学生、教师、管理员）操作。

## 📸 运行截图 | Screenshots

![主界面展示](localhost_7272_.png)
> 图1：网页登录主界面

## 🛠️ 技术栈 | Tech Stack

* **开发环境:** Visual Studio 2025, SQL Server Management Studio 2022
* **后端技术:**
    - C# 11.0 / ASP.NET Core MVC 8.0
    - Entity Framework Core 8.0
    - SQL Server 2022
* **前端技术:**
    - HTML5 / CSS3 / JavaScript
    - Bootstrap 5.3
    - jQuery 3.7
* **数据库:** Microsoft SQL Server 2022

## 🚀 如何运行 | How to Run

1.  克隆项目
    ```bash
    git clone [https://github.com/nanfeilaotou/CourseSelectionSystem_Web.git](https://github.com/nanfeilaotou/CourseSelectionSystem_Web.git)
    ```
2.  安装依赖
   * Visual Studio 2025
   * SQL Server 2022
   * SQL Server Management Studio 2022
   * .NET 8.0 SDK 或更高版本

3.  配置数据库
   * 打开SSMS 2022，连接到SQL Server实例 
   * 创建数据库并执行初始化脚本：
   ```sql
   CREATE DATABASE DatabasePrinciplesXSCJ;
   GO
   ```
   * 执行DatabaseScripts/CreateTables.sql

## ⚠️ 注意事项

* 确保SQL Server服务已启动，连接字符串配置正确
* 管理员登录密码默认为123，可在AdminController.cs自行更改

---
**作者:** [刘文昊]