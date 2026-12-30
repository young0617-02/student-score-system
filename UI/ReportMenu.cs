using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using StudentScoreSystem.Common;
using StudentScoreSystem.Data;
using StudentScoreSystem.Models;
using StudentScoreSystem.Services;

namespace StudentScoreSystem.UI
{
    /// <summary>统计报表菜单（文档 11.20~11.26）。</summary>
    public class ReportMenu
    {
        private readonly DataContext _db;
        private readonly StatisticsService _stat;
        private readonly ReportService _report;
        private readonly StudentService _student;
        private readonly CourseService _course;

        public ReportMenu(DataContext db, StatisticsService stat, ReportService report,
            StudentService student, CourseService course)
        {
            _db = db;
            _stat = stat;
            _report = report;
            _student = student;
            _course = course;
        }

        public void Run()
        {
            while (true)
            {
                ConsoleHelper.ClearScreen();
                ConsoleHelper.Title("统计报表");
                Console.WriteLine("  1. 个人成绩单      2. 班级成绩报表");
                Console.WriteLine("  3. 全部课程统计    4. 全部班级统计");
                Console.WriteLine("  5. 成绩分布        6. 排行榜");
                Console.WriteLine("  0. 返回上级");
                Console.WriteLine();

                int choice = ConsoleHelper.ReadMenuChoice(6);
                if (choice < 0) continue;

                switch (choice)
                {
                    case 1: StudentReport(); break;
                    case 2: ClassReport(); break;
                    case 3: CourseStats(); break;
                    case 4: ClassStats(); break;
                    case 5: Distribution(); break;
                    case 6: Ranking(); break;
                    case 0: return;
                }
            }
        }

        private void StudentReport()
        {
            string id = ConsoleHelper.ReadOptionalLine("  学号（0 返回）：", true);
            if (id == null) return;

            string text = _report.BuildStudentReport(id);
            if (text == null)
            {
                ConsoleHelper.Error(_report.LastMessage);
            }
            else
            {
                Console.WriteLine();
                Console.Write(text);
            }
            ConsoleHelper.Pause();
        }

        private void ClassReport()
        {
            string className = ConsoleHelper.ReadOptionalLine("  班级名（回车 = 全校，0 返回）：", true);
            if (className == null) return;

            string text = _report.BuildClassReport(className);
            Console.WriteLine();
            Console.Write(text);
            ConsoleHelper.Pause();
        }

        private void CourseStats()
        {
            ConsoleHelper.Title("全部课程统计");
            List<CourseStat> list = _stat.GetAllCourseStats();
            List<string[]> rows = new List<string[]>();
            foreach (CourseStat c in list)
            {
                rows.Add(new string[]
                {
                    c.CourseCode, c.CourseName,
                    c.Credit.ToString("0.##", CultureInfo.InvariantCulture),
                    c.IsRequired ? "必修" : "选修",
                    c.StudentCount.ToString(CultureInfo.InvariantCulture),
                    c.Average.ToString("0.##", CultureInfo.InvariantCulture),
                    c.MaxScore.ToString("0.##", CultureInfo.InvariantCulture),
                    c.MinScore.ToString("0.##", CultureInfo.InvariantCulture),
                    FormatPercent(c.PassRate)
                });
            }
            ConsoleHelper.Table(new string[] { "课程号", "课程名称", "学分", "性质", "人数", "平均分", "最高", "最低", "及格率" }, rows, "LLRLRRRRR");
            Console.WriteLine();

            List<CourseStat> nonEmpty = list.Where(x => x.StudentCount > 0).ToList();
            if (nonEmpty.Count > 0)
            {
                CourseStat lowest = nonEmpty.OrderBy(x => x.Average).First();
                CourseStat highest = nonEmpty.OrderByDescending(x => x.Average).First();
                ConsoleHelper.Warn(string.Format("平均分最低：{0} {1}（{2:0.##} 分）", lowest.CourseCode, lowest.CourseName, lowest.Average));
                ConsoleHelper.Ok(string.Format("平均分最高：{0} {1}（{2:0.##} 分）", highest.CourseCode, highest.CourseName, highest.Average));
            }
            ConsoleHelper.Pause();
        }

