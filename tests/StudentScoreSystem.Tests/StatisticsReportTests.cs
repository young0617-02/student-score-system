using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using StudentScoreSystem.Data;
using StudentScoreSystem.Models;
using StudentScoreSystem.Services;

namespace StudentScoreSystem.Tests
{
    /// <summary>P5 阶段用例：StatisticsService 与 ReportService，按需求确认版 1.5 节验收数字断言。</summary>
    internal static class StatisticsReportTests
    {
        public static void Run()
        {
            Console.WriteLine();
            Console.WriteLine("== P5 Statistics & Report ==");
            RunStatisticsTests();
            RunReportTests();
        }

        private static void RunStatisticsTests()
        {
            TestRunner.Case("Statistics：全校概览验收数字", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    StatisticsService stat = new StatisticsService(db);
                    OverviewStat ov = stat.GetOverview();
                    TestRunner.Equal(6, ov.StudentCount, "学生数");
                    TestRunner.Equal(5, ov.CourseCount, "课程数");
                    TestRunner.Equal(25, ov.ScoreCount, "成绩条数");
                    TestRunner.Near(79.36, ov.Average, 0.0001, "平均分");
                    TestRunner.Near(96, ov.MaxScore, 0.0001, "最高分");
                    TestRunner.Near(55, ov.MinScore, 0.0001, "最低分");
                    TestRunner.Near(0.92, ov.PassRate, 0.0001, "及格率");
                    TestRunner.Equal(2, ov.FailCount, "不及格人次");
                    TestRunner.Near(11.79, ov.StdDev, 0.0001, "标准差（总体）");
                    TestRunner.Equal("钱七", ov.MaxStudentName, "最高分学生");
                    TestRunner.Equal("程序设计基础", ov.MaxCourseName, "最高分课程");
                }
            });

