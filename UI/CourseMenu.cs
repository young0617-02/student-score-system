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
    /// <summary>课程管理菜单（文档 11.8~11.11）。</summary>
    public class CourseMenu
    {
        private readonly DataContext _db;
        private readonly CourseService _course;
        private readonly ScoreService _score;

        public CourseMenu(DataContext db, CourseService course, ScoreService score)
        {
            _db = db;
            _course = course;
            _score = score;
        }

        public void Run()
        {
            while (true)
            {
                ConsoleHelper.ClearScreen();
                ConsoleHelper.Title("课程管理");
                Console.WriteLine("  1. 课程列表        2. 添加课程");
                Console.WriteLine("  3. 修改课程        4. 删除课程");
                Console.WriteLine("  5. 查找课程        6. 课程成绩明细");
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
                    case 5: Search(); break;
                    case 6: ShowScores(); break;
                    case 0: return;
                }
            }
        }

        private void ListAll()
        {
            ConsoleHelper.Title("课程列表");
            Console.WriteLine("  按什么排序？1 课程号  2 课程名  3 学分（高在前）  4 必修优先");
            int sort = ConsoleHelper.ReadInt("  请选择（默认 1）：", 1, 4, 1);
            string sortKey = "code";
            switch (sort)
            {
                case 2: sortKey = "name"; break;
                case 3: sortKey = "credit"; break;
                case 4: sortKey = "required"; break;
                default: sortKey = "code"; break;
            }

            List<Course> list = _course.GetAll(sortKey);
            Dictionary<string, int> counts = _course.GetScoreCountByCourse();
            List<string[]> rows = new List<string[]>();
            double requiredCredits = 0;
            foreach (Course c in list)
            {
                int n;
                int stuCount = counts.TryGetValue(c.Code, out n) ? n : 0;
                if (c.IsRequired) requiredCredits += c.Credit;
                rows.Add(new string[]
                {
                    c.Code, c.Name, c.Credit.ToString("0.##", CultureInfo.InvariantCulture),
                    c.IsRequired ? "必修" : "选修", stuCount.ToString(CultureInfo.InvariantCulture)
                });
            }

            ConsoleHelper.Table(new string[] { "课程号", "课程名称", "学分", "性质", "选课人数" }, rows, "LLRLL");
            Console.WriteLine();
            Console.WriteLine(string.Format("  共 {0} 门课程，必修总学分 {1:0.##}", list.Count, requiredCredits));
            ConsoleHelper.Pause();
        }

        private void Add()
        {
            ConsoleHelper.Title("添加课程");
            string suggested = SuggestCourseCode();
            Console.WriteLine("  建议课程号：" + suggested + "（直接回车采用）");

            string code = ConsoleHelper.ReadOptionalLine("  课程号（如 C001，0 返回）：", true);
            if (code == null) return;
            if (code.Length == 0) code = suggested;

            string name = ConsoleHelper.ReadString("  课程名称：");
            if (name == null) return;
            double credit = ConsoleHelper.ReadDouble("  学分（0.5 ~ 10）：", 0.5, 10, false);
            bool required = ConsoleHelper.Confirm("  是否必修？", true);

            try
            {
                Course c = new Course(code, name, credit, required);
                if (_course.Add(c))
                    ConsoleHelper.Ok(_course.LastMessage);
                else
                    ConsoleHelper.Error(_course.LastMessage);
            }
            catch (Exception ex)
            {
                ConsoleHelper.Error(ex.Message);
            }
            ConsoleHelper.Pause();
        }

        // 待确认范围项：2.1 功能清单列有“修改”，但文档未给演示与规则；按与学生修改一致的最保守方式实现。
        private void Update()
        {
            ConsoleHelper.Title("修改课程");
            string code = ConsoleHelper.ReadOptionalLine("  要修改的课程号（0 返回）：", true);
            if (code == null) return;

            Course target = _db.FindCourse(code);
            if (target == null)
            {
                ConsoleHelper.Error(string.Format("课程号 {0} 不存在", code));
                ConsoleHelper.Pause();
                return;
            }

            Console.WriteLine("  当前信息：" + target);
            Console.WriteLine("  （每项直接回车表示保持不变）");
            Console.WriteLine();

            string newName = target.Name;
            while (true)
            {
                string input = ConsoleHelper.ReadOptionalLine("  课程名称（当前 " + target.Name + "）：", false);
                if (input == null) return;
                if (input.Length == 0) break;
                newName = input;
                break;
            }

            double newCredit = target.Credit;
            while (true)
            {
                string input = ConsoleHelper.ReadOptionalLine("  学分（当前 " + target.Credit.ToString("0.##", CultureInfo.InvariantCulture) + "）：", false);
                if (input == null) return;
                if (input.Length == 0) break;
                double v;
                if (!double.TryParse(input, NumberStyles.Float, CultureInfo.InvariantCulture, out v) || v < 0.5 || v > 10)
                {
                    ConsoleHelper.Error("学分必须在 0.5 ~ 10 之间");
                    continue;
                }
                newCredit = v;
                break;
            }

            bool newRequired = ConsoleHelper.Confirm("  是否必修？", target.IsRequired);

            string newCode = target.Code;
            if (ConsoleHelper.Confirm("  是否修改课程号？", false))
            {
                string input = ConsoleHelper.ReadOptionalLine("  新课程号（如 C001）：", false);
                if (input == null) return;
                if (input.Length > 0) newCode = input;
            }

            try
            {
                Course nv = new Course(newCode, newName, newCredit, newRequired);
                if (_course.Update(target.Code, nv))
                    ConsoleHelper.Ok(_course.LastMessage);
                else
                    ConsoleHelper.Error(_course.LastMessage);
            }
            catch (Exception ex)
            {
                ConsoleHelper.Error(ex.Message);
            }
            ConsoleHelper.Pause();
        }

        private void Delete()
        {
            ConsoleHelper.Title("删除课程");
            string code = ConsoleHelper.ReadOptionalLine("  要删除的课程号（0 返回）：", true);
            if (code == null) return;

            Course target = _db.FindCourse(code);
            if (target == null)
            {
                ConsoleHelper.Error(string.Format("课程号 {0} 不存在", code));
                ConsoleHelper.Pause();
                return;
            }

            int scoreCount = _score.GetByCourse(target.Code).Count;
            Console.WriteLine();
            ConsoleHelper.Warn("即将删除：" + target);
            if (scoreCount > 0)
                ConsoleHelper.Warn("该课程的 " + scoreCount + " 条成绩记录也会一并删除！");
            ConsoleHelper.Warn("（如果只是本学期不开课，建议保留课程，不要删）");

            if (!ConsoleHelper.Confirm("  确认删除？此操作不可撤销", false))
            {
                Console.WriteLine("  已取消");
                ConsoleHelper.Pause();
                return;
            }

            if (_course.Delete(target.Code))
                ConsoleHelper.Ok(_course.LastMessage);
            else
                ConsoleHelper.Error(_course.LastMessage);
            ConsoleHelper.Pause();
        }

        // 待确认范围项：2.1 功能清单列有“查找”，文档未给演示与规则；按最保守方式实现。
        private void Search()
        {
            ConsoleHelper.Title("查找课程");
            string keyword = ConsoleHelper.ReadOptionalLine("  关键字（课程号或课程名，0 返回）：", true);
            if (keyword == null) return;

            List<Course> list = _course.Search(keyword);
            List<string[]> rows = new List<string[]>();
            foreach (Course c in list)
            {
                rows.Add(new string[]
                {
                    c.Code, c.Name, c.Credit.ToString("0.##", CultureInfo.InvariantCulture),
                    c.IsRequired ? "必修" : "选修"
                });
            }
            ConsoleHelper.Table(new string[] { "课程号", "课程名称", "学分", "性质" }, rows, "LLRL");
            Console.WriteLine();
            Console.WriteLine(string.Format("  找到 {0} 门课程", list.Count));
            ConsoleHelper.Pause();
        }

        // 待确认范围项：2.1 功能清单未列“课程成绩明细”，按文档 11.11 保留入口，按最保守方式实现。
        private void ShowScores()
        {
            ConsoleHelper.Title("课程成绩明细");
            string code = ConsoleHelper.ReadOptionalLine("  课程号（0 返回）：", true);
            if (code == null) return;

            Course course = _db.FindCourse(code);
            if (course == null)
            {
                ConsoleHelper.Error(string.Format("课程号 {0} 不存在", code));
                ConsoleHelper.Pause();
                return;
            }

            Console.WriteLine(string.Format("  {0} {1} {2:0.##}学分 {3}",
                course.Code, course.Name, course.Credit, course.IsRequired ? "必修" : "选修"));
            Console.WriteLine();

            List<Score> scores = _score.GetByCourse(course.Code);
            List<string[]> rows = new List<string[]>();
            int passCount = 0;
            double sum = 0;
            double max = 0;
            double min = 0;
            for (int i = 0; i < scores.Count; i++)
            {
                Score sc = scores[i];
                Student stu = _db.FindStudent(sc.StudentId);
                rows.Add(new string[]
                {
                    (i + 1).ToString(CultureInfo.InvariantCulture),
                    sc.StudentId,
                    stu != null ? stu.Name : "?",
                    stu != null ? stu.ClassName : "?",
                    sc.Value.ToString("0.##", CultureInfo.InvariantCulture),
                    sc.Level.ToString()
                });
                sum += sc.Value;
                if (i == 0 || sc.Value > max) max = sc.Value;
                if (i == 0 || sc.Value < min) min = sc.Value;
                if (sc.IsPass) passCount++;
            }

            ConsoleHelper.Table(new string[] { "名次", "学号", "姓名", "班级", "分数", "等级" }, rows, "RLLLRL");
            Console.WriteLine();
            double avg = scores.Count > 0 ? sum / scores.Count : 0;
            double passRate = scores.Count > 0 ? (double)passCount / scores.Count : 0;
            Console.WriteLine(string.Format("  共 {0} 人，平均 {1:0.##} 分，最高 {2:0.##}，最低 {3:0.##}，及格率 {4}",
                scores.Count, avg, max, min, (passRate * 100).ToString("0.##", CultureInfo.InvariantCulture) + "%"));
            ConsoleHelper.Pause();
        }

        private string SuggestCourseCode()
        {
            int max = 0;
            bool any = false;
            foreach (Course c in _db.Courses)
            {
                string s = c.Code ?? string.Empty;
                if (s.Length > 1 && (s[0] == 'C' || s[0] == 'c'))
                {
                    int n;
                    if (int.TryParse(s.Substring(1), out n))
                    {
                        any = true;
                        if (n > max) max = n;
                    }
                }
            }
            if (!any) return "C001";
            return "C" + (max + 1).ToString("D3", CultureInfo.InvariantCulture);
        }
    }
}
