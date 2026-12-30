using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using StudentScoreSystem.Data;
using StudentScoreSystem.Services;

namespace StudentScoreSystem.Tests
{
    /// <summary>P7 验收用测试宿主：输入构造、进程内菜单捕获、真实进程运行、输出归一化。</summary>
    internal static class TestHost
    {
        public static string In(params string[] lines)
        {
            return string.Join("\n", lines) + "\n";
        }

        public static string RunMenu(Action action, string input)
        {
            TextWriter oldOut = Console.Out;
            TextReader oldIn = Console.In;
            StringWriter sw = new StringWriter();
            try
            {
                Console.SetIn(new StringReader(input));
                Console.SetOut(sw);
                action();
            }
            finally
            {
                Console.SetOut(oldOut);
                Console.SetIn(oldIn);
            }
            return sw.ToString();
        }

        public static string RunProcess(string dataDir, string input)
        {
            string exe = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "StudentScoreSystem.exe");
            if (!File.Exists(exe))
                exe = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\..\..\..\bin\Debug\net48\StudentScoreSystem.exe"));

            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = exe;
            psi.Arguments = "\"" + dataDir + "\"";
            psi.UseShellExecute = false;
            psi.RedirectStandardInput = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            psi.StandardOutputEncoding = Encoding.UTF8;
            psi.StandardErrorEncoding = Encoding.UTF8;
            psi.CreateNoWindow = true;

            using (Process p = Process.Start(psi))
            {
                if (input.Length > 0)
                    p.StandardInput.Write(input);
                p.StandardInput.Close();
                string output = p.StandardOutput.ReadToEnd();
                p.WaitForExit();
                return output;
            }
        }

        public static void WithSeed(Action<DataContext, StudentService, CourseService, ScoreService, StatisticsService, ReportService> action)
        {
            using (TempDir tmp = new TempDir())
            {
                DataContext db = new DataContext(tmp.Path);
                db.Load();
                StudentService student = new StudentService(db);
                CourseService course = new CourseService(db);
                ScoreService score = new ScoreService(db);
                StatisticsService stat = new StatisticsService(db);
                ReportService report = new ReportService(db, stat, student, course);
                action(db, student, course, score, stat, report);
            }
        }

        public static string Normalize(string text, string dataDir)
        {
            string s = text ?? string.Empty;
            if (!string.IsNullOrEmpty(dataDir))
            {
                s = s.Replace(dataDir, "<DATA>");
                try
                {
                    string full = Path.GetFullPath(dataDir);
                    s = s.Replace(full, "<DATA>");
                }
                catch (Exception)
                {
                }
            }
            s = Regex.Replace(s, @"\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}", "<DATETIME>");
            s = Regex.Replace(s, @"\d{8}_\d{6}", "<TS>");
            s = Regex.Replace(s, @"默认 \d{4}-\d{2}-\d{2}", "默认 <TODAY>");
            return s;
        }
    }
}
