using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using StudentScoreSystem.Common;
using StudentScoreSystem.Data;
using StudentScoreSystem.Models;

namespace StudentScoreSystem.Services
{
    /// <summary>报表与导出：只排版/导出，不重算统计口径（文档 7.7/7.8）。</summary>
    public class ReportService
    {
        private readonly DataContext _db;
        private readonly StatisticsService _stat;
        private readonly StudentService _student;
        private readonly CourseService _course;

        public string LastMessage { get; private set; }

        public ReportService(DataContext db, StatisticsService stat, StudentService student, CourseService course)
        {
            _db = db;
            _stat = stat;
            _student = student;
            _course = course;
            LastMessage = string.Empty;
        }

        // ---------- 个人成绩单（文档 7.7） ----------

        public string BuildStudentReport(string studentId)
        {
            Student stu = _db.FindStudent(studentId);
            if (stu == null)
            {
                LastMessage = string.Format("学号 {0} 不存在", studentId);
                return null;
            }

            StudentStat stat = _stat.GetStudentStat(studentId);
            List<Score> scores = _db.Scores
                .Where(s => string.Equals(s.StudentId, studentId, StringComparison.OrdinalIgnoreCase))
                .OrderBy(s => s.CourseCode, StringComparer.Ordinal)
                .ToList();

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("==================== 学 生 成 绩 单 ====================");
            sb.AppendLine(string.Format("学号：{0}    姓名：{1}    性别：{2}", stu.Id, stu.Name, stu.Gender));
            sb.AppendLine(string.Format("班级：{0}    年龄：{1}    入学年份：{2}", stu.ClassName, stu.Age, stu.EnrollYear));
            sb.AppendLine(string.Format("打印时间：{0:yyyy-MM-dd HH:mm:ss}", DateTime.Now));
            sb.AppendLine("------------------------------------------------------");
            sb.AppendLine(FormatScoreRow("课程号", "课程名称", "学分", "分数", "等级", "绩点", "考试日期", false));
            sb.AppendLine("------------------------------------------------------");

            double totalCredit = 0;
            double totalCreditPoint = 0;
            foreach (Score sc in scores)
            {
                Course c = _db.FindCourse(sc.CourseCode);
                string courseName = c != null ? c.Name : "(课程已删除)";
                double credit = c != null ? c.Credit : 0;
                if (sc.IsPass)
                    totalCredit += credit;
                totalCreditPoint += credit * sc.GradePoint;

                sb.AppendLine(FormatScoreRow(
                    sc.CourseCode,
                    courseName,
                    credit.ToString("0.#", CultureInfo.InvariantCulture),
                    sc.Value.ToString("0.##", CultureInfo.InvariantCulture),
                    sc.Level.ToString(),
                    sc.GradePoint.ToString("0.##", CultureInfo.InvariantCulture),
                    sc.ExamDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    true));
            }
            if (scores.Count == 0)
                sb.AppendLine("（该学生暂无成绩记录）");

            sb.AppendLine("------------------------------------------------------");
            sb.AppendLine(string.Format("考试门数：{0}    总分：{1:0.##}    平均分：{2:0.##}",
                stat.CourseCount, stat.TotalScore, stat.Average));
            sb.AppendLine(string.Format("最高分：{0:0.##}    最低分：{1:0.##}    不及格：{2} 门",
                stat.MaxScore, stat.MinScore, stat.FailCount));
            double weightedGpa = totalCredit > 0 ? totalCreditPoint / totalCredit : 0;
            sb.AppendLine(string.Format("已修学分：{0:0.##}    加权平均绩点：{1:0.##}", totalCredit, weightedGpa));

            List<StudentStat> ranking = _stat.GetStudentRanking(stu.ClassName);
            StudentStat self = null;
            foreach (StudentStat item in ranking)
            {
                if (string.Equals(item.StudentId, stu.Id, StringComparison.OrdinalIgnoreCase))
                {
                    self = item;
                    break;
                }
            }
            if (self != null)
                sb.AppendLine(string.Format("班级排名：第 {0} 名 / 共 {1} 人（按平均分）", self.Rank, ranking.Count));

            sb.AppendLine("======================================================");

            LastMessage = "成绩单生成成功";
            return sb.ToString();
        }

        // ---------- 班级成绩报表（11.21/11.22） ----------

