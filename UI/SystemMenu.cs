using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using StudentScoreSystem.Common;
using StudentScoreSystem.Data;
using StudentScoreSystem.Services;

namespace StudentScoreSystem.UI
{
    /// <summary>系统工具菜单（文档 11.27~11.29；重新加载/恢复演示数据为待确认范围项，按 8.3 保守实现）。</summary>
    public class SystemMenu
    {
        private readonly DataContext _db;
        private readonly ReportService _report;

        public SystemMenu(DataContext db, ReportService report)
        {
            _db = db;
            _report = report;
        }

        public void Run()
        {
            while (true)
            {
                ConsoleHelper.ClearScreen();
                ConsoleHelper.Title("系统工具");
                Console.WriteLine("  1. 数据备份        2. 导出成绩明细 CSV");
                Console.WriteLine("  3. 重新加载        4. 恢复演示数据");
                Console.WriteLine("  5. 查看数据文件位置");
                Console.WriteLine("  0. 返回上级");
                Console.WriteLine();

                int choice = ConsoleHelper.ReadMenuChoice(5);
                if (choice < 0) continue;

                switch (choice)
                {
                    case 1: Backup(); break;
                    case 2: ExportWideCsv(); break;
                    case 3: Reload(); break;
                    case 4: RestoreSeed(); break;
                    case 5: ViewFiles(); break;
                    case 0: return;
                }
            }
        }

        private void Backup()
        {
            ConsoleHelper.Title("数据备份");
            string dir = _db.Backup();
            if (dir == null)
            {
                ConsoleHelper.Error("备份失败：" + _db.LastError);
            }
            else
            {
                ConsoleHelper.Ok("已备份到：" + Path.GetFullPath(dir));
                string[] all = Directory.GetFiles(dir, "*.csv");
                Console.WriteLine(string.Format("  备份目录现有 {0} 个文件，最近几个：", all.Length));
                string[] prefixes = new string[] { "students", "scores", "courses" };
                foreach (string prefix in prefixes)
                {
                    string latest = FindLatest(dir, prefix);
                    if (latest != null)
                        Console.WriteLine("    " + Path.GetFileName(latest));
                }
            }
            ConsoleHelper.Pause();
        }

        private static string FindLatest(string dir, string prefix)
        {
            string[] files = Directory.GetFiles(dir, prefix + "_*.csv");
            if (files.Length == 0) return null;
            return files
                .OrderByDescending(f => File.GetLastWriteTime(f))
                .ThenByDescending(f => Path.GetFileName(f), StringComparer.Ordinal)
                .First();
        }

        private void ExportWideCsv()
        {
            ConsoleHelper.Title("导出成绩明细 CSV");
            Console.WriteLine("  会把学号、姓名、班级、课程、分数、等级、绩点全部摊平成一张表，");
            Console.WriteLine("  用 Excel 打开可以直接做透视表。");
            if (!ConsoleHelper.Confirm("  确认导出？", true))
            {
                Console.WriteLine("  已取消");
                ConsoleHelper.Pause();
                return;
            }

            string path = _report.ExportWideCsv();
            if (path == null)
                ConsoleHelper.Error(_report.LastMessage);
            else
                ConsoleHelper.Ok(_report.LastMessage);
            ConsoleHelper.Pause();
        }

        // 待确认范围项：2.1 功能清单列有“重新加载”，文档未给失败行为；按最保守方式实现（失败进入只读，不覆盖原文件）。
        private void Reload()
        {
            ConsoleHelper.Title("重新加载数据");
            if (_db.IsReadOnly)
            {
                ConsoleHelper.Error("当前为只读模式（数据加载失败），不能重新加载覆盖内存");
                ConsoleHelper.Pause();
                return;
            }

            if (_db.Load())
            {
                ConsoleHelper.Ok(string.Format("数据已重新加载：学生 {0} 人、课程 {1} 门、成绩 {2} 条",
                    _db.Students.Count, _db.Courses.Count, _db.Scores.Count));
            }
            else
            {
                ConsoleHelper.Error("重新加载失败：" + _db.LastError);
            }
            ConsoleHelper.Pause();
        }

        // 待确认范围项：2.1 功能清单列有“恢复演示数据”，按文档 8.3 两次确认 + 自动备份实现。
        private void RestoreSeed()
        {
            ConsoleHelper.SubTitle("恢复为演示数据");
            ConsoleHelper.Warn("这会清空当前全部数据，替换成最初那 6 个学生 / 5 门课 / 25 条成绩！");

            Console.WriteLine();
            if (!ConsoleHelper.Confirm("  确认要清空并恢复？", false))
            {
                Console.WriteLine("  已取消");
                ConsoleHelper.Pause();
                return;
            }

            string backupDir = _db.Backup();
            if (backupDir != null)
            {
                ConsoleHelper.Ok("已自动备份到：" + Path.GetFullPath(backupDir));
            }
            else
            {
                ConsoleHelper.Warn("自动备份失败，继续操作会有数据丢失风险");
                if (!ConsoleHelper.Confirm("  仍要继续？", false))
                {
                    Console.WriteLine("  已取消");
                    ConsoleHelper.Pause();
                    return;
                }
            }

            if (!ConsoleHelper.Confirm("  最后确认：真的要清空全部数据吗？", false))
            {
                Console.WriteLine("  已取消");
                ConsoleHelper.Pause();
                return;
            }

            if (_db.RestoreSeed())
                ConsoleHelper.Ok("已恢复为演示数据：学生 6 人、课程 5 门、成绩 25 条");
            else
                ConsoleHelper.Error("恢复失败：" + _db.LastError);
            ConsoleHelper.Pause();
        }

        private void ViewFiles()
        {
            ConsoleHelper.Title("数据文件位置");
            Console.WriteLine("  数据目录：" + Path.GetFullPath(_db.DataDirectory));
            Console.WriteLine();

            string[] names = new string[] { "courses.csv", "scores.csv", "students.csv" };
            Console.WriteLine("  CSV 文件：");
            foreach (string name in names)
            {
                string path = Path.Combine(_db.DataDirectory, name);
                if (File.Exists(path))
                {
                    FileInfo fi = new FileInfo(path);
                    Console.WriteLine(string.Format("    {0}  {1} 字节  修改于 {2:yyyy-MM-dd HH:mm:ss}",
                        ConsoleHelper.PadRight(name, 20), fi.Length, fi.LastWriteTime));
                }
                else
                {
                    Console.WriteLine(string.Format("    {0}  （不存在）", ConsoleHelper.PadRight(name, 20)));
                }
            }
            Console.WriteLine();

            Console.WriteLine("  行数核对（含表头）：");
            foreach (string name in names)
            {
                string path = Path.Combine(_db.DataDirectory, name);
                int lines = 0;
                if (File.Exists(path))
                    lines = File.ReadAllLines(path, Encoding.UTF8).Length;
                Console.WriteLine(string.Format("    {0}  {1} 行", ConsoleHelper.PadRight(name, 15), lines));
            }
            ConsoleHelper.Pause();
        }
    }
}