        private void ClassStats()
        {
            ConsoleHelper.Title("全部班级统计");
            List<ClassStat> list = _stat.GetAllClassStats();
            List<string[]> rows = new List<string[]>();
            foreach (ClassStat c in list)
            {
                rows.Add(new string[]
                {
                    c.ClassName,
                    c.StudentCount.ToString(CultureInfo.InvariantCulture),
                    c.Average.ToString("0.##", CultureInfo.InvariantCulture),
                    c.MaxScore.ToString("0.##", CultureInfo.InvariantCulture),
                    c.MinScore.ToString("0.##", CultureInfo.InvariantCulture),
                    c.FailCount.ToString(CultureInfo.InvariantCulture),
                    FormatPercent(c.PassRate)
                });
            }
            ConsoleHelper.Table(new string[] { "班级", "人数", "平均分", "最高分", "最低分", "不及格人次", "及格率" }, rows, "LRRRRRR");
            Console.WriteLine();

            Console.WriteLine("  班级平均分排名：");
            List<ClassStat> ranking = _stat.GetClassRanking();
            for (int i = 0; i < ranking.Count; i++)
            {
                ClassStat c = ranking[i];
                Console.WriteLine(string.Format("    {0}. {1}  {2:0.##} 分（{3} 人）",
                    i + 1, c.ClassName, c.Average, c.StudentCount));
            }
            ConsoleHelper.Pause();
        }

        private void Distribution()
        {
            ConsoleHelper.Title("成绩分布");
            List<KeyValuePair<string, int>> dist = _stat.GetDistribution();
            int max = 0;
            foreach (KeyValuePair<string, int> p in dist)
            {
                if (p.Value > max) max = p.Value;
            }

            const int MaxBarWidth = 40;
            Console.WriteLine();
            foreach (KeyValuePair<string, int> p in dist)
            {
                int len = max > 0 ? (int)Math.Round((double)p.Value / max * MaxBarWidth) : 0;
                if (p.Value > 0 && len == 0) len = 1;
                string bar = new string('█', len);
                Console.WriteLine(string.Format("  {0}  {1} {2} 人", p.Key, bar, p.Value));
            }
            Console.WriteLine();

            OverviewStat ov = _stat.GetOverview();
            Console.WriteLine(string.Format("  总计 {0} 条成绩，平均 {1:0.##} 分", ov.ScoreCount, ov.Average));
            ConsoleHelper.Pause();
        }

        private void Ranking()
        {
            ConsoleHelper.Title("排行榜");
            List<string> classes = _student.GetAllClassNames();
            Console.WriteLine("  可选范围：全校  " + string.Join("  ", classes.ToArray()));
            string className = ConsoleHelper.ReadOptionalLine("  班级名（回车 = 全校，0 返回）：", true);
            if (className == null) return;

            string scope = string.IsNullOrWhiteSpace(className) ? string.Empty : className.Trim();
            List<StudentStat> list = _stat.GetStudentRanking(scope);
            List<string[]> rows = new List<string[]>();
            foreach (StudentStat st in list)
            {
                rows.Add(new string[]
                {
                    st.Rank.ToString(CultureInfo.InvariantCulture),
                    st.StudentId,
                    st.Name,
                    st.ClassName,
                    st.CourseCount.ToString(CultureInfo.InvariantCulture),
                    st.TotalScore.ToString("0.##", CultureInfo.InvariantCulture),
                    st.Average.ToString("0.##", CultureInfo.InvariantCulture),
                    st.GradePoint.ToString("0.##", CultureInfo.InvariantCulture),
                    st.FailCount > 0 ? st.FailCount.ToString(CultureInfo.InvariantCulture) : ""
                });
            }
            ConsoleHelper.Table(new string[] { "名次", "学号", "姓名", "班级", "门数", "总分", "平均分", "绩点", "不及格" }, rows, "RLLLRRRRR");
            Console.WriteLine();
            Console.WriteLine(string.Format("  统计范围：{0}，共 {1} 人",
                scope.Length == 0 ? "全校" : scope, list.Count));
            Console.WriteLine("  说明：平均分相同的并列同一名次；未参加考试者不参与排名");
            ConsoleHelper.Pause();
        }

        private static string FormatPercent(double rate)
        {
            return (rate * 100).ToString("0.##", CultureInfo.InvariantCulture) + "%";
        }
    }
}
