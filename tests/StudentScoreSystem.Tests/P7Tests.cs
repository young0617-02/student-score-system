using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using StudentScoreSystem.Data;
using StudentScoreSystem.Models;
using StudentScoreSystem.Services;
using StudentScoreSystem.UI;

namespace StudentScoreSystem.Tests
{
    /// <summary>P7 补齐用例：覆盖 T01~T45 中此前未直接自动化的缺口。</summary>
    internal static class P7Tests
    {
        public static void Run()
        {
            Console.WriteLine();
            Console.WriteLine("== P7 T01~T45 补齐 ==");
            TestRunner.Case("T01 首次运行自动建数据", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    TestRunner.True(db.Load(), "Load 应成功");
                    TestRunner.Equal(6, db.Students.Count, "6 学生");
                    TestRunner.Equal(5, db.Courses.Count, "5 课程");
                    TestRunner.Equal(25, db.Scores.Count, "25 成绩");
                }
            });

            TestRunner.Case("T02 学生列表排序（学号升序）", delegate
            {
                TestHost.WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string output = TestHost.RunMenu(delegate { new StudentMenu(db, student, score).Run(); }, TestHost.In("1", "1", "", "0"));
                    TestRunner.True(output.Contains("共 6 条记录（排序方式：id）"), "排序方式 id");
                    TestRunner.True(output.IndexOf("20230001", StringComparison.Ordinal) < output.IndexOf("20230006", StringComparison.Ordinal), "学号升序");
                });
            });

            TestRunner.Case("T03 学生列表排序（年龄降序）", delegate
            {
                TestHost.WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string output = TestHost.RunMenu(delegate { new StudentMenu(db, student, score).Run(); }, TestHost.In("1", "4", "", "0"));
                    TestRunner.True(output.Contains("排序方式：age"), "排序方式 age");
                    TestRunner.True(output.IndexOf("20230005", StringComparison.Ordinal) < output.IndexOf("20230002", StringComparison.Ordinal), "21 岁在 20 岁前");
                    TestRunner.True(output.IndexOf("20230002", StringComparison.Ordinal) < output.IndexOf("20230001", StringComparison.Ordinal), "20 岁在 19 岁前");
                });
            });

            TestRunner.Case("T05 添加重复学号（界面拒绝并重问）", delegate
            {
                TestHost.WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string output = TestHost.RunMenu(delegate { new StudentMenu(db, student, score).Run(); }, TestHost.In("2", "20230001", "0", "0"));
                    TestRunner.True(output.Contains("学号 20230001 已存在"), "重复提示");
                    TestRunner.Equal(6, db.Students.Count, "学生数不变");
                });
            });

            TestRunner.Case("T06 学号非 8 位（界面提示并重问）", delegate
            {
                TestHost.WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string output = TestHost.RunMenu(delegate { new StudentMenu(db, student, score).Run(); }, TestHost.In("2", "123", "0", "0"));
                    TestRunner.True(output.Contains("必须是 8 位"), "8 位提示");
                    TestRunner.Equal(6, db.Students.Count, "学生数不变");
                });
            });

            TestRunner.Case("T08 修改学生学号（界面外键同步）", delegate
            {
                TestHost.WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string output = TestHost.RunMenu(delegate { new StudentMenu(db, student, score).Run(); },
                        TestHost.In("3", "20230001", "", "", "", "", "", "y", "20230099", "", "0"));
                    TestRunner.True(output.Contains("√ 已更新学生 张三（学号同步改为 20230099，成绩已同步）"), "更新提示");
                    TestRunner.True(db.FindStudent("20230099") != null, "新学号存在");
                    int count = 0;
                    foreach (Score sc in db.Scores)
                        if (sc.StudentId == "20230099") count++;
                    TestRunner.Equal(5, count, "成绩同步 5 条");
                });
            });

            TestRunner.Case("T10 删除学生取消确认（输 n）", delegate
            {
                TestHost.WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string output = TestHost.RunMenu(delegate { new StudentMenu(db, student, score).Run(); }, TestHost.In("4", "20230006", "n", "", "0"));
                    TestRunner.True(output.Contains("已取消"), "取消提示");
                    TestRunner.Equal(6, db.Students.Count, "学生数不变");
                    TestRunner.Equal(25, db.Scores.Count, "成绩数不变");
                });
            });

            TestRunner.Case("T14 学分越界后改合法值（界面重问）", delegate
            {
                TestHost.WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string output = TestHost.RunMenu(delegate { new CourseMenu(db, course, score).Run(); },
                        TestHost.In("2", "", "编译原理", "0.3", "3.5", "", "", "0"));
                    TestRunner.True(output.Contains("数值必须在 0.5 ~ 10 之间"), "越界提示");
                    TestRunner.True(output.Contains("√ 已添加课程 编译原理"), "重问后成功");
                    Course c = db.FindCourse("C006");
                    TestRunner.True(c != null, "C006 存在");
                    TestRunner.Near(3.5, c.Credit, 0.0001, "学分 3.5");
                });
            });

            TestRunner.Case("T16 课程成绩排名（C002 降序与及格率）", delegate
            {
                TestHost.WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string output = TestHost.RunMenu(delegate { new CourseMenu(db, course, score).Run(); }, TestHost.In("6", "C002", "", "0"));
                    int iWang = output.IndexOf("王五", StringComparison.Ordinal);
                    int iQian = output.IndexOf("钱七", StringComparison.Ordinal);
                    int iZhang = output.IndexOf("张三", StringComparison.Ordinal);
                    int iLi = output.IndexOf("李四", StringComparison.Ordinal);
                    int iZhao = output.IndexOf("赵六", StringComparison.Ordinal);
                    TestRunner.True(iWang >= 0 && iWang < iQian && iQian < iZhang && iZhang < iLi && iLi < iZhao, "按分数降序");
                    TestRunner.True(output.Contains("及格率 80%"), "及格率 80%");
                });
            });

            TestRunner.Case("T20 序号越界校验（0 ~ 6）", delegate
            {
                TestHost.WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string output = TestHost.RunMenu(delegate { new ScoreMenu(db, score, student, course).Run(); },
                        TestHost.In("2", "99", "6", "2", "88", "", "", "0"));
                    TestRunner.True(output.Contains("数值必须在 0 ~ 6 之间"), "序号越界提示");
                    TestRunner.True(output.Contains("√ 已录入 孙八 的 数据结构 成绩 88 分"), "重问后成功");
                });
            });

            TestRunner.Case("T21 分数越界校验（0 ~ 100）", delegate
            {
                TestHost.WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string output = TestHost.RunMenu(delegate { new ScoreMenu(db, score, student, course).Run(); },
                        TestHost.In("2", "6", "2", "150", "88", "", "", "0"));
                    TestRunner.True(output.Contains("数值必须在 0 ~ 100 之间"), "分数越界提示");
                    TestRunner.True(output.Contains("√ 已录入 孙八 的 数据结构 成绩 88 分"), "重问后成功");
                });
            });

            TestRunner.Case("T36 空数据统计（三个 CSV 只有表头）", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    File.WriteAllText(Path.Combine(tmp.Path, "students.csv"), "学号,姓名,性别,年龄,班级,入学年份\r\n", new UTF8Encoding(false));
                    File.WriteAllText(Path.Combine(tmp.Path, "courses.csv"), "课程号,课程名称,学分,必修\r\n", new UTF8Encoding(false));
                    File.WriteAllText(Path.Combine(tmp.Path, "scores.csv"), "学号,课程号,分数,考试日期\r\n", new UTF8Encoding(false));
                    DataContext db = new DataContext(tmp.Path);
                    TestRunner.True(db.Load(), "空数据加载应成功");
                    StatisticsService stat = new StatisticsService(db);
                    OverviewStat ov = stat.GetOverview();
                    TestRunner.Equal(0, ov.StudentCount, "学生 0");
                    TestRunner.Equal(0, ov.CourseCount, "课程 0");
                    TestRunner.Equal(0, ov.ScoreCount, "成绩 0");
                    TestRunner.Near(0, ov.Average, 0.0001, "平均 0");
                    TestRunner.Near(0, ov.StdDev, 0.0001, "标准差 0");

                    StudentService student = new StudentService(db);
                    CourseService course = new CourseService(db);
                    ScoreService score = new ScoreService(db);
                    ReportService report = new ReportService(db, stat, student, course);
                    string text = report.BuildClassReport("");
                    TestRunner.True(text.Contains("学生人数：0    成绩条数：0"), "报表不抛异常");
                    TestRunner.True(text.Contains("平均分：0    最高分：0    最低分：0"), "报表零值");

                    MainMenu menu = new MainMenu(db, student, course, score, stat, report);
                    string output = TestHost.RunMenu(delegate { menu.Run(); }, TestHost.In("0"));
                    TestRunner.True(output.Contains("学生 0 人 | 课程 0 门 | 成绩 0 条 | 全校平均 0 分 | 不及格 0 人次"), "主菜单零值");
                }
            });

            TestRunner.Case("T44 恢复演示数据（先加数据再恢复）", delegate
            {
                TestHost.WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    TestRunner.True(student.Add(new Student("20230007", "周九", Gender.男, 19, "计科2301", 2023)), "先加数据");
                    TestRunner.Equal(7, db.Students.Count, "加后 7 人");
                    string output = TestHost.RunMenu(delegate { new SystemMenu(db, report).Run(); }, TestHost.In("4", "y", "y", "", "0"));
                    TestRunner.True(output.Contains("已恢复为演示数据：学生 6 人、课程 5 门、成绩 25 条"), "恢复提示");
                    TestRunner.Equal(6, db.Students.Count, "恢复 6 人");
                    TestRunner.Equal(25, db.Scores.Count, "恢复 25 条");
                    TestRunner.Equal(null, db.FindStudent("20230007"), "新增学生被清除");
                });
            });

            TestRunner.Case("T45 重新加载（手工改 CSV 后读到新值）", delegate
            {
                TestHost.WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string path = db.ScoreFile;
                    string text = File.ReadAllText(path, Encoding.UTF8);
                    text = text.Replace("20230001,C001,92,2024-01-10", "20230001,C001,99,2024-01-10");
                    File.WriteAllText(path, text, new UTF8Encoding(false));

                    string output = TestHost.RunMenu(delegate { new SystemMenu(db, report).Run(); }, TestHost.In("3", "", "0"));
                    TestRunner.True(output.Contains("数据已重新加载：学生 6 人、课程 5 门、成绩 25 条"), "重载提示");
                    Score target = null;
                    foreach (Score sc in db.Scores)
                        if (sc.StudentId == "20230001" && sc.CourseCode == "C001") target = sc;
                    TestRunner.True(target != null, "目标成绩存在");
                    TestRunner.Near(99, target.Value, 0.0001, "读到新值 99");
                });
            });
        }
    }
}
