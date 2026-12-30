using System;
using System.IO;
using System.Text;
using StudentScoreSystem.Data;
using StudentScoreSystem.Models;

namespace StudentScoreSystem.Tests
{
    /// <summary>P3 阶段用例：DataContext 的首次运行、读写往返、脏行跳过、只读保护、备份。</summary>
    internal static class DataContextTests
    {
        public static void Run()
        {
            Console.WriteLine();
            Console.WriteLine("== P3 Data ==");

            TestRunner.Case("DataContext：首次运行生成 6/5/25 种子数据并落盘", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    bool ok = db.Load();
                    TestRunner.True(ok, "首次 Load 应成功");
                    TestRunner.Equal(string.Empty, db.LastError, "LastError");
                    TestRunner.True(!db.IsReadOnly, "不应只读");
                    TestRunner.Equal(6, db.Students.Count, "学生数");
                    TestRunner.Equal(5, db.Courses.Count, "课程数");
                    TestRunner.Equal(25, db.Scores.Count, "成绩数");

                    TestRunner.True(File.Exists(db.StudentFile), "students.csv");
                    TestRunner.True(File.Exists(db.CourseFile), "courses.csv");
                    TestRunner.True(File.Exists(db.ScoreFile), "scores.csv");

                    TestRunner.Equal("张三", db.FindStudent("20230001").Name, "张三");
                    TestRunner.Equal("孙八", db.FindStudent("20230006").Name, "孙八");
                    TestRunner.Equal("数据结构", db.FindCourse("c002").Name, "课程大小写不敏感");
                    TestRunner.Equal("人工智能导论", db.FindCourse("C005").Name, "C005");
                    TestRunner.Near(58, FindScore(db, "20230002", "C003").Value, 0.0001, "李四 C003");
                    TestRunner.Near(55, FindScore(db, "20230004", "C002").Value, 0.0001, "赵六 C002");
                    TestRunner.Near(96, FindScore(db, "20230005", "C001").Value, 0.0001, "钱七 C001");
                }
            });

