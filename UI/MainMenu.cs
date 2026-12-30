using System;
using StudentScoreSystem.Common;
using StudentScoreSystem.Data;
using StudentScoreSystem.Services;

namespace StudentScoreSystem.UI
{
    /// <summary>主菜单：横幅、概览、事件循环与子菜单分派（文档 8.1/11.1）。</summary>
    public class MainMenu
    {
        private readonly DataContext _db;
        private readonly StudentService _student;
        private readonly CourseService _course;
        private readonly ScoreService _score;
        private readonly StatisticsService _stat;
        private readonly ReportService _report;

        public MainMenu(DataContext db, StudentService student, CourseService course,
            ScoreService score, StatisticsService stat, ReportService report)
        {
            _db = db;
            _student = student;
            _course = course;
            _score = score;
            _stat = stat;
            _report = report;
        }

        public void Run()
        {
            while (true)
            {
                ConsoleHelper.ClearScreen();
                ShowBanner();
                ShowOverview();

                Console.WriteLine();
                Console.WriteLine("  1. 学生管理        2. 课程管理");
                Console.WriteLine("  3. 成绩管理        4. 统计报表");
                Console.WriteLine("  5. 系统工具        0. 退出系统");
                Console.WriteLine();

                int choice = ConsoleHelper.ReadMenuChoice(5);
                if (choice < 0) continue;

                switch (choice)
                {
                    case 1:
                        new StudentMenu(_db, _student, _score).Run();
                        break;
                    case 2:
                        new CourseMenu(_db, _course, _score).Run();
                        break;
                    case 3:
                        new ScoreMenu(_db, _score, _student, _course).Run();
                        break;
                    case 4:
                        new ReportMenu(_db, _stat, _report, _student, _course).Run();
                        break;
                    case 5:
                        new SystemMenu(_db, _report).Run();
                        break;
                    case 0:
                        return;
                    default:
                        ConsoleHelper.Error("无效选项");
                        ConsoleHelper.Pause();
                        break;
                }
            }
        }

        private void ShowBanner()
        {
            Console.WriteLine(new string('=', 78));
            Console.WriteLine("           学 生 成 绩 管 理 系 统   v1.0");
            Console.WriteLine("        Student Score Management System");
            Console.WriteLine(new string('=', 78));
        }

        private void ShowOverview()
        {
            OverviewStat ov = _stat.GetOverview();
            Console.WriteLine(string.Format("  学生 {0} 人 | 课程 {1} 门 | 成绩 {2} 条 | 全校平均 {3:0.##} 分 | 不及格 {4} 人次",
                ov.StudentCount, ov.CourseCount, ov.ScoreCount, ov.Average, ov.FailCount));
            if (ov.ScoreCount > 0)
                Console.WriteLine(string.Format("  最高分：{0}（{1} {2:0.##} 分）", ov.MaxStudentName, ov.MaxCourseName, ov.MaxScore));
            else
                Console.WriteLine("  最高分：暂无成绩");
        }
    }
}
