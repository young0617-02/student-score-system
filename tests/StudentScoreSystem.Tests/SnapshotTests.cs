using System;
using StudentScoreSystem.Data;
using StudentScoreSystem.Services;
using StudentScoreSystem.UI;

namespace StudentScoreSystem.Tests
{
    /// <summary>P7：文档第 11 章 11.1~11.29 共 29 段输出快照对照（日期/路径/时间戳归一化）。</summary>
    internal static class SnapshotTests
    {
        public static void Run()
        {
            Console.WriteLine();
            Console.WriteLine("== P7 11.1~11.29 输出快照 ==");

            Snapshot("11.1 首次启动", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    string raw = TestHost.RunProcess(tmp.Path, TestHost.In("0"));
                    string output = TestHost.Normalize(raw, tmp.Path);
                    TestRunner.True(output.Contains("正在加载数据……"), "加载提示");
                    TestRunner.True(output.Contains("√ 数据加载完成：学生 6 人、课程 5 门、成绩 25 条"), "加载完成");
                    TestRunner.True(output.Contains("数据目录：<DATA>"), "数据目录归一化");
                    TestRunner.True(output.Contains("学 生 成 绩 管 理 系 统   v1.0"), "横幅");
                    TestRunner.True(output.Contains("学生 6 人 | 课程 5 门 | 成绩 25 条 | 全校平均 79.36 分 | 不及格 2 人次"), "概览");
                    TestRunner.True(output.Contains("最高分：钱七（程序设计基础 96 分）"), "最高分");
                }
            });