            TestRunner.Case("DataContext：三文件表头、行数、格式与编码/换行", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();

                    string stuText = File.ReadAllText(db.StudentFile, Encoding.UTF8);
                    string couText = File.ReadAllText(db.CourseFile, Encoding.UTF8);
                    string scoText = File.ReadAllText(db.ScoreFile, Encoding.UTF8);

                    TestRunner.True(stuText.StartsWith("学号,姓名,性别,年龄,班级,入学年份\r\n"), "students 表头");
                    TestRunner.True(couText.StartsWith("课程号,课程名称,学分,必修\r\n"), "courses 表头");
                    TestRunner.True(scoText.StartsWith("学号,课程号,分数,考试日期\r\n"), "scores 表头");
                    TestRunner.True(stuText.Contains("20230001,张三,1,19,计科2301,2023\r\n"), "学生行格式");
                    TestRunner.True(couText.Contains("C001,程序设计基础,4,1\r\n"), "课程行格式（学分去尾零、必修 1）");
                    TestRunner.True(couText.Contains("C005,人工智能导论,2,0\r\n"), "选修 0");
                    TestRunner.True(scoText.Contains("20230001,C001,92,2024-01-10\r\n"), "成绩行格式");

                    TestRunner.Equal(7, CountLines(stuText), "students 行数（含表头）");
                    TestRunner.Equal(6, CountLines(couText), "courses 行数（含表头）");
                    TestRunner.Equal(26, CountLines(scoText), "scores 行数（含表头）");

                    byte[] bytes = File.ReadAllBytes(db.StudentFile);
                    TestRunner.True(!(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF), "不应写 BOM");
                    AssertCrLfOnly(stuText);
                }
            });

            TestRunner.Case("DataContext：相对数据目录按 exe 所在目录解析（S1 待确认实现）", delegate
            {
                DataContext db = new DataContext("Data");
                string expected = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data");
                TestRunner.Equal(expected, db.DataDirectory, "相对路径基准");
            });

            TestRunner.Case("DataContext：保存-重载往返，含逗号/引号字段", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    db.Students.Add(new Student("20230007", "张,三", Gender.男, 20, "计\"科2301", 2023));
                    TestRunner.True(db.Save(), "Save 应成功");

                    string text = File.ReadAllText(db.StudentFile, Encoding.UTF8);
                    TestRunner.True(text.Contains("20230007,\"张,三\""), "姓名含逗号应加引号");
                    TestRunner.True(text.Contains("\"计\"\"科2301\""), "班级含引号应双写");

                    DataContext db2 = new DataContext(tmp.Path);
                    TestRunner.True(db2.Load(), "重载应成功");
                    Student loaded = db2.FindStudent("20230007");
                    TestRunner.True(loaded != null, "应读回新学生");
                    TestRunner.Equal("张,三", loaded.Name, "姓名往返");
                    TestRunner.Equal("计\"科2301", loaded.ClassName, "班级往返");
                }
            });

            TestRunner.Case("DataContext：单条脏数据跳过，其余正常加载", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    string content = "学号,姓名,性别,年龄,班级,入学年份\r\n"
                        + "20230001,张三,1,19,计科2301,2023\r\n"
                        + "20230002,李四,1\r\n"
                        + "20230003,王五,1,abc,计科2301,2023\r\n"
                        + "20230004,赵六,2,20,计科2302,2023\r\n";
                    File.WriteAllText(Path.Combine(tmp.Path, "students.csv"), content, new UTF8Encoding(false));
                    File.WriteAllText(Path.Combine(tmp.Path, "courses.csv"), "课程号,课程名称,学分,必修\r\n", new UTF8Encoding(false));
                    File.WriteAllText(Path.Combine(tmp.Path, "scores.csv"), "学号,课程号,分数,考试日期\r\n", new UTF8Encoding(false));

                    DataContext db = new DataContext(tmp.Path);
                    TestRunner.True(db.Load(), "Load 应成功");
                    TestRunner.Equal(2, db.Students.Count, "坏行应被跳过");
                    TestRunner.Equal("20230001", db.Students[0].Id, "第 1 条");
                    TestRunner.Equal("20230004", db.Students[1].Id, "第 2 条");
                    TestRunner.Equal(string.Empty, db.LastError, "不报错");
                }
            });

            TestRunner.Case("DataContext：只缺部分文件时不触发种子数据", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    string content = "学号,姓名,性别,年龄,班级,入学年份\r\n20230001,张三,1,19,计科2301,2023\r\n";
                    File.WriteAllText(Path.Combine(tmp.Path, "students.csv"), content, new UTF8Encoding(false));

                    DataContext db = new DataContext(tmp.Path);
                    TestRunner.True(db.Load(), "Load 应成功");
                    TestRunner.Equal(1, db.Students.Count, "只读学生");
                    TestRunner.Equal(0, db.Courses.Count, "缺课程文件读成空集合");
                    TestRunner.Equal(0, db.Scores.Count, "缺成绩文件读成空集合");
                }
            });

            TestRunner.Case("DataContext：加载失败进入只读（R7），拒绝保存且原文件不变", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext seed = new DataContext(tmp.Path);
                    seed.Load();
                    byte[] before = File.ReadAllBytes(seed.StudentFile);

                    using (FileStream lockFs = new FileStream(seed.StudentFile, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                    {
                        DataContext db2 = new DataContext(tmp.Path);
                        bool ok = db2.Load();
                        TestRunner.True(!ok, "被独占锁定时 Load 应失败");
                        TestRunner.True(db2.IsReadOnly, "应进入只读模式");
                        TestRunner.True(!string.IsNullOrEmpty(db2.LastError), "应记录 LastError");

                        bool saved = db2.Save();
                        TestRunner.True(!saved, "只读模式 Save 应返回 false");
                        TestRunner.True(db2.LastError.IndexOf("只读", StringComparison.Ordinal) >= 0, "应提示只读");
                    }

                    byte[] after = File.ReadAllBytes(seed.StudentFile);
                    TestRunner.Equal(before.Length, after.Length, "文件长度不变");
                    for (int i = 0; i < before.Length; i++)
                        TestRunner.Equal(before[i], after[i], "文件内容不变");
                }
            });

            TestRunner.Case("DataContext：保存失败返回 false 且记录 LastError", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    string tempPath = db.StudentFile + ".tmp";
                    using (FileStream lockFs = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        bool saved = db.Save();
                        TestRunner.True(!saved, "临时文件被占用时 Save 应失败");
                        TestRunner.True(!string.IsNullOrEmpty(db.LastError), "应记录 LastError");
                    }
                }
            });

            TestRunner.Case("DataContext：备份三文件且内容一致", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    string backupDir = db.Backup();
                    TestRunner.True(backupDir != null, "Backup 应返回目录");
                    TestRunner.True(Directory.Exists(backupDir), "备份目录存在");
                    TestRunner.Equal(string.Empty, db.LastError, "LastError");
                    TestRunner.Equal(1, Directory.GetFiles(backupDir, "students_*.csv").Length, "学生备份");
                    TestRunner.Equal(1, Directory.GetFiles(backupDir, "courses_*.csv").Length, "课程备份");
                    TestRunner.Equal(1, Directory.GetFiles(backupDir, "scores_*.csv").Length, "成绩备份");

                    string stuBackup = Directory.GetFiles(backupDir, "students_*.csv")[0];
                    string couBackup = Directory.GetFiles(backupDir, "courses_*.csv")[0];
                    string scoBackup = Directory.GetFiles(backupDir, "scores_*.csv")[0];
                    AssertBytesEqual(File.ReadAllBytes(db.StudentFile), File.ReadAllBytes(stuBackup), "学生备份内容");
                    AssertBytesEqual(File.ReadAllBytes(db.CourseFile), File.ReadAllBytes(couBackup), "课程备份内容");
                    AssertBytesEqual(File.ReadAllBytes(db.ScoreFile), File.ReadAllBytes(scoBackup), "成绩备份内容");
                }
            });

            TestRunner.Case("DataContext：FindStudent/FindCourse 空值与未命中返回 null", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    DataContext db = new DataContext(tmp.Path);
                    db.Load();
                    TestRunner.Equal(null, db.FindStudent("99999999"), "未命中学生");
                    TestRunner.Equal(null, db.FindStudent(null), "null 学号");
                    TestRunner.Equal(null, db.FindStudent("   "), "空白学号");
                    TestRunner.Equal(null, db.FindCourse("C999"), "未命中课程");
                    TestRunner.Equal(null, db.FindCourse(null), "null 课程号");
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

        private static int CountLines(string text)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            int count = 0;
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == '\n') count++;
            }
            if (text[text.Length - 1] != '\n') count++;
            return count;
        }

        private static void AssertCrLfOnly(string text)
        {
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == '\n')
                    TestRunner.True(i > 0 && text[i - 1] == '\r', "不应出现孤立 LF");
            }
        }

        private static void AssertBytesEqual(byte[] expected, byte[] actual, string message)
        {
            TestRunner.Equal(expected.Length, actual.Length, message + " 长度");
            for (int i = 0; i < expected.Length; i++)
                TestRunner.Equal(expected[i], actual[i], message + " 字节 " + i);
        }
    }
}
