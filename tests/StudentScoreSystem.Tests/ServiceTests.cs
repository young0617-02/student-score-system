using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using StudentScoreSystem.Data;
using StudentScoreSystem.Models;
using StudentScoreSystem.Services;

namespace StudentScoreSystem.Tests
{
    /// <summary>P4 阶段用例：StudentService、CourseService、ScoreService。</summary>
    internal static class ServiceTests
    {
        public static void Run()
        {
            Console.WriteLine();
            Console.WriteLine("== P4 Services ==");
            RunStudentServiceTests();
            RunCourseServiceTests();
            RunScoreServiceTests();
        }

        private static void RunStudentServiceTests()
        {
            TestRunner.Case("StudentService：添加成功并落盘", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    StudentService svc = new StudentService(db);
                    bool ok = svc.Add(new Student("20230007", "周九", Gender.男, 19, "计科2301", 2023));
                    TestRunner.True(ok, "Add 应成功");
                    TestRunner.Equal("已添加学生 周九", svc.LastMessage, "LastMessage");
                    TestRunner.Equal(7, db.Students.Count, "内存学生数");

                    DataContext db2 = new DataContext(tmp.Path);
                    db2.Load();
                    TestRunner.True(db2.FindStudent("20230007") != null, "应已落盘");
                }
            });