            Snapshot("11.2 学生列表", delegate
            {
                TestHost.WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string output = TestHost.RunMenu(delegate { new StudentMenu(db, student, score).Run(); }, TestHost.In("1", "1", "", "0"));
                    TestRunner.True(output.Contains("【学生列表】"), "标题");
                    TestRunner.True(output.Contains("学号      姓名  性别  年龄  班级      入学年份"), "表头");
                    TestRunner.True(output.Contains("20230001  张三  男      19  计科2301  2023"), "数据行");
                    TestRunner.True(output.Contains("共 6 条记录（排序方式：id）"), "尾行");
                });
            });

            Snapshot("11.3 添加学生", delegate
            {
                TestHost.WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string output = TestHost.RunMenu(delegate { new StudentMenu(db, student, score).Run(); }, TestHost.In("2", "", "周九", "1", "19", "计科2301", "2023", "", "0"));
                    TestRunner.True(output.Contains("【添加学生】"), "标题");
                    TestRunner.True(output.Contains("建议学号：20230007（直接回车采用）"), "建议学号");
                    TestRunner.True(output.Contains("已有班级：计科2301、计科2302、软工2301"), "已有班级");
                    TestRunner.True(output.Contains("√ 已添加学生 周九"), "成功行");
                });
            });

            Snapshot("11.4 修改学生", delegate
            {
                TestHost.WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string output = TestHost.RunMenu(delegate { new StudentMenu(db, student, score).Run(); }, TestHost.In("3", "20230002", "", "", "22", "", "", "", "", "0"));
                    TestRunner.True(output.Contains("【修改学生】"), "标题");
                    TestRunner.True(output.Contains("当前信息：20230002 李四 男 20岁 计科2301 2023级"), "当前信息");
                    TestRunner.True(output.Contains("√ 已更新学生 李四"), "成功行");
                });
            });

            Snapshot("11.5 删除学生（连带删成绩）", delegate
            {
                TestHost.WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string output = TestHost.RunMenu(delegate { new StudentMenu(db, student, score).Run(); }, TestHost.In("4", "20230006", "y", "", "0"));
                    TestRunner.True(output.Contains("【删除学生】"), "标题");
                    TestRunner.True(output.Contains("! 即将删除：20230006 孙八 女 19岁 软工2301 2023级"), "删除对象");
                    TestRunner.True(output.Contains("! 该学生的 3 条成绩记录也会一并删除！"), "连带提示");
                    TestRunner.True(output.Contains("√ 已删除学生 孙八，同时删除 3 条成绩"), "成功行");
                });
            });

            Snapshot("11.6 查找学生", delegate
            {
                TestHost.WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string output = TestHost.RunMenu(delegate { new StudentMenu(db, student, score).Run(); }, TestHost.In("5", "计科", "", "0"));
                    TestRunner.True(output.Contains("【查找学生】"), "标题");
                    TestRunner.True(output.Contains("找到 5 条记录"), "命中数");
                });
            });

            Snapshot("11.7 查看某个学生的成绩", delegate
            {
                TestHost.WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string output = TestHost.RunMenu(delegate { new StudentMenu(db, student, score).Run(); }, TestHost.In("6", "20230001", "", "0"));
                    TestRunner.True(output.Contains("【学生成绩明细】"), "标题");
                    TestRunner.True(output.Contains("20230001 张三 男 19岁 计科2301 2023级"), "学生信息");
                    TestRunner.True(output.Contains("共 5 门，总分 435，平均分 87"), "汇总");
                });
            });

            Snapshot("11.8 课程列表", delegate
            {
                TestHost.WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string output = TestHost.RunMenu(delegate { new CourseMenu(db, course, score).Run(); }, TestHost.In("1", "", "", "0"));
                    TestRunner.True(output.Contains("【课程列表】"), "标题");
                    TestRunner.True(output.Contains("C001    程序设计基础     4  必修  6"), "C001 行");
                    TestRunner.True(output.Contains("共 5 门课程，必修总学分 14"), "汇总");
                });
            });

            Snapshot("11.9 添加课程", delegate
            {
                TestHost.WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string output = TestHost.RunMenu(delegate { new CourseMenu(db, course, score).Run(); }, TestHost.In("2", "", "编译原理", "3.5", "", "", "0"));
                    TestRunner.True(output.Contains("【添加课程】"), "标题");
                    TestRunner.True(output.Contains("建议课程号：C006（直接回车采用）"), "建议课程号");
                    TestRunner.True(output.Contains("√ 已添加课程 编译原理"), "成功行");
                });
            });

            Snapshot("11.10 删除课程（连带删成绩）", delegate
            {
                TestHost.WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string output = TestHost.RunMenu(delegate { new CourseMenu(db, course, score).Run(); }, TestHost.In("4", "C005", "y", "", "0"));
                    TestRunner.True(output.Contains("【删除课程】"), "标题");
                    TestRunner.True(output.Contains("! 即将删除：C005 人工智能导论 2学分 选修"), "删除对象");
                    TestRunner.True(output.Contains("! 该课程的 3 条成绩记录也会一并删除！"), "连带提示");
                    TestRunner.True(output.Contains("√ 已删除课程 人工智能导论，同时删除 3 条相关成绩"), "成功行");
                });
            });

            Snapshot("11.11 课程成绩排名", delegate
            {
                TestHost.WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string output = TestHost.RunMenu(delegate { new CourseMenu(db, course, score).Run(); }, TestHost.In("6", "C002", "", "0"));
                    TestRunner.True(output.Contains("【课程成绩明细】"), "标题");
                    TestRunner.True(output.Contains("C002 数据结构 4学分 必修"), "课程信息");
                    TestRunner.True(output.Contains("共 5 人，平均 77.6 分，最高 91，最低 55，及格率 80%"), "汇总");
                });
            });

            Snapshot("11.12 成绩列表", delegate
            {
                TestHost.WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string output = TestHost.RunMenu(delegate { new ScoreMenu(db, score, student, course).Run(); }, TestHost.In("1", "", "", "0"));
                    TestRunner.True(output.Contains("【成绩列表】"), "标题");
                    TestRunner.True(output.Contains("共 25 条，平均 79.36 分，不及格 2 条"), "汇总");
                });
            });

            Snapshot("11.13 录入成绩", delegate
            {
                TestHost.WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string output = TestHost.RunMenu(delegate { new ScoreMenu(db, score, student, course).Run(); }, TestHost.In("2", "6", "2", "88", "", "", "0"));
                    string normalized = TestHost.Normalize(output, db.DataDirectory);
                    TestRunner.True(normalized.Contains("【录入成绩】"), "标题");
                    TestRunner.True(normalized.Contains("   1  20230001  张三  计科2301"), "学生列表");
                    TestRunner.True(normalized.Contains("   1  C001    程序设计基础     4  ★"), "课程列表已考标记");
                    TestRunner.True(normalized.Contains("默认 <TODAY>"), "默认日期归一化");
                    TestRunner.True(normalized.Contains("√ 已录入 孙八 的 数据结构 成绩 88 分"), "成功行");
                    TestRunner.True(normalized.Contains("等级：良好，绩点：3.8"), "等级绩点");
                });
            });

            Snapshot("11.14 重复录入被拦截", delegate
            {
                TestHost.WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string output = TestHost.RunMenu(delegate { new ScoreMenu(db, score, student, course).Run(); }, TestHost.In("2", "6", "3", "88", "", "", "0"));
                    TestRunner.True(output.Contains("× 学号 20230006 的课程 C003 已有成绩，请用「修改」而不是「录入」"), "重复提示");
                });
            });

            Snapshot("11.15 输入校验", delegate
            {
                TestHost.WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string output = TestHost.RunMenu(delegate { new ScoreMenu(db, score, student, course).Run(); }, TestHost.In("2", "99", "6", "2", "150", "88", "", "", "0"));
                    TestRunner.True(output.Contains("× 数值必须在 0 ~ 6 之间"), "序号越界");
                    TestRunner.True(output.Contains("× 数值必须在 0 ~ 100 之间"), "分数越界");
                    TestRunner.True(output.Contains("√ 已录入 孙八 的 数据结构 成绩 88 分"), "正常录入");
                });
            });

            Snapshot("11.16 修改成绩", delegate
            {
                TestHost.WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string output = TestHost.RunMenu(delegate { new ScoreMenu(db, score, student, course).Run(); }, TestHost.In("3", "20230002", "3", "62", "", "", "0"));
                    TestRunner.True(output.Contains("【修改成绩】"), "标题");
                    TestRunner.True(output.Contains("当前：C003 58 分（不及格）"), "当前值");
                    TestRunner.True(output.Contains("√ 学号 20230002 的课程 C003 成绩已改为 62 分（原 58 分）"), "成功行");
                });
            });

            Snapshot("11.17 删除成绩", delegate
            {
                TestHost.WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string output = TestHost.RunMenu(delegate { new ScoreMenu(db, score, student, course).Run(); }, TestHost.In("4", "20230003", "4", "y", "", "0"));
                    TestRunner.True(output.Contains("【删除成绩】"), "标题");
                    TestRunner.True(output.Contains("! 即将删除：20230003 C004 的成绩 79 分"), "删除对象");
                    TestRunner.True(output.Contains("√ 已删除学号 20230003 课程 C004 的成绩"), "成功行");
                });
            });

            Snapshot("11.18 条件查询", delegate
            {
                TestHost.WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string output = TestHost.RunMenu(delegate { new ScoreMenu(db, score, student, course).Run(); }, TestHost.In("5", "张", "", "", "", "", "0"));
                    TestRunner.True(output.Contains("【按条件查询成绩】"), "标题");
                    TestRunner.True(output.Contains("共 5 条记录"), "结果数");
                });
            });

            Snapshot("11.19 不及格名单", delegate
            {
                TestHost.WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string output = TestHost.RunMenu(delegate { new ScoreMenu(db, score, student, course).Run(); }, TestHost.In("6", "", "0"));
                    TestRunner.True(output.Contains("【不及格名单（补考名单）】"), "标题");
                    TestRunner.True(output.Contains("! 共 2 人次不及格"), "人次");
                    TestRunner.True(output.Contains("C003 计算机网络：1 人不及格"), "课程汇总");
                });
            });

            Snapshot("11.20 个人成绩单", delegate
            {
                TestHost.WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string output = TestHost.RunMenu(delegate { new ReportMenu(db, stat, report, student, course).Run(); }, TestHost.In("1", "20230001", "", "0"));
                    string normalized = TestHost.Normalize(output, db.DataDirectory);
                    TestRunner.True(normalized.Contains("==================== 学 生 成 绩 单 ===================="), "标题");
                    TestRunner.True(normalized.Contains("打印时间：<DATETIME>"), "打印时间归一化");
                    TestRunner.True(normalized.Contains("C001    程序设计基础           4    92  优秀     4.2  2024-01-10"), "明细行");
                    TestRunner.True(normalized.Contains("考试门数：5    总分：435    平均分：87"), "汇总 1");
                    TestRunner.True(normalized.Contains("已修学分：16    加权平均绩点：3.76"), "汇总 2");
                    TestRunner.True(normalized.Contains("班级排名：第 1 名 / 共 3 人（按平均分）"), "排名");
                });
            });

            Snapshot("11.21 班级成绩报表（全校）", delegate
            {
                TestHost.WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string output = TestHost.RunMenu(delegate { new ReportMenu(db, stat, report, student, course).Run(); }, TestHost.In("2", "", "", "0"));
                    string normalized = TestHost.Normalize(output, db.DataDirectory);
                    TestRunner.True(normalized.Contains("==================== 班 级 成 绩 报 表 ===================="), "标题");
                    TestRunner.True(normalized.Contains("统计范围：全校"), "范围");
                    TestRunner.True(normalized.Contains("打印时间：<DATETIME>"), "打印时间归一化");
                    TestRunner.True(normalized.Contains("学生人数：6    成绩条数：25"), "人数条数");
                    TestRunner.True(normalized.Contains("平均分：79.36    最高分：96    最低分：55"), "平均最高最低");
                    TestRunner.True(normalized.Contains("及格率：92%    不及格人次：2"), "及格率");
                    TestRunner.True(normalized.Contains("标准差：11.79（越小说明全班水平越接近）"), "标准差");
                    TestRunner.True(normalized.Contains("   1  20230005 钱七             4      365    91.25   4.12  0"), "排名行");
                    TestRunner.True(normalized.Contains("  20230002 李四  C003 计算机网络  58 分（差 2 分及格）"), "不及格行");
                });
            });

            Snapshot("11.22 单个班级报表", delegate
            {
                TestHost.WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string output = TestHost.RunMenu(delegate { new ReportMenu(db, stat, report, student, course).Run(); }, TestHost.In("2", "计科2301", "", "0"));
                    string normalized = TestHost.Normalize(output, db.DataDirectory);
                    TestRunner.True(normalized.Contains("统计范围：计科2301"), "范围");
                    TestRunner.True(normalized.Contains("学生人数：3    成绩条数：14"), "人数条数");
                    TestRunner.True(normalized.Contains("平均分：79.93    最高分：95    最低分：58"), "平均最高最低");
                    TestRunner.True(normalized.Contains("及格率：92.86%    不及格人次：1"), "及格率");
                    TestRunner.True(normalized.Contains("标准差：10.57（越小说明全班水平越接近）"), "标准差");
                });
            });

            Snapshot("11.23 全部课程统计", delegate
            {
                TestHost.WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string output = TestHost.RunMenu(delegate { new ReportMenu(db, stat, report, student, course).Run(); }, TestHost.In("3", "", "0"));
                    TestRunner.True(output.Contains("【全部课程统计】"), "标题");
                    TestRunner.True(output.Contains("! 平均分最低：C003 计算机网络（77.33 分）"), "最低");
                    TestRunner.True(output.Contains("√ 平均分最高：C001 程序设计基础（81.67 分）"), "最高");
                });
            });

            Snapshot("11.24 全部班级统计", delegate
            {
                TestHost.WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string output = TestHost.RunMenu(delegate { new ReportMenu(db, stat, report, student, course).Run(); }, TestHost.In("4", "", "0"));
                    TestRunner.True(output.Contains("【全部班级统计】"), "标题");
                    TestRunner.True(output.Contains("计科2301"), "班级行");
                    TestRunner.True(output.Contains("1. 计科2302  80.38 分（2 人）"), "排名");
                });
            });

            Snapshot("11.25 成绩分布图", delegate
            {
                TestHost.WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string output = TestHost.RunMenu(delegate { new ReportMenu(db, stat, report, student, course).Run(); }, TestHost.In("5", "", "0"));
                    TestRunner.True(output.Contains("【成绩分布】"), "标题");
                    TestRunner.True(output.Contains("90-100 优秀"), "优秀段");
                    TestRunner.True(output.Contains("0-59   不及格"), "不及格段");
                    TestRunner.True(output.Contains("█"), "柱状图");
                    TestRunner.True(output.Contains("总计 25 条成绩，平均 79.36 分"), "汇总");
                });
            });

            Snapshot("11.26 排行榜", delegate
            {
                TestHost.WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string output = TestHost.RunMenu(delegate { new ReportMenu(db, stat, report, student, course).Run(); }, TestHost.In("6", "", "", "0"));
                    TestRunner.True(output.Contains("【排行榜】"), "标题");
                    TestRunner.True(output.Contains("   1  20230005  钱七  计科2302     4   365   91.25  4.12  "), "钱七行");
                    TestRunner.True(output.Contains("统计范围：全校，共 6 人"), "统计范围");
                    TestRunner.True(output.Contains("未参加考试者不参与排名"), "说明");
                });
            });

            Snapshot("11.27 数据备份", delegate
            {
                TestHost.WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string output = TestHost.RunMenu(delegate { new SystemMenu(db, report).Run(); }, TestHost.In("1", "", "0"));
                    string normalized = TestHost.Normalize(output, db.DataDirectory);
                    TestRunner.True(normalized.Contains("【数据备份】"), "标题");
                    TestRunner.True(normalized.Contains("已备份到：<DATA>\\backup"), "备份目录归一化");
                    TestRunner.True(normalized.Contains("备份目录现有 3 个文件"), "文件数");
                    TestRunner.True(normalized.Contains("students_<TS>.csv"), "students 备份");
                    TestRunner.True(normalized.Contains("scores_<TS>.csv"), "scores 备份");
                    TestRunner.True(normalized.Contains("courses_<TS>.csv"), "courses 备份");
                });
            });

            Snapshot("11.28 查看数据文件位置", delegate
            {
                TestHost.WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string output = TestHost.RunMenu(delegate { new SystemMenu(db, report).Run(); }, TestHost.In("5", "", "0"));
                    string normalized = TestHost.Normalize(output, db.DataDirectory);
                    TestRunner.True(normalized.Contains("【数据文件位置】"), "标题");
                    TestRunner.True(normalized.Contains("数据目录：<DATA>"), "目录归一化");
                    TestRunner.True(normalized.Contains("修改于 <DATETIME>"), "时间归一化");
                    TestRunner.True(normalized.Contains("行数核对（含表头）："), "行数标题");
                    TestRunner.True(normalized.Contains("courses.csv      6 行"), "courses 6 行");
                    TestRunner.True(normalized.Contains("scores.csv       26 行"), "scores 26 行");
                    TestRunner.True(normalized.Contains("students.csv     7 行"), "students 7 行");
                });
            });

            Snapshot("11.29 导出宽表 CSV", delegate
            {
                TestHost.WithSeed(delegate(DataContext db, StudentService student, CourseService course, ScoreService score, StatisticsService stat, ReportService report)
                {
                    string output = TestHost.RunMenu(delegate { new SystemMenu(db, report).Run(); }, TestHost.In("2", "", "", "0"));
                    string normalized = TestHost.Normalize(output, db.DataDirectory);
                    TestRunner.True(normalized.Contains("【导出成绩明细 CSV】"), "标题");
                    TestRunner.True(normalized.Contains("用 Excel 打开可以直接做透视表"), "说明");
                    TestRunner.True(normalized.Contains("√ 已导出 25 条记录到 <DATA>\\reports\\全部成绩明细_<TS>.csv"), "导出成功归一化");
                });
            });
        }

        private static void Snapshot(string name, Action body)
        {
            TestRunner.Case("快照 " + name, body);
        }
    }
}