            TestRunner.Case("Statistics：学生统计（张三/李四/赵六）", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    StatisticsService stat = new StatisticsService(db);

                    StudentStat zs = stat.GetStudentStat("20230001");
                    TestRunner.Equal("张三", zs.Name, "姓名");
                    TestRunner.Equal(5, zs.CourseCount, "门数");
                    TestRunner.Near(435, zs.TotalScore, 0.0001, "总分");
                    TestRunner.Near(87, zs.Average, 0.0001, "平均");
                    TestRunner.Near(95, zs.MaxScore, 0.0001, "最高");
                    TestRunner.Near(76, zs.MinScore, 0.0001, "最低");
                    TestRunner.Equal(0, zs.FailCount, "不及格");
                    TestRunner.Near(3.7, zs.GradePoint, 0.0001, "绩点（简单平均）");

                    StudentStat ls = stat.GetStudentStat("20230002");
                    TestRunner.Near(342, ls.TotalScore, 0.0001, "李四总分");
                    TestRunner.Near(68.4, ls.Average, 0.0001, "李四平均");
                    TestRunner.Near(1.68, ls.GradePoint, 0.0001, "李四绩点");
                    TestRunner.Equal(1, ls.FailCount, "李四不及格");

                    StudentStat zl = stat.GetStudentStat("20230004");
                    TestRunner.Near(278, zl.TotalScore, 0.0001, "赵六总分");
                    TestRunner.Near(69.5, zl.Average, 0.0001, "赵六平均");
                    TestRunner.Near(1.82, zl.GradePoint, 0.0001, "赵六绩点（银行家舍入）");
                }
            });

            TestRunner.Case("Statistics：全校排行榜顺序/名次/绩点", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    StatisticsService stat = new StatisticsService(db);
                    List<StudentStat> rank = stat.GetStudentRanking("");
                    TestRunner.Equal(6, rank.Count, "人数");
                    TestRunner.Equal("20230005", rank[0].StudentId, "第 1 钱七");
                    TestRunner.Equal(1, rank[0].Rank, "名次 1");
                    TestRunner.Near(91.25, rank[0].Average, 0.0001, "钱七平均");
                    TestRunner.Near(4.12, rank[0].GradePoint, 0.0001, "钱七绩点");

                    TestRunner.Equal("20230001", rank[1].StudentId, "第 2 张三");
                    TestRunner.Near(87, rank[1].Average, 0.0001, "张三平均");
                    TestRunner.Near(3.7, rank[1].GradePoint, 0.0001, "张三绩点");

                    TestRunner.Equal("20230003", rank[2].StudentId, "第 3 王五");
                    TestRunner.Near(85.5, rank[2].Average, 0.0001, "王五平均");
                    TestRunner.Near(3.55, rank[2].GradePoint, 0.0001, "王五绩点");

                    TestRunner.Equal("20230006", rank[3].StudentId, "第 4 孙八");
                    TestRunner.Near(74, rank[3].Average, 0.0001, "孙八平均");
                    TestRunner.Near(2.4, rank[3].GradePoint, 0.0001, "孙八绩点");

                    TestRunner.Equal("20230004", rank[4].StudentId, "第 5 赵六");
                    TestRunner.Near(69.5, rank[4].Average, 0.0001, "赵六平均");
                    TestRunner.Near(1.82, rank[4].GradePoint, 0.0001, "赵六绩点");

                    TestRunner.Equal("20230002", rank[5].StudentId, "第 6 李四");
                    TestRunner.Near(68.4, rank[5].Average, 0.0001, "李四平均");
                    TestRunner.Near(1.68, rank[5].GradePoint, 0.0001, "李四绩点");
                }
            });

            TestRunner.Case("Statistics：班级排行榜与并列名次（1,1,3）", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    StatisticsService stat = new StatisticsService(db);
                    List<StudentStat> rank = stat.GetStudentRanking("计科2301");
                    TestRunner.Equal(3, rank.Count, "计科2301 人数");
                    TestRunner.Equal("20230001", rank[0].StudentId, "第 1 张三");
                    TestRunner.Equal("20230003", rank[1].StudentId, "第 2 王五");
                    TestRunner.Equal("20230002", rank[2].StudentId, "第 3 李四");
                }

                using (TempDir tmp2 = new TempDir())
                {
                    string stu = "学号,姓名,性别,年龄,班级,入学年份\r\n"
                        + "20230001,张三,1,19,计科2301,2023\r\n"
                        + "20230002,李四,1,20,计科2301,2023\r\n"
                        + "20230003,王五,2,19,计科2301,2023\r\n";
                    string cou = "课程号,课程名称,学分,必修\r\nC001,程序设计基础,4,1\r\n";
                    string sco = "学号,课程号,分数,考试日期\r\n"
                        + "20230001,C001,90,2024-01-10\r\n"
                        + "20230002,C001,90,2024-01-10\r\n"
                        + "20230003,C001,80,2024-01-10\r\n";
                    File.WriteAllText(Path.Combine(tmp2.Path, "students.csv"), stu, new UTF8Encoding(false));
                    File.WriteAllText(Path.Combine(tmp2.Path, "courses.csv"), cou, new UTF8Encoding(false));
                    File.WriteAllText(Path.Combine(tmp2.Path, "scores.csv"), sco, new UTF8Encoding(false));

                    DataContext db2 = new DataContext(tmp2.Path);
                    db2.Load();
                    StatisticsService stat2 = new StatisticsService(db2);
                    List<StudentStat> rank2 = stat2.GetStudentRanking("");
                    TestRunner.Equal(3, rank2.Count, "3 人");
                    TestRunner.Equal(1, rank2[0].Rank, "第 1 名");
                    TestRunner.Equal(1, rank2[1].Rank, "并列第 1 名");
                    TestRunner.Equal(3, rank2[2].Rank, "下一名第 3");
                }
            });

            TestRunner.Case("Statistics：R5 未考者不参与排名，但班级人数含未考者", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    db.Students.Add(new Student("20230007", "周九", Gender.男, 19, "计科2301", 2023));
                    db.Save();
                    StatisticsService stat = new StatisticsService(db);

                    TestRunner.Equal(6, stat.GetStudentRanking("").Count, "全校排名不含未考者");
                    TestRunner.Equal(3, stat.GetStudentRanking("计科2301").Count, "班级排名不含未考者");
                    ClassStat cs = stat.GetClassStat("计科2301");
                    TestRunner.Equal(4, cs.StudentCount, "班级人数含未考者");
                    TestRunner.Equal(14, cs.ScoreCount, "成绩条数不含未考者");
                }
            });

            TestRunner.Case("Statistics：全部课程统计验收数字", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    StatisticsService stat = new StatisticsService(db);
                    List<CourseStat> list = stat.GetAllCourseStats();
                    TestRunner.Equal(5, list.Count, "课程数");

                    CourseStat c1 = stat.GetCourseStat("C001");
                    TestRunner.Equal("程序设计基础", c1.CourseName, "C001 名称");
                    TestRunner.Near(4, c1.Credit, 0.0001, "C001 学分");
                    TestRunner.True(c1.IsRequired, "C001 必修");
                    TestRunner.Equal(6, c1.StudentCount, "C001 人数");
                    TestRunner.Near(81.67, c1.Average, 0.0001, "C001 平均");
                    TestRunner.Near(96, c1.MaxScore, 0.0001, "C001 最高");
                    TestRunner.Near(62, c1.MinScore, 0.0001, "C001 最低");
                    TestRunner.Near(1.0, c1.PassRate, 0.0001, "C001 及格率");

                    CourseStat c2 = stat.GetCourseStat("C002");
                    TestRunner.Equal(5, c2.StudentCount, "C002 人数");
                    TestRunner.Near(77.6, c2.Average, 0.0001, "C002 平均");
                    TestRunner.Near(91, c2.MaxScore, 0.0001, "C002 最高");
                    TestRunner.Near(55, c2.MinScore, 0.0001, "C002 最低");
                    TestRunner.Near(0.8, c2.PassRate, 0.0001, "C002 及格率");
                    TestRunner.Equal(1, c2.LevelCount[GradeLevel.优秀], "C002 优秀");
                    TestRunner.Equal(2, c2.LevelCount[GradeLevel.良好], "C002 良好");
                    TestRunner.Equal(0, c2.LevelCount[GradeLevel.中等], "C002 中等");
                    TestRunner.Equal(1, c2.LevelCount[GradeLevel.及格], "C002 及格");
                    TestRunner.Equal(1, c2.LevelCount[GradeLevel.不及格], "C002 不及格");

                    CourseStat c3 = stat.GetCourseStat("C003");
                    TestRunner.Equal(6, c3.StudentCount, "C003 人数");
                    TestRunner.Near(77.33, c3.Average, 0.0001, "C003 平均");
                    TestRunner.Near(83.33, c3.PassRate * 100, 0.01, "C003 及格率");

                    CourseStat c4 = stat.GetCourseStat("C004");
                    TestRunner.Near(79.8, c4.Average, 0.0001, "C004 平均");

                    CourseStat c5 = stat.GetCourseStat("C005");
                    TestRunner.Equal(3, c5.StudentCount, "C005 人数");
                    TestRunner.Near(81, c5.Average, 0.0001, "C005 平均");
                    TestRunner.True(!c5.IsRequired, "C005 选修");
                }
            });

            TestRunner.Case("Statistics：无成绩课程的统计为零", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    db.Courses.Add(new Course("C006", "编译原理", 3, true));
                    db.Save();
                    StatisticsService stat = new StatisticsService(db);
                    CourseStat c6 = stat.GetCourseStat("C006");
                    TestRunner.True(c6 != null, "应返回统计对象");
                    TestRunner.Equal(0, c6.StudentCount, "人数 0");
                    TestRunner.Near(0, c6.Average, 0.0001, "平均 0");
                    TestRunner.Near(0, c6.MaxScore, 0.0001, "最高 0");
                    TestRunner.Near(0, c6.MinScore, 0.0001, "最低 0");
                    TestRunner.Near(0, c6.PassRate, 0.0001, "及格率 0");
                    TestRunner.Equal(0, c6.LevelCount[GradeLevel.优秀], "优秀 0");
                }
            });

            TestRunner.Case("Statistics：全部班级统计与排名验收数字", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    StatisticsService stat = new StatisticsService(db);
                    List<ClassStat> list = stat.GetAllClassStats();
                    TestRunner.Equal(3, list.Count, "班级数");

                    ClassStat c1 = stat.GetClassStat("计科2301");
                    TestRunner.Equal(3, c1.StudentCount, "计科2301 人数");
                    TestRunner.Equal(14, c1.ScoreCount, "计科2301 条数");
                    TestRunner.Near(79.93, c1.Average, 0.0001, "计科2301 平均");
                    TestRunner.Near(95, c1.MaxScore, 0.0001, "计科2301 最高");
                    TestRunner.Near(58, c1.MinScore, 0.0001, "计科2301 最低");
                    TestRunner.Equal(1, c1.FailCount, "计科2301 不及格人次");
                    TestRunner.Near(0.9285714286, c1.PassRate, 0.000001, "计科2301 及格率");
                    TestRunner.Near(10.57, c1.StdDev, 0.0001, "计科2301 标准差");

                    ClassStat c2 = stat.GetClassStat("计科2302");
                    TestRunner.Equal(2, c2.StudentCount, "计科2302 人数");
                    TestRunner.Equal(8, c2.ScoreCount, "计科2302 条数");
                    TestRunner.Near(80.38, c2.Average, 0.0001, "计科2302 平均");
                    TestRunner.Near(96, c2.MaxScore, 0.0001, "计科2302 最高");
                    TestRunner.Near(55, c2.MinScore, 0.0001, "计科2302 最低");
                    TestRunner.Equal(1, c2.FailCount, "计科2302 不及格人次");
                    TestRunner.Near(0.875, c2.PassRate, 0.0001, "计科2302 及格率");

                    ClassStat c3 = stat.GetClassStat("软工2301");
                    TestRunner.Equal(1, c3.StudentCount, "软工2301 人数");
                    TestRunner.Equal(3, c3.ScoreCount, "软工2301 条数");
                    TestRunner.Near(74, c3.Average, 0.0001, "软工2301 平均");
                    TestRunner.Equal(0, c3.FailCount, "软工2301 不及格");
                    TestRunner.Near(1.0, c3.PassRate, 0.0001, "软工2301 及格率");

                    List<ClassStat> ranking = stat.GetClassRanking();
                    TestRunner.Equal("计科2302", ranking[0].ClassName, "班级排名 1");
                    TestRunner.Equal("计科2301", ranking[1].ClassName, "班级排名 2");
                    TestRunner.Equal("软工2301", ranking[2].ClassName, "班级排名 3");
                }
            });

            TestRunner.Case("Statistics：成绩分布 5 段计数", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    StatisticsService stat = new StatisticsService(db);
                    List<KeyValuePair<string, int>> dist = stat.GetDistribution();
                    TestRunner.Equal(5, dist.Count, "5 段");
                    TestRunner.Equal(6, dist[0].Value, "优秀");
                    TestRunner.Equal(7, dist[1].Value, "良好");
                    TestRunner.Equal(6, dist[2].Value, "中等");
                    TestRunner.Equal(4, dist[3].Value, "及格");
                    TestRunner.Equal(2, dist[4].Value, "不及格");
                    int total = 0;
                    foreach (KeyValuePair<string, int> p in dist)
                        total += p.Value;
                    TestRunner.Equal(25, total, "合计 25");
                }
            });
        }

        private static void RunReportTests()
        {
            TestRunner.Case("Report：个人成绩单（张三）版式与数字", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    StatisticsService stat = new StatisticsService(db);
                    StudentService stuSvc = new StudentService(db);
                    CourseService couSvc = new CourseService(db);
                    ReportService report = new ReportService(db, stat, stuSvc, couSvc);

                    string text = report.BuildStudentReport("20230001");
                    TestRunner.True(text != null, "应生成报表");
                    TestRunner.True(text.Contains("==================== 学 生 成 绩 单 ===================="), "标题");
                    TestRunner.True(text.Contains("学号：20230001    姓名：张三    性别：男"), "学生信息 1");
                    TestRunner.True(text.Contains("班级：计科2301    年龄：19    入学年份：2023"), "学生信息 2");
                    TestRunner.True(text.Contains("课程号  课程名称            学分  分数  等级    绩点  考试日期"), "表头");
                    TestRunner.True(text.Contains("C001    程序设计基础           4    92  优秀     4.2  2024-01-10"), "明细行 C001");
                    TestRunner.True(text.Contains("C005    人工智能导论           2    84  良好     3.4  2024-01-10"), "明细行 C005");
                    TestRunner.True(text.Contains("考试门数：5    总分：435    平均分：87"), "汇总 1");
                    TestRunner.True(text.Contains("最高分：95    最低分：76    不及格：0 门"), "汇总 2");
                    TestRunner.True(text.Contains("已修学分：16    加权平均绩点：3.76"), "汇总 3");
                    TestRunner.True(text.Contains("班级排名：第 1 名 / 共 3 人（按平均分）"), "班级排名");
                    TestRunner.True(text.Contains("======================================================"), "结尾");
                }
            });

            TestRunner.Case("Report：个人成绩单不存在与暂无成绩", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    StatisticsService stat = new StatisticsService(db);
                    StudentService stuSvc = new StudentService(db);
                    CourseService couSvc = new CourseService(db);
                    ReportService report = new ReportService(db, stat, stuSvc, couSvc);

                    string none = report.BuildStudentReport("99999999");
                    TestRunner.Equal(null, none, "不存在应返回 null");
                    TestRunner.Equal("学号 99999999 不存在", report.LastMessage, "提示");

                    db.Students.Add(new Student("20230007", "周九", Gender.男, 19, "计科2301", 2023));
                    db.Save();
                    string empty = report.BuildStudentReport("20230007");
                    TestRunner.True(empty != null, "无成绩也应生成报表");
                    TestRunner.True(empty.Contains("（该学生暂无成绩记录）"), "无成绩提示");
                    TestRunner.True(empty.Contains("考试门数：0"), "门数 0");
                    TestRunner.True(empty.Contains("已修学分：0    加权平均绩点：0"), "学分/绩点 0");
                    TestRunner.True(!empty.Contains("班级排名："), "无成绩不显示排名");
                }
            });

            TestRunner.Case("Report：全校班级报表版式与数字（11.21 样例）", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    StatisticsService stat = new StatisticsService(db);
                    StudentService stuSvc = new StudentService(db);
                    CourseService couSvc = new CourseService(db);
                    ReportService report = new ReportService(db, stat, stuSvc, couSvc);

                    string text = report.BuildClassReport("");
                    TestRunner.True(text.Contains("==================== 班 级 成 绩 报 表 ===================="), "标题");
                    TestRunner.True(text.Contains("统计范围：全校"), "统计范围");
                    TestRunner.True(text.Contains("【概览】"), "概览标题");
                    TestRunner.True(text.Contains("  学生人数：6    成绩条数：25"), "概览人数/条数");
                    TestRunner.True(text.Contains("  平均分：79.36    最高分：96    最低分：55"), "概览平均/最高/最低");
                    TestRunner.True(text.Contains("  及格率：92%    不及格人次：2"), "概览及格率");
                    TestRunner.True(text.Contains("  标准差：11.79（越小说明全班水平越接近）"), "概览标准差");
                    TestRunner.True(text.Contains("【全班排名】"), "排名标题");
                    TestRunner.True(text.Contains("名次  学号     姓名          门数     总分   平均分   绩点  不及格"), "排名表头");
                    TestRunner.True(text.Contains(new string('-', 67)), "排名分隔线 67");
                    TestRunner.True(text.Contains("   1  20230005 钱七             4      365    91.25   4.12  0"), "排名行 1");
                    TestRunner.True(text.Contains("   2  20230001 张三             5      435       87    3.7  0"), "排名行 2");
                    TestRunner.True(text.Contains("   6  20230002 李四             5      342     68.4   1.68  1"), "排名行 6");
                    TestRunner.True(text.Contains("【不及格名单】"), "不及格标题");
                    TestRunner.True(text.Contains("  20230002 李四  C003 计算机网络  58 分（差 2 分及格）"), "不及格行 1");
                    TestRunner.True(text.Contains("  20230004 赵六  C002 数据结构  55 分（差 5 分及格）"), "不及格行 2");
                    TestRunner.True(text.Contains("========================================================"), "结尾 56 =");
                }
            });

            TestRunner.Case("Report：指定班级报表版式与数字（11.22 样例）", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    StatisticsService stat = new StatisticsService(db);
                    StudentService stuSvc = new StudentService(db);
                    CourseService couSvc = new CourseService(db);
                    ReportService report = new ReportService(db, stat, stuSvc, couSvc);

                    string text = report.BuildClassReport("计科2301");
                    TestRunner.True(text.Contains("统计范围：计科2301"), "统计范围");
                    TestRunner.True(text.Contains("  学生人数：3    成绩条数：14"), "人数/条数");
                    TestRunner.True(text.Contains("  平均分：79.93    最高分：95    最低分：58"), "平均/最高/最低");
                    TestRunner.True(text.Contains("  及格率：92.86%    不及格人次：1"), "及格率");
                    TestRunner.True(text.Contains("  标准差：10.57（越小说明全班水平越接近）"), "标准差");
                    TestRunner.True(text.Contains("   1  20230001 张三             5      435       87    3.7  0"), "排名行 1");
                    TestRunner.True(text.Contains("   2  20230003 王五             4      342     85.5   3.55  0"), "排名行 2");
                    TestRunner.True(text.Contains("   3  20230002 李四             5      342     68.4   1.68  1"), "排名行 3");
                    TestRunner.True(text.Contains("  20230002 李四  C003 计算机网络  58 分（差 2 分及格）"), "不及格行");
                    TestRunner.True(!text.Contains("赵六"), "不应包含其他班级学生");
                }
            });

            TestRunner.Case("Report：无不及格班级显示（无不及格）", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    StatisticsService stat = new StatisticsService(db);
                    StudentService stuSvc = new StudentService(db);
                    CourseService couSvc = new CourseService(db);
                    ReportService report = new ReportService(db, stat, stuSvc, couSvc);

                    string text = report.BuildClassReport("软工2301");
                    TestRunner.True(text.Contains("  学生人数：1    成绩条数：3"), "人数/条数");
                    TestRunner.True(text.Contains("  平均分：74    最高分：82    最低分：66"), "平均/最高/最低");
                    TestRunner.True(text.Contains("  及格率：100%    不及格人次：0"), "及格率");
                    TestRunner.True(text.Contains("（无不及格）"), "无不及格提示");
                }
            });

            TestRunner.Case("Report：导出宽表 CSV（11 列、BOM、25 行）", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    StatisticsService stat = new StatisticsService(db);
                    StudentService stuSvc = new StudentService(db);
                    CourseService couSvc = new CourseService(db);
                    ReportService report = new ReportService(db, stat, stuSvc, couSvc);

                    string path = Path.Combine(tmp.Path, "reports", "全部成绩明细_test.csv");
                    string result = report.ExportWideCsv(path);
                    TestRunner.Equal(path, result, "返回路径");
                    TestRunner.Equal("已导出 25 条记录到 " + path, report.LastMessage, "LastMessage");
                    TestRunner.True(File.Exists(path), "文件存在");

                    byte[] bytes = File.ReadAllBytes(path);
                    TestRunner.True(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF, "R3 导出宽表应带 BOM");
                    string text = Encoding.UTF8.GetString(bytes);
                    TestRunner.True(text.Contains("学号,姓名,班级,课程号,课程名称,学分,分数,等级,绩点,是否及格,考试日期\r\n"), "表头 11 列");
                    TestRunner.True(text.Contains("20230001,张三,计科2301,C001,程序设计基础,4,92,优秀,4.2,及格,2024-01-10\r\n"), "数据行");
                    TestRunner.Equal(26, CountLines(text), "表头 + 25 行");
                }
            });

            TestRunner.Case("Report：SaveText 保存文本（UTF-8 无 BOM）", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    StatisticsService stat = new StatisticsService(db);
                    StudentService stuSvc = new StudentService(db);
                    CourseService couSvc = new CourseService(db);
                    ReportService report = new ReportService(db, stat, stuSvc, couSvc);

                    string path = Path.Combine(tmp.Path, "reports", "report.txt");
                    bool ok = report.SaveText(path, "测试报表内容");
                    TestRunner.True(ok, "SaveText 应成功");
                    TestRunner.True(File.Exists(path), "文件存在");
                    byte[] bytes = File.ReadAllBytes(path);
                    TestRunner.True(!(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF), "S2 当前 UTF-8 无 BOM");
                    TestRunner.Equal("测试报表内容", File.ReadAllText(path, Encoding.UTF8), "内容一致");
                    TestRunner.True(report.LastMessage.Contains("已保存"), "LastMessage");
                }
            });
        }

        private static int CountLines(string text)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            int count = 0;
            for (int i = 0; i < text.Length; i++)
                if (text[i] == '\n') count++;
            if (text[text.Length - 1] != '\n') count++;
            return count;
        }
    }
}
