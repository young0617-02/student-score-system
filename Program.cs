using System;
using System.IO;
using System.Text;
using StudentScoreSystem.Common;
using StudentScoreSystem.Data;
using StudentScoreSystem.Services;
using StudentScoreSystem.UI;

namespace StudentScoreSystem
{
    /// <summary>组合根：编码、数据目录、Load、装配服务、主菜单、退出兜底保存（文档 3.4/9.1；R7 只读保护）。</summary>
    internal static class Program
    {
        public static void Main(string[] args)
        {
            // ① 控制台编码（重定向时可能抛异常，忽略）
            try
            {
                Console.OutputEncoding = Encoding.UTF8;
            }
            catch (Exception)
            {
            }

            try
            {
                Console.Title = "学生成绩管理系统 v1.0";
                Console.WindowWidth = Math.Max(Console.WindowWidth, 90);
            }
            catch (Exception)
            {
            }

            // ② 数据层：默认 exe 旁 Data，支持命令行第一参数指定目录（S1 待确认实现）
            string dataDir = (args != null && args.Length > 0) ? args[0] : "Data";
            DataContext db = new DataContext(dataDir);

            Console.WriteLine("正在加载数据……");
            bool loaded = db.Load();
            if (!loaded)
            {
                // R7：加载失败进入只读模式，不保存、不覆盖原文件
                ConsoleHelper.Error("数据加载失败：" + db.LastError);
                ConsoleHelper.Warn("当前为只读模式：不会保存任何修改，原文件不会被覆盖。");
                Console.WriteLine("  建议先手工备份原文件后排查。");
                Console.WriteLine("  按回车继续（仅可查看），或直接关闭窗口退出。");
                Console.ReadLine();
            }
            else
            {
                ConsoleHelper.Ok(string.Format("数据加载完成：学生 {0} 人、课程 {1} 门、成绩 {2} 条",
                    db.Students.Count, db.Courses.Count, db.Scores.Count));
                Console.WriteLine("  数据目录：" + Path.GetFullPath(db.DataDirectory));
            }

            // ③ 装配五个服务
            StudentService studentSvc = new StudentService(db);
            CourseService courseSvc = new CourseService(db);
            ScoreService scoreSvc = new ScoreService(db);
            StatisticsService statSvc = new StatisticsService(db);
            ReportService reportSvc = new ReportService(db, statSvc, studentSvc, courseSvc);

            MainMenu menu = new MainMenu(db, studentSvc, courseSvc, scoreSvc, statSvc, reportSvc);
            menu.Run();

            // ④ 退出前兜底保存：R7 只读模式不执行保存
            if (!db.IsReadOnly)
            {
                if (!db.Save())
                {
                    Console.WriteLine("× 退出前保存失败：" + db.LastError);
                    Console.WriteLine("  按回车退出。");
                    Console.ReadLine();
                }
            }

            Console.WriteLine();
            Console.WriteLine("感谢使用，再见！");
        }
    }
}