            TestRunner.Case("StudentService：添加空对象与重复学号", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    StudentService svc = new StudentService(db);

                    TestRunner.True(!svc.Add(null), "空对象应失败");
                    TestRunner.Equal("学生对象为空", svc.LastMessage, "空对象提示");

                    TestRunner.True(!svc.Add(new Student("20230001", "重名", Gender.男, 19, "计科2301", 2023)), "重复学号应失败");
                    TestRunner.Equal("学号 20230001 已存在", svc.LastMessage, "重复提示");
                    TestRunner.Equal(6, db.Students.Count, "学生数不变");
                }
            });

            TestRunner.Case("StudentService：修改普通字段", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    StudentService svc = new StudentService(db);
                    Student nv = db.FindStudent("20230002").Clone();
                    nv.Age = 22;
                    bool ok = svc.Update("20230002", nv);
                    TestRunner.True(ok, "Update 应成功");
                    TestRunner.Equal("已更新学生 李四", svc.LastMessage, "LastMessage");
                    TestRunner.Equal(22, db.FindStudent("20230002").Age, "年龄已改");

                    DataContext db2 = new DataContext(tmp.Path);
                    db2.Load();
                    TestRunner.Equal(22, db2.FindStudent("20230002").Age, "应已落盘");
                }
            });

            TestRunner.Case("StudentService：改学号同步成绩外键", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    StudentService svc = new StudentService(db);
                    Student nv = db.FindStudent("20230001").Clone();
                    nv.Id = "20230099";
                    bool ok = svc.Update("20230001", nv);
                    TestRunner.True(ok, "Update 应成功");
                    TestRunner.Equal("已更新学生 张三（学号同步改为 20230099，成绩已同步）", svc.LastMessage, "LastMessage");
                    TestRunner.Equal(null, db.FindStudent("20230001"), "旧学号不存在");
                    TestRunner.True(db.FindStudent("20230099") != null, "新学号存在");
                    int oldCount = 0;
                    int newCount = 0;
                    foreach (Score s in db.Scores)
                    {
                        if (s.StudentId == "20230001") oldCount++;
                        if (s.StudentId == "20230099") newCount++;
                    }
                    TestRunner.Equal(0, oldCount, "旧学号成绩应为 0");
                    TestRunner.Equal(5, newCount, "新学号成绩应为 5");

                    DataContext db2 = new DataContext(tmp.Path);
                    db2.Load();
                    int reloadedNew = 0;
                    foreach (Score s in db2.Scores)
                        if (s.StudentId == "20230099") reloadedNew++;
                    TestRunner.Equal(5, reloadedNew, "重载后成绩同步");
                }
            });

            TestRunner.Case("StudentService：改学号占用与不存在/空对象", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    StudentService svc = new StudentService(db);
                    Student nv = db.FindStudent("20230001").Clone();
                    nv.Id = "20230002";
                    TestRunner.True(!svc.Update("20230001", nv), "占用学号应失败");
                    TestRunner.Equal("学号 20230002 已被占用", svc.LastMessage, "占用提示");

                    TestRunner.True(!svc.Update("99999999", db.FindStudent("20230001").Clone()), "不存在应失败");
                    TestRunner.Equal("学号 99999999 不存在", svc.LastMessage, "不存在提示");

                    TestRunner.True(!svc.Update("20230001", null), "空对象应失败");
                    TestRunner.Equal("新的学生信息为空", svc.LastMessage, "空对象提示");
                }
            });

            TestRunner.Case("StudentService：删除学生级联删除成绩", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    StudentService svc = new StudentService(db);
                    bool ok = svc.Delete("20230006");
                    TestRunner.True(ok, "Delete 应成功");
                    TestRunner.Equal("已删除学生 孙八，同时删除 3 条成绩", svc.LastMessage, "LastMessage");
                    TestRunner.Equal(5, db.Students.Count, "学生数");
                    TestRunner.Equal(22, db.Scores.Count, "成绩数");
                    foreach (Score s in db.Scores)
                        TestRunner.True(s.StudentId != "20230006", "不应残留该生成绩");

                    TestRunner.True(!svc.Delete("99999999"), "删除不存在应失败");
                    TestRunner.Equal("学号 99999999 不存在", svc.LastMessage, "不存在提示");
                }
            });

            TestRunner.Case("StudentService：保存失败回滚（增/改/删）", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    StudentService svc = new StudentService(db);

                    using (FileStream lf = new FileStream(db.StudentFile + ".tmp", FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        bool add = svc.Add(new Student("20230007", "周九", Gender.男, 19, "计科2301", 2023));
                        TestRunner.True(!add, "Add 保存失败应返回 false");
                        TestRunner.True(svc.LastMessage.StartsWith("保存失败："), "Add 失败提示");
                        TestRunner.Equal(6, db.Students.Count, "Add 回滚后学生数不变");
                        TestRunner.Equal(null, db.FindStudent("20230007"), "Add 回滚后无新学生");

                        Student nv = db.FindStudent("20230002").Clone();
                        nv.Age = 22;
                        bool upd = svc.Update("20230002", nv);
                        TestRunner.True(!upd, "Update 保存失败应返回 false");
                        TestRunner.True(svc.LastMessage.StartsWith("保存失败："), "Update 失败提示");
                        TestRunner.Equal(20, db.FindStudent("20230002").Age, "Update 回滚年龄");

                        bool del = svc.Delete("20230006");
                        TestRunner.True(!del, "Delete 保存失败应返回 false");
                        TestRunner.True(svc.LastMessage.StartsWith("保存失败："), "Delete 失败提示");
                        TestRunner.True(db.FindStudent("20230006") != null, "Delete 回滚学生");
                        TestRunner.Equal(25, db.Scores.Count, "Delete 回滚成绩");
                    }
                }
            });

            TestRunner.Case("StudentService：模糊查找与班级名去重排序", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    StudentService svc = new StudentService(db);
                    TestRunner.Equal(5, svc.Search("计科").Count, "按班级关键字");
                    TestRunner.Equal(1, svc.Search("张").Count, "按姓名关键字");
                    TestRunner.Equal(1, svc.Search("20230001").Count, "按学号关键字");
                    TestRunner.Equal(0, svc.Search("不存在").Count, "未命中");
                    TestRunner.Equal(0, svc.Search("").Count, "空关键字");

                    List<string> classes = svc.GetAllClassNames();
                    TestRunner.Equal(3, classes.Count, "班级数");
                    TestRunner.Equal("计科2301", classes[0], "班级 1");
                    TestRunner.Equal("计科2302", classes[1], "班级 2");
                    TestRunner.Equal("软工2301", classes[2], "班级 3");
                    TestRunner.Equal(6, svc.GetAll().Count, "GetAll");
                }
            });

            TestRunner.Case("StudentService：服务层不向控制台打印", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    StudentService svc = new StudentService(db);
                    TextWriter oldOut = Console.Out;
                    StringWriter sw = new StringWriter();
                    try
                    {
                        Console.SetOut(sw);
                        svc.Add(new Student("20230007", "周九", Gender.男, 19, "计科2301", 2023));
                        svc.Update("20230007", new Student("20230007", "周九", Gender.男, 20, "计科2301", 2023));
                        svc.Delete("20230007");
                        svc.Search("张");
                    }
                    finally
                    {
                        Console.SetOut(oldOut);
                    }
                    TestRunner.Equal(string.Empty, sw.ToString(), "服务层不应打印");
                }
            });
        }

        private static void RunCourseServiceTests()
        {
            TestRunner.Case("CourseService：添加成功并落盘", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    CourseService svc = new CourseService(db);
                    bool ok = svc.Add(new Course("C006", "编译原理", 3.5, true));
                    TestRunner.True(ok, "Add 应成功");
                    TestRunner.Equal("已添加课程 编译原理", svc.LastMessage, "LastMessage");
                    TestRunner.Equal(6, db.Courses.Count, "课程数");

                    DataContext db2 = new DataContext(tmp.Path);
                    db2.Load();
                    TestRunner.Equal("编译原理", db2.FindCourse("C006").Name, "应已落盘");
                }
            });

            TestRunner.Case("CourseService：空对象、重复课程号、学分防御校验", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    CourseService svc = new CourseService(db);
                    TestRunner.True(!svc.Add(null), "空对象应失败");
                    TestRunner.Equal("课程对象为空", svc.LastMessage, "空对象提示");
                    TestRunner.True(!svc.Add(new Course("C001", "重复", 3, true)), "重复课程号应失败");
                    TestRunner.Equal("课程号 C001 已存在", svc.LastMessage, "重复提示");

                    Course bad = new Course("C007", "坏学分", 3, true);
                    ForceCourseCredit(bad, 0.3);
                    TestRunner.True(!svc.Add(bad), "学分越界应失败");
                    TestRunner.Equal("学分必须在 0.5 ~ 10 之间", svc.LastMessage, "学分提示");
                    TestRunner.Equal(5, db.Courses.Count, "课程数不变");
                }
            });

            TestRunner.Case("CourseService：修改普通字段", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    CourseService svc = new CourseService(db);
                    bool ok = svc.Update("C002", new Course("C002", "数据结构与算法", 4.5, true));
                    TestRunner.True(ok, "Update 应成功");
                    TestRunner.Equal("已更新课程 数据结构与算法", svc.LastMessage, "LastMessage");
                    TestRunner.Equal("数据结构与算法", db.FindCourse("C002").Name, "名称");
                    TestRunner.Near(4.5, db.FindCourse("C002").Credit, 0.0001, "学分");
                }
            });

            TestRunner.Case("CourseService：改课程号同步成绩外键", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    CourseService svc = new CourseService(db);
                    bool ok = svc.Update("C002", new Course("C009", "数据结构", 4, true));
                    TestRunner.True(ok, "Update 应成功");
                    TestRunner.Equal("已更新课程 数据结构（课程号同步改为 C009，成绩已同步）", svc.LastMessage, "LastMessage");
                    TestRunner.Equal(null, db.FindCourse("C002"), "旧课程号不存在");
                    TestRunner.True(db.FindCourse("C009") != null, "新课程号存在");
                    int oldCount = 0;
                    int newCount = 0;
                    foreach (Score s in db.Scores)
                    {
                        if (s.CourseCode == "C002") oldCount++;
                        if (s.CourseCode == "C009") newCount++;
                    }
                    TestRunner.Equal(0, oldCount, "旧课程号成绩应为 0");
                    TestRunner.Equal(5, newCount, "新课程号成绩应为 5");
                }
            });

            TestRunner.Case("CourseService：课程号占用与不存在/空对象", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    CourseService svc = new CourseService(db);
                    TestRunner.True(!svc.Update("C002", new Course("C001", "数据结构", 4, true)), "占用应失败");
                    TestRunner.Equal("课程号 C001 已被占用", svc.LastMessage, "占用提示");
                    TestRunner.True(!svc.Update("C999", new Course("C999", "无", 3, true)), "不存在应失败");
                    TestRunner.Equal("课程号 C999 不存在", svc.LastMessage, "不存在提示");
                    TestRunner.True(!svc.Update("C002", null), "空对象应失败");
                    TestRunner.Equal("新的课程信息为空", svc.LastMessage, "空对象提示");
                }
            });

            TestRunner.Case("CourseService：删除课程级联删除成绩", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    CourseService svc = new CourseService(db);
                    bool ok = svc.Delete("C005");
                    TestRunner.True(ok, "Delete 应成功");
                    TestRunner.Equal("已删除课程 人工智能导论，同时删除 3 条相关成绩", svc.LastMessage, "LastMessage");
                    TestRunner.Equal(4, db.Courses.Count, "课程数");
                    TestRunner.Equal(22, db.Scores.Count, "成绩数");
                    foreach (Score s in db.Scores)
                        TestRunner.True(s.CourseCode != "C005", "不应残留该课程成绩");

                    TestRunner.True(!svc.Delete("C999"), "删除不存在应失败");
                    TestRunner.Equal("课程号 C999 不存在", svc.LastMessage, "不存在提示");
                }
            });

            TestRunner.Case("CourseService：保存失败回滚（增/改/删）", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    CourseService svc = new CourseService(db);

                    using (FileStream lf = new FileStream(db.StudentFile + ".tmp", FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        bool add = svc.Add(new Course("C006", "编译原理", 3.5, true));
                        TestRunner.True(!add, "Add 保存失败");
                        TestRunner.True(svc.LastMessage.StartsWith("保存失败："), "Add 失败提示");
                        TestRunner.Equal(5, db.Courses.Count, "Add 回滚课程数");

                        bool upd = svc.Update("C002", new Course("C002", "数据结构与算法", 4.5, true));
                        TestRunner.True(!upd, "Update 保存失败");
                        TestRunner.True(svc.LastMessage.StartsWith("保存失败："), "Update 失败提示");
                        TestRunner.Equal("数据结构", db.FindCourse("C002").Name, "Update 回滚名称");

                        bool del = svc.Delete("C005");
                        TestRunner.True(!del, "Delete 保存失败");
                        TestRunner.True(svc.LastMessage.StartsWith("保存失败："), "Delete 失败提示");
                        TestRunner.True(db.FindCourse("C005") != null, "Delete 回滚课程");
                        TestRunner.Equal(25, db.Scores.Count, "Delete 回滚成绩");
                    }
                }
            });

            TestRunner.Case("CourseService：按课程统计选课人数", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    CourseService svc = new CourseService(db);
                    Dictionary<string, int> counts = svc.GetScoreCountByCourse();
                    TestRunner.Equal(6, counts["C001"], "C001");
                    TestRunner.Equal(5, counts["C002"], "C002");
                    TestRunner.Equal(6, counts["C003"], "C003");
                    TestRunner.Equal(5, counts["C004"], "C004");
                    TestRunner.Equal(3, counts["C005"], "C005");
                    TestRunner.Equal(5, svc.GetAll().Count, "GetAll");
                }
            });
        }

        private static void RunScoreServiceTests()
        {
            TestRunner.Case("ScoreService：录入成功并落盘", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    ScoreService svc = new ScoreService(db);
                    bool ok = svc.Add(new Score("20230006", "C002", 88, new DateTime(2024, 1, 10)));
                    TestRunner.True(ok, "Add 应成功");
                    TestRunner.Equal("已录入 孙八 的 数据结构 成绩 88 分", svc.LastMessage, "LastMessage");
                    TestRunner.Equal(26, db.Scores.Count, "成绩数");

                    DataContext db2 = new DataContext(tmp.Path);
                    db2.Load();
                    TestRunner.Equal(26, db2.Scores.Count, "应已落盘");
                }
            });

            TestRunner.Case("ScoreService：四道校验（空对象/学生不存在/课程不存在/重复/分数范围）", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    ScoreService svc = new ScoreService(db);
                    DateTime d = new DateTime(2024, 1, 10);

                    TestRunner.True(!svc.Add(null), "空对象应失败");
                    TestRunner.Equal("成绩对象为空", svc.LastMessage, "空对象提示");

                    TestRunner.True(!svc.Add(new Score("99999999", "C001", 80, d)), "学生不存在应失败");
                    TestRunner.Equal("学号 99999999 不存在，请先添加该学生", svc.LastMessage, "学生提示");

                    TestRunner.True(!svc.Add(new Score("20230001", "C999", 80, d)), "课程不存在应失败");
                    TestRunner.Equal("课程号 C999 不存在，请先添加该课程", svc.LastMessage, "课程提示");

                    TestRunner.True(!svc.Add(new Score("20230006", "C003", 80, d)), "重复应失败");
                    TestRunner.Equal("学号 20230006 的课程 C003 已有成绩，请用「修改」而不是「录入」", svc.LastMessage, "重复提示");

                    Score bad = new Score("20230006", "C002", 80, d);
                    ForceScoreValue(bad, 150);
                    TestRunner.True(!svc.Add(bad), "分数越界应失败");
                    TestRunner.Equal("分数必须在 0 ~ 100 之间", svc.LastMessage, "分数提示");
                    TestRunner.Equal(25, db.Scores.Count, "成绩数不变");
                }
            });

            TestRunner.Case("ScoreService：修改成绩并回报原值", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    ScoreService svc = new ScoreService(db);
                    DateTime nd = new DateTime(2024, 1, 12);
                    bool ok = svc.Update("20230002", "C003", 62, nd);
                    TestRunner.True(ok, "Update 应成功");
                    TestRunner.Equal("学号 20230002 的课程 C003 成绩已改为 62 分（原 58 分）", svc.LastMessage, "LastMessage");
                    Score s = FindScore(db, "20230002", "C003");
                    TestRunner.Near(62, s.Value, 0.0001, "新分数");
                    TestRunner.Equal(nd, s.ExamDate, "新日期");

                    DataContext db2 = new DataContext(tmp.Path);
                    db2.Load();
                    TestRunner.Near(62, FindScore(db2, "20230002", "C003").Value, 0.0001, "已落盘");
                }
            });

            TestRunner.Case("ScoreService：修改校验（不存在/分数越界）", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    ScoreService svc = new ScoreService(db);
                    DateTime d = new DateTime(2024, 1, 10);

                    TestRunner.True(!svc.Update("20230006", "C002", 80, d), "不存在应失败");
                    TestRunner.Equal("学号 20230006 的课程 C002 没有成绩记录", svc.LastMessage, "不存在提示");

                    TestRunner.True(!svc.Update("20230002", "C003", 150, d), "分数越界应失败");
                    TestRunner.Equal("分数必须在 0 ~ 100 之间", svc.LastMessage, "越界提示");
                    TestRunner.Near(58, FindScore(db, "20230002", "C003").Value, 0.0001, "原值不变");
                }
            });

            TestRunner.Case("ScoreService：删除成绩", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    ScoreService svc = new ScoreService(db);
                    bool ok = svc.Delete("20230003", "C004");
                    TestRunner.True(ok, "Delete 应成功");
                    TestRunner.Equal("已删除学号 20230003 课程 C004 的成绩", svc.LastMessage, "LastMessage");
                    TestRunner.Equal(24, db.Scores.Count, "成绩数");
                    TestRunner.Equal(null, FindScore(db, "20230003", "C004"), "应已删除");

                    TestRunner.True(!svc.Delete("20230003", "C004"), "重复删除应失败");
                    TestRunner.Equal("学号 20230003 的课程 C004 没有成绩记录", svc.LastMessage, "不存在提示");
                }
            });

            TestRunner.Case("ScoreService：保存失败回滚（增/改/删）", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    ScoreService svc = new ScoreService(db);
                    DateTime d = new DateTime(2024, 1, 10);

                    using (FileStream lf = new FileStream(db.StudentFile + ".tmp", FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        bool add = svc.Add(new Score("20230006", "C002", 88, d));
                        TestRunner.True(!add, "Add 保存失败");
                        TestRunner.True(svc.LastMessage.StartsWith("保存失败："), "Add 失败提示");
                        TestRunner.Equal(25, db.Scores.Count, "Add 回滚成绩数");

                        bool upd = svc.Update("20230002", "C003", 62, d);
                        TestRunner.True(!upd, "Update 保存失败");
                        TestRunner.True(svc.LastMessage.StartsWith("保存失败："), "Update 失败提示");
                        TestRunner.Near(58, FindScore(db, "20230002", "C003").Value, 0.0001, "Update 回滚分数");

                        bool del = svc.Delete("20230003", "C004");
                        TestRunner.True(!del, "Delete 保存失败");
                        TestRunner.True(svc.LastMessage.StartsWith("保存失败："), "Delete 失败提示");
                        TestRunner.True(FindScore(db, "20230003", "C004") != null, "Delete 回滚成绩");
                        TestRunner.Equal(25, db.Scores.Count, "Delete 回滚成绩数");
                    }
                }
            });

            TestRunner.Case("ScoreService：条件查询组合筛选", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    ScoreService svc = new ScoreService(db);

                    List<Score> byName = svc.Query("张", "", 0, 100);
                    TestRunner.Equal(5, byName.Count, "姓名关键字");
                    List<Score> byCourse = svc.Query("", "C002", 0, 100);
                    TestRunner.Equal(5, byCourse.Count, "课程号");
                    List<Score> combined = svc.Query("张", "c003", 0, 100);
                    TestRunner.Equal(1, combined.Count, "姓名 + 课程号（大小写不敏感）");
                    TestRunner.Near(76, combined[0].Value, 0.0001, "组合结果");
                    List<Score> byRange = svc.Query("", "", 90, 100);
                    TestRunner.Equal(6, byRange.Count, "分数区间 90~100");
                    TestRunner.Equal(25, svc.Query("", "", 0, 100).Count, "无条件");
                }
            });

            TestRunner.Case("ScoreService：不及格名单与按学生/课程查询", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    ScoreService svc = new ScoreService(db);

                    List<Score> fails = svc.GetFailing();
                    TestRunner.Equal(2, fails.Count, "不及格条数");
                    TestRunner.Equal("20230002", fails[0].StudentId, "不及格 1 学号");
                    TestRunner.Equal("C003", fails[0].CourseCode, "不及格 1 课程");
                    TestRunner.Equal("20230004", fails[1].StudentId, "不及格 2 学号");
                    TestRunner.Equal("C002", fails[1].CourseCode, "不及格 2 课程");

                    List<Score> byStu = svc.GetByStudent("20230001");
                    TestRunner.Equal(5, byStu.Count, "按学生");
                    TestRunner.Equal("C001", byStu[0].CourseCode, "按学生排序");

                    List<Score> byCou = svc.GetByCourse("C002");
                    TestRunner.Equal(5, byCou.Count, "按课程");
                    TestRunner.Near(91, byCou[0].Value, 0.0001, "按课程降序 1");
                    TestRunner.Near(89, byCou[1].Value, 0.0001, "按课程降序 2");
                    TestRunner.Near(55, byCou[4].Value, 0.0001, "按课程降序 5");

                    TestRunner.Equal(25, svc.GetAll().Count, "GetAll");
                }
            });
        }

        private static Score FindScore(DataContext db, string studentId, string courseCode)
        {
            foreach (Score s in db.Scores)
            {
                if (s.StudentId == studentId && s.CourseCode == courseCode)
                    return s;
            }
            return null;
        }

        private static void ForceScoreValue(Score s, double value)
        {
            typeof(Score).GetField("_value", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(s, value);
        }

        private static void ForceCourseCredit(Course c, double credit)
        {
            typeof(Course).GetField("_credit", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(c, credit);
        }
    }
}
