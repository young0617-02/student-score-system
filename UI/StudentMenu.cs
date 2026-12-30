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
    /// <summary>学生管理菜单（文档 11.2~11.7）。</summary>
    public class StudentMenu
    {
        private readonly DataContext _db;
        private readonly StudentService _student;
        private readonly ScoreService _score;

        public StudentMenu(DataContext db, StudentService student, ScoreService score)
        {
            _db = db;
            _student = student;
            _score = score;
        }

        public void Run()
        {
            while (true)
            {
                ConsoleHelper.ClearScreen();
                ConsoleHelper.Title("学生管理");
                Console.WriteLine("  1. 学生列表        2. 添加学生");
                Console.WriteLine("  3. 修改学生        4. 删除学生");
                Console.WriteLine("  5. 查找学生        6. 学生成绩明细");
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
            ConsoleHelper.Title("学生列表");
            Console.WriteLine("  按什么排序？1 学号  2 姓名  3 班级  4 年龄（大在前）  5 入学年份");
            int sort = ConsoleHelper.ReadInt("  请选择（默认 1）：", 1, 5, 1);
            string sortKey = "id";
            switch (sort)
            {
                case 2: sortKey = "name"; break;
                case 3: sortKey = "class"; break;
                case 4: sortKey = "age"; break;
                case 5: sortKey = "enroll"; break;
                default: sortKey = "id"; break;
            }

            List<Student> list = _student.GetAll(sortKey);
            List<string[]> rows = new List<string[]>();
            foreach (Student s in list)
            {
                rows.Add(new string[]
                {
                    s.Id, s.Name, s.Gender.ToString(), s.Age.ToString(CultureInfo.InvariantCulture),
                    s.ClassName, s.EnrollYear.ToString(CultureInfo.InvariantCulture)
                });
            }

            ConsoleHelper.Table(new string[] { "学号", "姓名", "性别", "年龄", "班级", "入学年份" }, rows, "LLLRLL");
            Console.WriteLine();
            Console.WriteLine(string.Format("  共 {0} 条记录（排序方式：{1}）", list.Count, sortKey));
            ConsoleHelper.Pause();
        }

        private void Add()
        {
            ConsoleHelper.Title("添加学生");
            string suggested = SuggestStudentId();
            Console.WriteLine("  建议学号：" + suggested + "（直接回车采用）");

            string id = null;
            while (true)
            {
                string input = ConsoleHelper.ReadOptionalLine("  学号（8 位数字，0 返回）：", true);
                if (input == null) return;
                if (input.Length == 0) input = suggested;
                try
                {
                    id = Student.NormalizeId(input);
                }
                catch (Exception ex)
                {
                    ConsoleHelper.Error(ex.Message);
                    continue;
                }
                if (_db.FindStudent(id) != null)
                {
                    ConsoleHelper.Error(string.Format("学号 {0} 已存在", id));
                    continue;
                }
                break;
            }

            string name = ConsoleHelper.ReadString("  姓名：");
            if (name == null) return;
            int gender = ConsoleHelper.ReadInt("  性别（1 男 / 2 女）：", 1, 2, false);
            int age = ConsoleHelper.ReadInt("  年龄（1 ~ 120）：", 1, 120, false);

            List<string> classes = _student.GetAllClassNames();
            if (classes.Count > 0)
                Console.WriteLine("  已有班级：" + string.Join("、", classes.ToArray()));

            string className = ConsoleHelper.ReadString("  班级：");
            if (className == null) return;
            int maxYear = DateTime.Now.Year + 1;
            int enrollYear = ConsoleHelper.ReadInt("  入学年份（如 2023）：", 1900, maxYear, false);

            try
            {
                Student s = new Student(id, name, (Gender)gender, age, className, enrollYear);
                if (_student.Add(s))
                    ConsoleHelper.Ok(_student.LastMessage);
                else
                    ConsoleHelper.Error(_student.LastMessage);
            }
            catch (Exception ex)
            {
                ConsoleHelper.Error(ex.Message);
            }
            ConsoleHelper.Pause();
        }

        private void Update()
        {
            ConsoleHelper.Title("修改学生");
            string id = ConsoleHelper.ReadOptionalLine("  要修改的学号（0 返回）：", true);
            if (id == null) return;

            Student target = _db.FindStudent(id);
            if (target == null)
            {
                ConsoleHelper.Error(string.Format("学号 {0} 不存在", id));
                ConsoleHelper.Pause();
                return;
            }

            Console.WriteLine("  当前信息：" + target);
            Console.WriteLine("  （每项直接回车表示保持不变）");
            Console.WriteLine();

            Student nv = target.Clone();

            while (true)
            {
                string input = ConsoleHelper.ReadOptionalLine("  姓名（当前 " + target.Name + "）：", false);
                if (input == null) return;
                if (input.Length == 0) break;
                if (input.Length > 20) { ConsoleHelper.Error("姓名不能为空且不超过 20 个字符"); continue; }
                nv.Name = input;
                break;
            }

            while (true)
            {
                string input = ConsoleHelper.ReadOptionalLine("  性别（1 男 / 2 女）（当前 " + (int)target.Gender + "）：", false);
                if (input == null) return;
                if (input.Length == 0) break;
                int g;
                if (!int.TryParse(input, out g) || (g != 1 && g != 2)) { ConsoleHelper.Error("请输入 1 或 2"); continue; }
                nv.Gender = (Gender)g;
                break;
            }

            while (true)
            {
                string input = ConsoleHelper.ReadOptionalLine("  年龄（当前 " + target.Age + "）：", false);
                if (input == null) return;
                if (input.Length == 0) break;
                int a;
                if (!int.TryParse(input, out a) || a < 1 || a > 120) { ConsoleHelper.Error("年龄必须在 1 ~ 120 之间"); continue; }
                nv.Age = a;
                break;
            }

            while (true)
            {
                string input = ConsoleHelper.ReadOptionalLine("  班级（当前 " + target.ClassName + "）：", false);
                if (input == null) return;
                if (input.Length == 0) break;
                nv.ClassName = input;
                break;
            }

            int maxYear = DateTime.Now.Year + 1;
            while (true)
            {
                string input = ConsoleHelper.ReadOptionalLine("  入学年份（当前 " + target.EnrollYear + "）：", false);
                if (input == null) return;
                if (input.Length == 0) break;
                int y;
                if (!int.TryParse(input, out y) || y < 1900 || y > maxYear) { ConsoleHelper.Error("入学年份必须在 1900 ~ " + maxYear + " 之间"); continue; }
                nv.EnrollYear = y;
                break;
            }

            if (ConsoleHelper.Confirm("  是否修改学号？", false))
            {
                string newId = ConsoleHelper.ReadOptionalLine("  新学号（8 位数字）：", false);
                if (newId == null) return;
                if (newId.Length > 0)
                {
                    try { nv.Id = newId; }
                    catch (Exception ex) { ConsoleHelper.Error(ex.Message); ConsoleHelper.Pause(); return; }
                }
            }

            if (_student.Update(target.Id, nv))
                ConsoleHelper.Ok(_student.LastMessage);
            else
                ConsoleHelper.Error(_student.LastMessage);
            ConsoleHelper.Pause();
        }

        private void Delete()
        {
            ConsoleHelper.Title("删除学生");
            string id = ConsoleHelper.ReadOptionalLine("  要删除的学号（0 返回）：", true);
            if (id == null) return;

            Student target = _db.FindStudent(id);
            if (target == null)
            {
                ConsoleHelper.Error(string.Format("学号 {0} 不存在", id));
                ConsoleHelper.Pause();
                return;
            }

            int scoreCount = _score.GetByStudent(target.Id).Count;
            Console.WriteLine();
            ConsoleHelper.Warn("即将删除：" + target);
            if (scoreCount > 0)
                ConsoleHelper.Warn("该学生的 " + scoreCount + " 条成绩记录也会一并删除！");

            if (!ConsoleHelper.Confirm("  确认删除？此操作不可撤销", false))
            {
                Console.WriteLine("  已取消");
                ConsoleHelper.Pause();
                return;
            }

            if (_student.Delete(target.Id))
                ConsoleHelper.Ok(_student.LastMessage);
            else
                ConsoleHelper.Error(_student.LastMessage);
            ConsoleHelper.Pause();
        }

        private void Search()
        {
            ConsoleHelper.Title("查找学生");
            Console.WriteLine("  关键字可以是学号、姓名或班级的一部分");
            string keyword = ConsoleHelper.ReadOptionalLine("  关键字（0 返回）：", true);
            if (keyword == null) return;

            List<Student> list = _student.Search(keyword);
            List<string[]> rows = new List<string[]>();
            foreach (Student s in list)
            {
                rows.Add(new string[]
                {
                    s.Id, s.Name, s.Gender.ToString(), s.Age.ToString(CultureInfo.InvariantCulture),
                    s.ClassName, s.EnrollYear.ToString(CultureInfo.InvariantCulture)
                });
            }
            ConsoleHelper.Table(new string[] { "学号", "姓名", "性别", "年龄", "班级", "入学年份" }, rows, "LLLRLL");
            Console.WriteLine();
            Console.WriteLine(string.Format("  找到 {0} 条记录", list.Count));
            ConsoleHelper.Pause();
        }

        // 待确认范围项：2.1 功能清单未列“学生成绩明细”，当前按文档 11.7 保留入口，按最保守方式实现。
        private void ShowScores()
        {
            ConsoleHelper.Title("学生成绩明细");
            string id = ConsoleHelper.ReadOptionalLine("  学号（0 返回）：", true);
            if (id == null) return;

            Student stu = _db.FindStudent(id);
            if (stu == null)
            {
                ConsoleHelper.Error(string.Format("学号 {0} 不存在", id));
                ConsoleHelper.Pause();
                return;
            }

            Console.WriteLine("  " + stu);
            Console.WriteLine();

            List<Score> scores = _score.GetByStudent(stu.Id);
            List<string[]> rows = new List<string[]>();
            double sum = 0;
            foreach (Score sc in scores)
            {
                Course c = _db.FindCourse(sc.CourseCode);
                string courseName = c != null ? c.Name : "(课程已删除)";
                double credit = c != null ? c.Credit : 0;
                rows.Add(new string[]
                {
                    sc.CourseCode, courseName,
                    credit.ToString("0.#", CultureInfo.InvariantCulture),
                    sc.Value.ToString("0.##", CultureInfo.InvariantCulture),
                    sc.Level.ToString(),
                    sc.GradePoint.ToString("0.##", CultureInfo.InvariantCulture),
                    sc.ExamDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                });
                sum += sc.Value;
            }

            ConsoleHelper.Table(new string[] { "课程号", "课程名称", "学分", "分数", "等级", "绩点", "考试日期" }, rows, "LLRRLLL");
            Console.WriteLine();
            double avg = scores.Count > 0 ? sum / scores.Count : 0;
            Console.WriteLine(string.Format("  共 {0} 门，总分 {1:0.##}，平均分 {2:0.##}", scores.Count, sum, avg));
            ConsoleHelper.Pause();
        }

        private string SuggestStudentId()
        {
            long max = 0;
            bool any = false;
            foreach (Student s in _db.Students)
            {
                long n;
                if (long.TryParse(s.Id, out n))
                {
                    any = true;
                    if (n > max) max = n;
                }
            }
            if (!any) return "20230001";
            return (max + 1).ToString("D8", CultureInfo.InvariantCulture);
        }
    }
}