        public string BuildClassReport(string className)
        {
            bool all = string.IsNullOrWhiteSpace(className);
            string scopeName = all ? "全校" : className.Trim();

            int studentCount;
            int scoreCount;
            double average;
            double maxScore;
            double minScore;
            double passRate;
            int failCount;
            double stdDev;

            List<Score> failScores;

            if (all)
            {
                OverviewStat ov = _stat.GetOverview();
                studentCount = ov.StudentCount;
                scoreCount = ov.ScoreCount;
                average = ov.Average;
                maxScore = ov.MaxScore;
                minScore = ov.MinScore;
                passRate = ov.PassRate;
                failCount = ov.FailCount;
                stdDev = ov.StdDev;
                failScores = _db.Scores.Where(s => !s.IsPass).ToList();
            }
            else
            {
                ClassStat cs = _stat.GetClassStat(scopeName);
                studentCount = cs.StudentCount;
                scoreCount = cs.ScoreCount;
                average = cs.Average;
                maxScore = cs.MaxScore;
                minScore = cs.MinScore;
                passRate = cs.PassRate;
                failCount = cs.FailCount;
                stdDev = cs.StdDev;

                HashSet<string> ids = new HashSet<string>(
                    _db.Students
                       .Where(s => string.Equals(s.ClassName, scopeName, StringComparison.OrdinalIgnoreCase))
                       .Select(s => s.Id),
                    StringComparer.OrdinalIgnoreCase);
                failScores = _db.Scores
                    .Where(s => !s.IsPass && ids.Contains(s.StudentId))
                    .ToList();
            }

            List<StudentStat> ranking = _stat.GetStudentRanking(all ? string.Empty : scopeName);

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("==================== 班 级 成 绩 报 表 ====================");
            sb.AppendLine("统计范围：" + scopeName);
            sb.AppendLine(string.Format("打印时间：{0:yyyy-MM-dd HH:mm:ss}", DateTime.Now));
            sb.AppendLine("--------------------------------------------------------");
            sb.AppendLine("【概览】");
            sb.AppendLine(string.Format("  学生人数：{0}    成绩条数：{1}", studentCount, scoreCount));
            sb.AppendLine(string.Format("  平均分：{0:0.##}    最高分：{1:0.##}    最低分：{2:0.##}", average, maxScore, minScore));
            sb.AppendLine(string.Format("  及格率：{0}    不及格人次：{1}", FormatPercent(passRate), failCount));
            sb.AppendLine(string.Format("  标准差：{0:0.##}（越小说明全班水平越接近）", stdDev));
            sb.AppendLine();
            sb.AppendLine("【全班排名】");
            sb.AppendLine("名次  学号     姓名          门数     总分   平均分   绩点  不及格");
            sb.AppendLine(new string('-', 67));
            foreach (StudentStat st in ranking)
                sb.AppendLine(FormatRankingRow(st));
            sb.AppendLine();
            sb.AppendLine("【不及格名单】");
            if (failScores.Count == 0)
            {
                sb.AppendLine("  （无不及格）");
            }
            else
            {
                foreach (Score sc in failScores
                    .OrderBy(s => s.StudentId, StringComparer.Ordinal)
                    .ThenBy(s => s.CourseCode, StringComparer.Ordinal))
                {
                    Student stu = _db.FindStudent(sc.StudentId);
                    Course course = _db.FindCourse(sc.CourseCode);
                    string stuName = stu != null ? stu.Name : "(未知学生)";
                    string courseName = course != null ? course.Name : "(课程已删除)";
                    double diff = Score.PassLine - sc.Value;
                    sb.AppendLine(string.Format("  {0} {1}  {2} {3}  {4} 分（差 {5} 分及格）",
                        sc.StudentId, stuName, sc.CourseCode, courseName,
                        sc.Value.ToString("0.##", CultureInfo.InvariantCulture),
                        diff.ToString("0.##", CultureInfo.InvariantCulture)));
                }
            }
            sb.AppendLine("========================================================");

            LastMessage = "班级报表生成成功";
            return sb.ToString();
        }

        // ---------- 宽表导出（文档 7.8 / 11.29） ----------

        public string ExportWideCsv()
        {
            string dir = Path.Combine(_db.DataDirectory, "reports");
            string fileName = "全部成绩明细_" + DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture) + ".csv";
            return ExportWideCsv(Path.Combine(dir, fileName));
        }

