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
    /// <summary>成绩管理菜单（文档 11.12~11.19）。</summary>
    public class ScoreMenu
    {
        private readonly DataContext _db;
        private readonly ScoreService _score;
        private readonly StudentService _student;
        private readonly CourseService _course;

        public ScoreMenu(DataContext db, ScoreService score, StudentService student, CourseService course)
        {
            _db = db;
            _score = score;
            _student = student;
            _course = course;
        }

        public void Run()
        {
            while (true)
            {
                ConsoleHelper.ClearScreen();
                ConsoleHelper.Title("成绩管理");
                Console.WriteLine("  1. 成绩列表        2. 录入成绩");
                Console.WriteLine("  3. 修改成绩        4. 删除成绩");
                Console.WriteLine("  5. 按条件查询      6. 不及格名单");
                Console.WriteLine("  0. 返回上级");
                Console.WriteLine();

                int choice = ConsoleHelper.ReadMenuChoice(6);
                if (choice < 0) continue;

                switch (choice)
                {
                    case 1: ListAll(); break;
                    case 2: Add(); break;
                    case 3: Update(); break;
                    case 4: Delete(); break;
                    case 5: Query(); break;
                    case 6: Failing(); break;
                    case 0: return;
                }
            }
        }

        private void ListAll()
        {
            ConsoleHelper.Title("成绩列表");
            List<string> classes = _student.GetAllClassNames();
            Console.WriteLine("  可查看范围：0 全校  " + string.Join("  ", classes.ToArray()));
            string className = ConsoleHelper.ReadOptionalLine("  输入班级名（回车 = 全校，0 返回）：", true);
            if (className == null) return;

            HashSet<string> ids = null;
            if (!string.IsNullOrWhiteSpace(className))
            {
                ids = new HashSet<string>(
                    _db.Students.Where(s => string.Equals(s.ClassName, className, StringComparison.OrdinalIgnoreCase)).Select(s => s.Id),
                    StringComparer.OrdinalIgnoreCase);
            }

            List<Score> scores = new List<Score>();
            foreach (Score sc in _score.GetAll())
            {
                if (ids == null || ids.Contains(sc.StudentId))
                    scores.Add(sc);
            }

            List<string[]> rows = new List<string[]>();
            double sum = 0;
            int failCount = 0;
            foreach (Score sc in scores)
            {
                Student stu = _db.FindStudent(sc.StudentId);
                Course c = _db.FindCourse(sc.CourseCode);
                rows.Add(new string[]
                {
                    sc.StudentId,
                    stu != null ? stu.Name : "?",
                    sc.CourseCode,
                    c != null ? c.Name : "?",
                    sc.Value.ToString("0.##", CultureInfo.InvariantCulture),
                    sc.Level.ToString(),
                    sc.IsPass ? "√" : "×"
                });
                sum += sc.Value;
                if (!sc.IsPass) failCount++;
            }

            ConsoleHelper.Table(new string[] { "学号", "姓名", "课程号", "课程名称", "分数", "等级", "及格" }, rows, "LLLRLLL");
            Console.WriteLine();
            double avg = scores.Count > 0 ? sum / scores.Count : 0;
            Console.WriteLine(string.Format("  共 {0} 条，平均 {1:0.##} 分，不及格 {2} 条", scores.Count, avg, failCount));
            ConsoleHelper.Pause();
        }

        private void Add()
        {
            ConsoleHelper.Title("录入成绩");
            List<Student> students = _student.GetAll();
            Console.WriteLine("  可用学生：");
            List<string[]> stuRows = new List<string[]>();
            for (int i = 0; i < students.Count; i++)
            {
                Student s = students[i];
                stuRows.Add(new string[]
                {
                    (i + 1).ToString(CultureInfo.InvariantCulture), s.Id, s.Name, s.ClassName
                });
            }
            ConsoleHelper.Table(new string[] { "序号", "学号", "姓名", "班级" }, stuRows, "RLLL");

            int sIdx = ConsoleHelper.ReadInt("  选择学生序号（0 返回）：", 0, students.Count, true);
            if (sIdx == 0) return;
            Student stu = students[sIdx - 1];

            List<Course> courses = _course.GetAll();
            HashSet<string> taken = new HashSet<string>(
                _score.GetByStudent(stu.Id).Select(x => x.CourseCode), StringComparer.OrdinalIgnoreCase);

            Console.WriteLine("  可用课程（★ 表示该生已有成绩）：");
            List<string[]> couRows = new List<string[]>();
            for (int i = 0; i < courses.Count; i++)
            {
                Course c = courses[i];
                couRows.Add(new string[]
                {
                    (i + 1).ToString(CultureInfo.InvariantCulture),
                    c.Code,
                    c.Name,
                    c.Credit.ToString("0.##", CultureInfo.InvariantCulture),
                    taken.Contains(c.Code) ? "★" : ""
                });
            }
            ConsoleHelper.Table(new string[] { "序号", "课程号", "课程名称", "学分", "已有" }, couRows, "RLLRL");

            int cIdx = ConsoleHelper.ReadInt("  选择课程序号（0 返回）：", 0, courses.Count, true);
            if (cIdx == 0) return;
            Course course = courses[cIdx - 1];

            double value = ConsoleHelper.ReadDouble("  分数（0 ~ 100）：", 0, 100, false);
            DateTime defaultDate = DateTime.Today;
            DateTime examDate = ConsoleHelper.ReadDate("  考试日期（默认 " + defaultDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + "，直接回车用默认）：", defaultDate);

            try
            {
                Score sc = new Score(stu.Id, course.Code, value, examDate);
                if (_score.Add(sc))
                {
                    ConsoleHelper.Ok(_score.LastMessage);
                    Console.WriteLine(string.Format("  等级：{0}，绩点：{1:0.##}", sc.Level, sc.GradePoint));
                }
                else
                {
                    ConsoleHelper.Error(_score.LastMessage);
                }
            }
            catch (Exception ex)
            {
                ConsoleHelper.Error(ex.Message);
            }
            ConsoleHelper.Pause();
        }

        private void Update()
        {
            ConsoleHelper.Title("修改成绩");
            string studentId = ConsoleHelper.ReadOptionalLine("  学号（0 返回）：", true);
            if (studentId == null) return;

            Student stu = _db.FindStudent(studentId);
            if (stu == null)
            {
                ConsoleHelper.Error(string.Format("学号 {0} 不存在", studentId));
                ConsoleHelper.Pause();
                return;
            }

            List<Score> scores = _score.GetByStudent(stu.Id);
            Console.WriteLine("  " + stu.Name + " 的成绩：");
            List<string[]> rows = new List<string[]>();
            for (int i = 0; i < scores.Count; i++)
            {
                Score sc = scores[i];
                Course c = _db.FindCourse(sc.CourseCode);
                rows.Add(new string[]
                {
                    (i + 1).ToString(CultureInfo.InvariantCulture),
                    sc.CourseCode,
                    c != null ? c.Name : "?",
                    sc.Value.ToString("0.##", CultureInfo.InvariantCulture),
                    sc.Level.ToString()
                });
            }
            ConsoleHelper.Table(new string[] { "序号", "课程号", "课程名称", "当前分数", "等级" }, rows, "RLLRL");

            int idx = ConsoleHelper.ReadInt("  选择要修改的序号（0 返回）：", 0, scores.Count, true);
            if (idx == 0) return;
            Score target = scores[idx - 1];

            Console.WriteLine(string.Format("  当前：{0} {1:0.##} 分（{2}）",
                target.CourseCode, target.Value, target.Level));
            double newValue = ConsoleHelper.ReadDouble("  新分数（0 ~ 100）：", 0, 100, false);
            DateTime newDate = ConsoleHelper.ReadDate(
                "  考试日期（默认 " + target.ExamDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + "，直接回车用默认）：",
                target.ExamDate);

            if (_score.Update(target.StudentId, target.CourseCode, newValue, newDate))
                ConsoleHelper.Ok(_score.LastMessage);
            else
                ConsoleHelper.Error(_score.LastMessage);
            ConsoleHelper.Pause();
        }

        private void Delete()
        {
            ConsoleHelper.Title("删除成绩");
            string studentId = ConsoleHelper.ReadOptionalLine("  学号（0 返回）：", true);
            if (studentId == null) return;

            Student stu = _db.FindStudent(studentId);
            if (stu == null)
            {
                ConsoleHelper.Error(string.Format("学号 {0} 不存在", studentId));
                ConsoleHelper.Pause();
                return;
            }

            List<Score> scores = _score.GetByStudent(stu.Id);
            List<string[]> rows = new List<string[]>();
            for (int i = 0; i < scores.Count; i++)
            {
                Score sc = scores[i];
                Course c = _db.FindCourse(sc.CourseCode);
                rows.Add(new string[]
                {
                    (i + 1).ToString(CultureInfo.InvariantCulture),
                    sc.CourseCode,
                    c != null ? c.Name : "?",
                    sc.Value.ToString("0.##", CultureInfo.InvariantCulture)
                });
            }
            ConsoleHelper.Table(new string[] { "序号", "课程号", "课程名称", "分数" }, rows, "RLLR");

            int idx = ConsoleHelper.ReadInt("  选择要删除的序号（0 返回）：", 0, scores.Count, true);
            if (idx == 0) return;
            Score target = scores[idx - 1];

            Console.WriteLine();
            ConsoleHelper.Warn(string.Format("即将删除：{0} {1} 的成绩 {2:0.##} 分",
                target.StudentId, target.CourseCode, target.Value));

            if (!ConsoleHelper.Confirm("  确认删除？", false))
            {
                Console.WriteLine("  已取消");
                ConsoleHelper.Pause();
                return;
            }

            if (_score.Delete(target.StudentId, target.CourseCode))
                ConsoleHelper.Ok(_score.LastMessage);
            else
                ConsoleHelper.Error(_score.LastMessage);
            ConsoleHelper.Pause();
        }

        private void Query()
        {
            ConsoleHelper.Title("按条件查询成绩");
            Console.WriteLine("  任意条件都可以直接回车跳过");
            string keyword = ConsoleHelper.ReadOptionalLine("  学生关键字（学号或姓名，回车跳过）：", false);
            if (keyword == null) return;
            string code = ConsoleHelper.ReadOptionalLine("  课程号（回车跳过）：", false);
            if (code == null) return;
            double min = ConsoleHelper.ReadDouble("  最低分（默认 0）：", 0, 100, 0);
            double max = ConsoleHelper.ReadDouble("  最高分（默认 100）：", 0, 100, 100);

            List<Score> list = _score.Query(keyword, code, min, max);
            List<string[]> rows = new List<string[]>();
            foreach (Score sc in list)
            {
                Student stu = _db.FindStudent(sc.StudentId);
                Course c = _db.FindCourse(sc.CourseCode);
                rows.Add(new string[]
                {
                    sc.StudentId,
                    stu != null ? stu.Name : "?",
                    sc.CourseCode,
                    c != null ? c.Name : "?",
                    sc.Value.ToString("0.##", CultureInfo.InvariantCulture),
                    sc.Level.ToString()
                });
            }
            ConsoleHelper.Table(new string[] { "学号", "姓名", "课程号", "课程名称", "分数", "等级" }, rows, "LLLRLL");
            Console.WriteLine();
            Console.WriteLine(string.Format("  共 {0} 条记录", list.Count));
            ConsoleHelper.Pause();
        }

        private void Failing()
        {
            ConsoleHelper.Title("不及格名单（补考名单）");
            List<Score> list = _score.GetFailing();
            List<string[]> rows = new List<string[]>();
            foreach (Score sc in list)
            {
                Student stu = _db.FindStudent(sc.StudentId);
                Course c = _db.FindCourse(sc.CourseCode);
                rows.Add(new string[]
                {
                    sc.StudentId,
                    stu != null ? stu.Name : "?",
                    stu != null ? stu.ClassName : "?",
                    sc.CourseCode,
                    c != null ? c.Name : "?",
                    sc.Value.ToString("0.##", CultureInfo.InvariantCulture),
                    (Score.PassLine - sc.Value).ToString("0.##", CultureInfo.InvariantCulture)
                });
            }
            ConsoleHelper.Table(new string[] { "学号", "姓名", "班级", "课程号", "课程名称", "分数", "差几分" }, rows, "LLLLLRR");
            Console.WriteLine();
            ConsoleHelper.Warn(string.Format("共 {0} 人次不及格", list.Count));

            Console.WriteLine();
            Console.WriteLine("  按课程汇总：");
            var summary = list
                .GroupBy(x => x.CourseCode)
                .Select(g => new
                {
                    Code = g.Key,
                    Name = _db.FindCourse(g.Key) != null ? _db.FindCourse(g.Key).Name : "?",
                    Count = g.Count()
                })
                .OrderByDescending(x => x.Count)
                .ToList();
            foreach (var item in summary)
                Console.WriteLine(string.Format("    {0} {1}：{2} 人不及格", item.Code, item.Name, item.Count));
            ConsoleHelper.Pause();
        }
    }
}
