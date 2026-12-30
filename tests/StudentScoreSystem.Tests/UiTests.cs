using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using StudentScoreSystem.Data;
using StudentScoreSystem.Models;
using StudentScoreSystem.Services;
using StudentScoreSystem.UI;

namespace StudentScoreSystem.Tests
{
    /// <summary>P6 阶段用例：六个菜单、Program 组合根与端到端路径。</summary>
    internal static class UiTests
    {
        public static void Run()
        {
            Console.WriteLine();
            Console.WriteLine("== P6 UI & Program ==");
            TestMainMenu();
            TestStudentMenu();
            TestCourseMenu();
            TestScoreMenu();
            TestReportMenu();
            TestSystemMenu();
            TestRestoreSeed();
            TestProgramProcess();
        }

        // ---------- 通用辅助 ----------

        private static string RunMenu(Action action, string input)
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

        private static string RunProcess(string dataDir, string input)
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

        private static void WithSeed(Action<DataContext, StudentService, CourseService, ScoreService, StatisticsService, ReportService> action)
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

        // ---------- 主菜单 ----------

        private static void TestMainMenu()
        {
            TestRunner.Case("MainMenu：横幅、概览、非法选项重画、0 退出", delegate
            {
                WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    MainMenu menu = new MainMenu(db, student, course, score, stat, report);
                    string output = RunMenu(delegate { menu.Run(); }, "6\nabc\n0\n");
                    TestRunner.True(output.Contains("学 生 成 绩 管 理 系 统   v1.0"), "横幅标题");
                    TestRunner.True(output.Contains("Student Score Management System"), "英文副标题");
                    TestRunner.True(output.Contains("学生 6 人 | 课程 5 门 | 成绩 25 条 | 全校平均 79.36 分 | 不及格 2 人次"), "概览行");
                    TestRunner.True(output.Contains("最高分：钱七（程序设计基础 96 分）"), "最高分行");
                    TestRunner.True(output.Contains("1. 学生管理        2. 课程管理"), "菜单 1/2");
                    TestRunner.True(output.Contains("5. 系统工具        0. 退出系统"), "菜单 5/0");
                });
            });
        }

        // ---------- 学生菜单 ----------

        private static void TestStudentMenu()
        {
            TestRunner.Case("StudentMenu：列表（非法排序重问）、查找、成绩明细", delegate
            {
                WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string listOut = RunMenu(delegate { new StudentMenu(db, student, score).Run(); }, "1\nabc\n1\n\n0\n");
                    TestRunner.True(listOut.Contains("【学生列表】"), "列表标题");
                    TestRunner.True(listOut.Contains("不是合法的整数"), "非法排序提示");
                    TestRunner.True(listOut.Contains("共 6 条记录（排序方式：id）"), "条数");
                    TestRunner.True(listOut.Contains("20230001"), "学号");
                    TestRunner.True(listOut.Contains("张三"), "姓名");

                    string searchOut = RunMenu(delegate { new StudentMenu(db, student, score).Run(); }, "5\n计科\n\n0\n");
                    TestRunner.True(searchOut.Contains("【查找学生】"), "查找标题");
                    TestRunner.True(searchOut.Contains("找到 5 条记录"), "查找结果数");

                    string detailOut = RunMenu(delegate { new StudentMenu(db, student, score).Run(); }, "6\n20230001\n\n0\n");
                    TestRunner.True(detailOut.Contains("【学生成绩明细】"), "明细标题");
                    TestRunner.True(detailOut.Contains("共 5 门，总分 435，平均分 87"), "明细汇总");
                });
            });

            TestRunner.Case("StudentMenu：添加、修改、删除（含取消删除）", delegate
            {
                WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string addOut = RunMenu(delegate { new StudentMenu(db, student, score).Run(); }, "2\n\n周九\n1\n19\n计科2301\n2023\n\n0\n");
                    TestRunner.True(addOut.Contains("【添加学生】"), "添加标题");
                    TestRunner.True(addOut.Contains("建议学号：20230007"), "建议学号");
                    TestRunner.True(addOut.Contains("已有班级：计科2301、计科2302、软工2301"), "已有班级");
                    TestRunner.True(addOut.Contains("√ 已添加学生 周九"), "添加成功");
                    TestRunner.Equal(7, db.Students.Count, "添加后人数");

                    string updOut = RunMenu(delegate { new StudentMenu(db, student, score).Run(); }, "3\n20230002\n\n\n22\n\n\n\n\n0\n");
                    TestRunner.True(updOut.Contains("【修改学生】"), "修改标题");
                    TestRunner.True(updOut.Contains("当前信息：20230002 李四 男 20岁 计科2301 2023级"), "当前信息");
                    TestRunner.True(updOut.Contains("√ 已更新学生 李四"), "修改成功");
                    TestRunner.Equal(22, db.FindStudent("20230002").Age, "年龄已改");

                    string cancelOut = RunMenu(delegate { new StudentMenu(db, student, score).Run(); }, "4\n20230006\n\n\n0\n");
                    TestRunner.True(cancelOut.Contains("已取消"), "取消删除");
                    TestRunner.Equal(7, db.Students.Count, "取消后人数不变");

                    string delOut = RunMenu(delegate { new StudentMenu(db, student, score).Run(); }, "4\n20230006\ny\n\n0\n");
                    TestRunner.True(delOut.Contains("【删除学生】"), "删除标题");
                    TestRunner.True(delOut.Contains("即将删除：20230006 孙八 女 19岁 软工2301 2023级"), "删除对象");
                    TestRunner.True(delOut.Contains("该学生的 3 条成绩记录也会一并删除！"), "连带提示");
                    TestRunner.True(delOut.Contains("√ 已删除学生 孙八，同时删除 3 条成绩"), "删除成功");
                    TestRunner.Equal(6, db.Students.Count, "删除后人数");
                });
            });
        }

        // ---------- 课程菜单 ----------

        private static void TestCourseMenu()
        {
            TestRunner.Case("CourseMenu：列表、添加、删除、课程成绩明细", delegate
            {
                WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string listOut = RunMenu(delegate { new CourseMenu(db, course, score).Run(); }, "1\n\n\n0\n");
                    TestRunner.True(listOut.Contains("【课程列表】"), "列表标题");
                    TestRunner.True(listOut.Contains("共 5 门课程，必修总学分 14"), "汇总");

                    string addOut = RunMenu(delegate { new CourseMenu(db, course, score).Run(); }, "2\n\n编译原理\n3.5\n\n\n0\n");
                    TestRunner.True(addOut.Contains("【添加课程】"), "添加标题");
                    TestRunner.True(addOut.Contains("建议课程号：C006"), "建议课程号");
                    TestRunner.True(addOut.Contains("√ 已添加课程 编译原理"), "添加成功");
                    TestRunner.Equal(6, db.Courses.Count, "课程数");

                    string detailOut = RunMenu(delegate { new CourseMenu(db, course, score).Run(); }, "6\nC002\n\n0\n");
                    TestRunner.True(detailOut.Contains("【课程成绩明细】"), "明细标题");
                    TestRunner.True(detailOut.Contains("C002 数据结构 4学分 必修"), "课程信息");
                    TestRunner.True(detailOut.Contains("共 5 人，平均 77.6 分，最高 91，最低 55，及格率 80%"), "课程统计");

                    string delOut = RunMenu(delegate { new CourseMenu(db, course, score).Run(); }, "4\nC005\ny\n\n0\n");
                    TestRunner.True(delOut.Contains("【删除课程】"), "删除标题");
                    TestRunner.True(delOut.Contains("即将删除：C005 人工智能导论 2学分 选修"), "删除对象");
                    TestRunner.True(delOut.Contains("该课程的 3 条成绩记录也会一并删除！"), "连带提示");
                    TestRunner.True(delOut.Contains("√ 已删除课程 人工智能导论，同时删除 3 条相关成绩"), "删除成功");
                });
            });
        }

        // ---------- 成绩菜单 ----------

        private static void TestScoreMenu()
        {
            TestRunner.Case("ScoreMenu：列表、录入、重复拦截、修改、删除", delegate
            {
                WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string listOut = RunMenu(delegate { new ScoreMenu(db, score, student, course).Run(); }, "1\n\n\n0\n");
                    TestRunner.True(listOut.Contains("【成绩列表】"), "列表标题");
                    TestRunner.True(listOut.Contains("共 25 条，平均 79.36 分，不及格 2 条"), "列表汇总");

                    string addOut = RunMenu(delegate { new ScoreMenu(db, score, student, course).Run(); }, "2\n6\n2\n88\n\n\n0\n");
                    TestRunner.True(addOut.Contains("【录入成绩】"), "录入标题");
                    TestRunner.True(addOut.Contains("√ 已录入 孙八 的 数据结构 成绩 88 分"), "录入成功");
                    TestRunner.True(addOut.Contains("等级：良好，绩点：3.8"), "等级绩点");

                    string dupOut = RunMenu(delegate { new ScoreMenu(db, score, student, course).Run(); }, "2\n6\n3\n88\n\n\n0\n");
                    TestRunner.True(dupOut.Contains("已有成绩，请用「修改」而不是「录入」"), "重复拦截");

                    string updOut = RunMenu(delegate { new ScoreMenu(db, score, student, course).Run(); }, "3\n20230002\n3\n62\n\n\n0\n");
                    TestRunner.True(updOut.Contains("【修改成绩】"), "修改标题");
                    TestRunner.True(updOut.Contains("当前：C003 58 分（不及格）"), "当前值");
                    TestRunner.True(updOut.Contains("√ 学号 20230002 的课程 C003 成绩已改为 62 分（原 58 分）"), "修改成功");

                    string delOut = RunMenu(delegate { new ScoreMenu(db, score, student, course).Run(); }, "4\n20230003\n4\ny\n\n0\n");
                    TestRunner.True(delOut.Contains("【删除成绩】"), "删除标题");
                    TestRunner.True(delOut.Contains("即将删除：20230003 C004 的成绩 79 分"), "删除对象");
                    TestRunner.True(delOut.Contains("√ 已删除学号 20230003 课程 C004 的成绩"), "删除成功");
                });
            });

            TestRunner.Case("ScoreMenu：条件查询与不及格名单", delegate
            {
                WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string queryOut = RunMenu(delegate { new ScoreMenu(db, score, student, course).Run(); }, "5\n张\n\n\n\n\n0\n");
                    TestRunner.True(queryOut.Contains("【按条件查询成绩】"), "查询标题");
                    TestRunner.True(queryOut.Contains("共 5 条记录"), "查询结果数");

                    string failOut = RunMenu(delegate { new ScoreMenu(db, score, student, course).Run(); }, "6\n\n0\n");
                    TestRunner.True(failOut.Contains("【不及格名单（补考名单）】"), "不及格标题");
                    TestRunner.True(failOut.Contains("共 2 人次不及格"), "人次");
                    TestRunner.True(failOut.Contains("C003 计算机网络：1 人不及格"), "课程汇总");
                });
            });
        }

        // ---------- 报表菜单 ----------

        private static void TestReportMenu()
        {
            TestRunner.Case("ReportMenu：个人成绩单与班级报表", delegate
            {
                WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string stuOut = RunMenu(delegate { new ReportMenu(db, stat, report, student, course).Run(); }, "1\n20230001\n\n0\n");
                    TestRunner.True(stuOut.Contains("学 生 成 绩 单"), "成绩单标题");
                    TestRunner.True(stuOut.Contains("考试门数：5    总分：435    平均分：87"), "汇总 1");
                    TestRunner.True(stuOut.Contains("已修学分：16    加权平均绩点：3.76"), "汇总 2");
                    TestRunner.True(stuOut.Contains("班级排名：第 1 名 / 共 3 人（按平均分）"), "排名");

                    string clsOut = RunMenu(delegate { new ReportMenu(db, stat, report, student, course).Run(); }, "2\n\n\n0\n");
                    TestRunner.True(clsOut.Contains("统计范围：全校"), "统计范围");
                    TestRunner.True(clsOut.Contains("平均分：79.36    最高分：96    最低分：55"), "概览");
                    TestRunner.True(clsOut.Contains("标准差：11.79"), "标准差");
                    TestRunner.True(clsOut.Contains("20230002 李四  C003 计算机网络  58 分（差 2 分及格）"), "不及格行");
                });
            });

            TestRunner.Case("ReportMenu：课程统计、班级统计、分布、排行榜", delegate
            {
                WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string couOut = RunMenu(delegate { new ReportMenu(db, stat, report, student, course).Run(); }, "3\n\n0\n");
                    TestRunner.True(couOut.Contains("【全部课程统计】"), "课程统计标题");
                    TestRunner.True(couOut.Contains("平均分最低：C003 计算机网络（77.33 分）"), "最低课程");
                    TestRunner.True(couOut.Contains("平均分最高：C001 程序设计基础（81.67 分）"), "最高课程");

                    string clsOut = RunMenu(delegate { new ReportMenu(db, stat, report, student, course).Run(); }, "4\n\n0\n");
                    TestRunner.True(clsOut.Contains("【全部班级统计】"), "班级统计标题");
                    TestRunner.True(clsOut.Contains("1. 计科2302  80.38 分（2 人）"), "班级排名");

                    string distOut = RunMenu(delegate { new ReportMenu(db, stat, report, student, course).Run(); }, "5\n\n0\n");
                    TestRunner.True(distOut.Contains("【成绩分布】"), "分布标题");
                    TestRunner.True(distOut.Contains("总计 25 条成绩，平均 79.36 分"), "分布汇总");
                    TestRunner.True(distOut.Contains("█"), "柱状图");

                    string rankOut = RunMenu(delegate { new ReportMenu(db, stat, report, student, course).Run(); }, "6\n\n\n0\n");
                    TestRunner.True(rankOut.Contains("【排行榜】"), "排行榜标题");
                    TestRunner.True(rankOut.Contains("统计范围：全校，共 6 人"), "排行榜范围");
                    TestRunner.True(rankOut.Contains("钱七"), "钱七");
                    TestRunner.True(rankOut.Contains("91.25"), "平均分");
                });
            });
        }

        // ---------- 系统工具菜单 ----------

        private static void TestSystemMenu()
        {
            TestRunner.Case("SystemMenu：备份、导出、查看文件、重新加载、恢复演示数据", delegate
            {
                WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string backupOut = RunMenu(delegate { new SystemMenu(db, report).Run(); }, "1\n\n0\n");
                    TestRunner.True(backupOut.Contains("【数据备份】"), "备份标题");
                    TestRunner.True(backupOut.Contains("已备份到："), "备份成功");
                    TestRunner.True(backupOut.Contains("备份目录现有 3 个文件"), "备份文件数");
                    string backupDir = Path.Combine(db.DataDirectory, "backup");
                    TestRunner.True(Directory.Exists(backupDir), "备份目录存在");
                    TestRunner.Equal(3, Directory.GetFiles(backupDir, "*.csv").Length, "备份 3 个文件");

                    string exportOut = RunMenu(delegate { new SystemMenu(db, report).Run(); }, "2\n\n\n0\n");
                    TestRunner.True(exportOut.Contains("【导出成绩明细 CSV】"), "导出标题");
                    TestRunner.True(exportOut.Contains("已导出 25 条记录到"), "导出成功");
                    string reportsDir = Path.Combine(db.DataDirectory, "reports");
                    TestRunner.True(Directory.Exists(reportsDir), "reports 目录存在");
                    TestRunner.Equal(1, Directory.GetFiles(reportsDir, "*.csv").Length, "导出文件存在");

                    string viewOut = RunMenu(delegate { new SystemMenu(db, report).Run(); }, "5\n\n0\n");
                    TestRunner.True(viewOut.Contains("【数据文件位置】"), "查看标题");
                    TestRunner.True(viewOut.Contains("行数核对（含表头）："), "行数核对");
                    TestRunner.True(viewOut.Contains("scores.csv"), "scores.csv");
                    TestRunner.True(viewOut.Contains("26 行"), "scores 26 行");

                    string reloadOut = RunMenu(delegate { new SystemMenu(db, report).Run(); }, "3\n\n0\n");
                    TestRunner.True(reloadOut.Contains("数据已重新加载：学生 6 人、课程 5 门、成绩 25 条"), "重新加载");

                    string restoreOut = RunMenu(delegate { new SystemMenu(db, report).Run(); }, "4\ny\ny\n\n0\n");
                    TestRunner.True(restoreOut.Contains("【恢复为演示数据】"), "恢复标题");
                    TestRunner.True(restoreOut.Contains("已恢复为演示数据：学生 6 人、课程 5 门、成绩 25 条"), "恢复成功");

                    string cancelOut = RunMenu(delegate { new SystemMenu(db, report).Run(); }, "4\n\n\n0\n");
                    TestRunner.True(cancelOut.Contains("已取消"), "取消恢复");
                });
            });
        }

        private static void TestRestoreSeed()
        {
            TestRunner.Case("DataContext：RestoreSeed 重置数据与保存失败回滚", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    StudentService student = new StudentService(db);
                    TestRunner.True(student.Delete("20230006"), "先删一个学生");
                    TestRunner.Equal(5, db.Students.Count, "删后 5 人");

                    TestRunner.True(db.RestoreSeed(), "RestoreSeed 应成功");
                    TestRunner.Equal(6, db.Students.Count, "恢复 6 人");
                    TestRunner.Equal(5, db.Courses.Count, "恢复 5 课");
                    TestRunner.Equal(25, db.Scores.Count, "恢复 25 条");

                    using (FileStream lf = new FileStream(db.StudentFile + ".tmp", FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        TestRunner.True(!db.RestoreSeed(), "保存失败应返回 false");
                        TestRunner.True(db.LastError.StartsWith("保存失败："), "LastError");
                        TestRunner.Equal(6, db.Students.Count, "回滚后仍 6 人");
                        TestRunner.Equal(25, db.Scores.Count, "回滚后仍 25 条");
                    }
                }
            });
        }

        // ---------- Program 组合根（真实进程） ----------

        private static void TestProgramProcess()
        {
            TestRunner.Case("Program：首次启动、加载数据、退出保存、再见", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    string output = RunProcess(tmp.Path, "0\n");
                    TestRunner.True(output.Contains("正在加载数据……"), "加载提示");
                    TestRunner.True(output.Contains("√ 数据加载完成：学生 6 人、课程 5 门、成绩 25 条"), "加载完成");
                    TestRunner.True(output.Contains("学 生 成 绩 管 理 系 统   v1.0"), "横幅");
                    TestRunner.True(output.Contains("感谢使用，再见！"), "再见");
                    TestRunner.True(File.Exists(Path.Combine(tmp.Path, "students.csv")), "students.csv");
                    TestRunner.True(File.Exists(Path.Combine(tmp.Path, "courses.csv")), "courses.csv");
                    TestRunner.True(File.Exists(Path.Combine(tmp.Path, "scores.csv")), "scores.csv");
                }
            });

            TestRunner.Case("Program：R7 加载失败进入只读、不覆盖原文件", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    byte[] before = File.ReadAllBytes(db.StudentFile);
                    string output;
                    using (FileStream lockFs = new FileStream(db.StudentFile, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                    {
                        output = RunProcess(tmp.Path, "\n0\n");
                    }
                    TestRunner.True(output.Contains("数据加载失败"), "失败提示");
                    TestRunner.True(output.Contains("只读模式"), "只读提示");
                    TestRunner.True(output.Contains("原文件不会被覆盖"), "保护提示");
                    byte[] after = File.ReadAllBytes(db.StudentFile);
                    TestRunner.Equal(before.Length, after.Length, "原文件长度不变");
                    for (int i = 0; i < before.Length; i++)
                        TestRunner.Equal(before[i], after[i], "原文件内容不变");
                }
            });

            TestRunner.Case("Program：EOF（重定向输入耗尽）正常退出", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    string output = RunProcess(tmp.Path, "");
                    TestRunner.True(output.Contains("感谢使用，再见！"), "正常退出");
                }
            });
        }
    }
}