        public string ExportWideCsv(string path)
        {
            try
            {
                List<string[]> rows = new List<string[]>();
                foreach (Score sc in _db.Scores
                    .OrderBy(s => s.StudentId, StringComparer.Ordinal)
                    .ThenBy(s => s.CourseCode, StringComparer.Ordinal))
                {
                    Student stu = _db.FindStudent(sc.StudentId);
                    Course course = _db.FindCourse(sc.CourseCode);
                    rows.Add(new string[]
                    {
                        sc.StudentId,
                        stu != null ? stu.Name : string.Empty,
                        stu != null ? stu.ClassName : string.Empty,
                        sc.CourseCode,
                        course != null ? course.Name : string.Empty,
                        course != null ? course.Credit.ToString("0.##", CultureInfo.InvariantCulture) : "0",
                        sc.Value.ToString("0.##", CultureInfo.InvariantCulture),
                        sc.Level.ToString(),
                        sc.GradePoint.ToString("0.##", CultureInfo.InvariantCulture),
                        sc.IsPass ? "及格" : "不及格",
                        sc.ExamDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                    });
                }

                string[] headers = new string[]
                {
                    "学号", "姓名", "班级", "课程号", "课程名称", "学分",
                    "分数", "等级", "绩点", "是否及格", "考试日期"
                };
                // R3：导出宽表 CSV 写 UTF-8 BOM，便于 Excel 直接打开。
                CsvFile.Write(path, headers, rows, true);

                LastMessage = string.Format("已导出 {0} 条记录到 {1}", rows.Count, path);
                return path;
            }
            catch (Exception ex)
            {
                LastMessage = "导出失败：" + ex.Message;
                return null;
            }
        }

        // ---------- 文本保存（7.7 提到 SaveText；范围待确认，按最保守方式实现） ----------

        public bool SaveText(string path, string content)
        {
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);
                // S2（待确认实现）：当前按文档原意使用 UTF-8 无 BOM。
                File.WriteAllText(path, content ?? string.Empty, new UTF8Encoding(false));
                LastMessage = "已保存报表到 " + path;
                return true;
            }
            catch (Exception ex)
            {
                LastMessage = "保存失败：" + ex.Message;
                return false;
            }
        }

        // ---------- 内部排版辅助 ----------

        private static string FormatScoreRow(string code, string courseName, string credit, string value,
            string level, string gpa, string examDate, bool isData)
        {
            string s1 = ConsoleHelper.PadRight(code, 8);
            string s2 = ConsoleHelper.PadRight(courseName, 18);
            string s3 = ConsoleHelper.PadLeft(credit, 6);
            string s4 = ConsoleHelper.PadLeft(value, 6);
            string s5 = ConsoleHelper.PadRight(level, 6);
            string s6 = ConsoleHelper.PadLeft(gpa, 6);
            string s7 = examDate;
            if (!isData)
                return s1 + s2 + s3 + s4 + "  " + s5 + s6 + "  " + s7;
            return s1 + s2 + s3 + s4 + "  " + s5 + s6 + "  " + s7;
        }

        private static string FormatRankingRow(StudentStat st)
        {
            string s0 = ConsoleHelper.PadLeft(st.Rank.ToString(CultureInfo.InvariantCulture), 4);
            string s1 = ConsoleHelper.PadRight(st.StudentId, 8);
            string s2 = ConsoleHelper.PadRight(st.Name, 12);
            string s3 = ConsoleHelper.PadLeft(st.CourseCount.ToString(CultureInfo.InvariantCulture), 4);
            string s4 = ConsoleHelper.PadLeft(st.TotalScore.ToString("0.##", CultureInfo.InvariantCulture), 4);
            string s5 = ConsoleHelper.PadLeft(st.Average.ToString("0.##", CultureInfo.InvariantCulture), 6);
            string s6 = ConsoleHelper.PadLeft(st.GradePoint.ToString("0.##", CultureInfo.InvariantCulture), 4);
            string s7 = st.FailCount.ToString(CultureInfo.InvariantCulture);
            return s0 + "  " + s1 + " " + s2 + "  " + s3 + "     " + s4 + "   " + s5 + "   " + s6 + "  " + s7;
        }

        private static string FormatPercent(double rate)
        {
            return (rate * 100).ToString("0.##", CultureInfo.InvariantCulture) + "%";
        }
    }
}
