using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using StudentScoreSystem.Common;
using StudentScoreSystem.Models;

namespace StudentScoreSystem.Data
{
    /// <summary>数据访问层：持有三个内存集合，负责 Load/Save/SeedData/Backup；不写业务规则。</summary>
    public class DataContext
    {
        private readonly string _studentFile;
        private readonly string _courseFile;
        private readonly string _scoreFile;

        public List<Student> Students { get; private set; }
        public List<Course> Courses { get; private set; }
        public List<Score> Scores { get; private set; }
        public string DataDirectory { get; private set; }
        public string LastError { get; private set; }
        /// <summary>R7：Load 失败后进入只读模式，禁止任何保存。</summary>
        public bool IsReadOnly { get; private set; }

        public DataContext(string dataDir)
        {
            // S1（待确认实现）：相对数据目录按文档原意取 exe 所在目录解析，而非当前工作目录。
            string dir = string.IsNullOrWhiteSpace(dataDir) ? "Data" : dataDir.Trim();
            DataDirectory = Path.IsPathRooted(dir)
                ? dir
                : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, dir);

            Students = new List<Student>();
            Courses = new List<Course>();
            Scores = new List<Score>();
            LastError = string.Empty;
            IsReadOnly = false;

            _studentFile = Path.Combine(DataDirectory, "students.csv");
            _courseFile = Path.Combine(DataDirectory, "courses.csv");
            _scoreFile = Path.Combine(DataDirectory, "scores.csv");
        }

        public string StudentFile { get { return _studentFile; } }
        public string CourseFile { get { return _courseFile; } }
        public string ScoreFile { get { return _scoreFile; } }

        /// <summary>加载三个 CSV；三文件都不存在视为首次运行并生成种子数据；失败进入只读模式（R7）。</summary>
        public bool Load()
        {
            try
            {
                Students.Clear();
                Courses.Clear();
                Scores.Clear();
                LastError = string.Empty;
                IsReadOnly = false;

                bool firstRun = !File.Exists(_studentFile)
                             && !File.Exists(_courseFile)
                             && !File.Exists(_scoreFile);

                if (firstRun)
                {
                    SeedData();
                    Save();
                    return true;
                }

                LoadStudents();
                LoadCourses();
                LoadScores();
                return true;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                IsReadOnly = true;
                return false;
            }
        }

        private void LoadStudents()
        {
            List<string[]> rows = CsvFile.Read(_studentFile);
            for (int i = 1; i < rows.Count; i++)
            {
                string[] f = rows[i];
                if (f.Length < 6)
                    continue;
                try
                {
                    Student s = new Student();
                    s.Id = f[0];
                    s.Name = f[1];
                    s.Gender = (Gender)int.Parse(f[2], CultureInfo.InvariantCulture);
                    s.Age = int.Parse(f[3], CultureInfo.InvariantCulture);
                    s.ClassName = f[4];
                    s.EnrollYear = int.Parse(f[5], CultureInfo.InvariantCulture);
                    Students.Add(s);
                }
                catch (Exception)
                {
                    continue;
                }
            }
        }

        private void LoadCourses()
        {
            List<string[]> rows = CsvFile.Read(_courseFile);
            for (int i = 1; i < rows.Count; i++)
            {
                string[] f = rows[i];
                if (f.Length < 4)
                    continue;
                try
                {
                    Course c = new Course();
                    c.Code = f[0];
                    c.Name = f[1];
                    c.Credit = double.Parse(f[2], CultureInfo.InvariantCulture);
                    int required = int.Parse(f[3], CultureInfo.InvariantCulture);
                    if (required != 0 && required != 1)
                        continue;
                    c.IsRequired = required == 1;
                    Courses.Add(c);
                }
                catch (Exception)
                {
                    continue;
                }
            }
        }

        private void LoadScores()
        {
            List<string[]> rows = CsvFile.Read(_scoreFile);
            for (int i = 1; i < rows.Count; i++)
            {
                string[] f = rows[i];
                if (f.Length < 4)
                    continue;
                try
                {
                    Score sc = new Score();
                    sc.StudentId = f[0];
                    sc.CourseCode = f[1];
                    sc.Value = double.Parse(f[2], CultureInfo.InvariantCulture);
                    sc.ExamDate = DateTime.ParseExact(f[3], "yyyy-MM-dd", CultureInfo.InvariantCulture);
                    Scores.Add(sc);
                }
                catch (Exception)
                {
                    continue;
                }
            }
        }

        /// <summary>三个集合写回 CSV；只读模式拒绝保存（R7）；任一文件失败返回 false + LastError。</summary>
        public bool Save()
        {
            if (IsReadOnly)
            {
                LastError = "当前为只读模式（数据加载失败），禁止保存";
                return false;
            }

            try
            {
                LastError = string.Empty;

                List<string[]> stuRows = new List<string[]>();
                foreach (Student s in Students)
                {
                    stuRows.Add(new string[]
                    {
                        s.Id,
                        s.Name,
                        ((int)s.Gender).ToString(CultureInfo.InvariantCulture),
                        s.Age.ToString(CultureInfo.InvariantCulture),
                        s.ClassName,
                        s.EnrollYear.ToString(CultureInfo.InvariantCulture)
                    });
                }
                CsvFile.Write(_studentFile, new string[] { "学号", "姓名", "性别", "年龄", "班级", "入学年份" }, stuRows);

                List<string[]> couRows = new List<string[]>();
                foreach (Course c in Courses)
                {
                    couRows.Add(new string[]
                    {
                        c.Code,
                        c.Name,
                        c.Credit.ToString("0.##", CultureInfo.InvariantCulture),
                        c.IsRequired ? "1" : "0"
                    });
                }
                CsvFile.Write(_courseFile, new string[] { "课程号", "课程名称", "学分", "必修" }, couRows);

                List<string[]> scoRows = new List<string[]>();
                foreach (Score sc in Scores)
                {
                    scoRows.Add(new string[]
                    {
                        sc.StudentId,
                        sc.CourseCode,
                        sc.Value.ToString("0.##", CultureInfo.InvariantCulture),
                        sc.ExamDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                    });
                }
                CsvFile.Write(_scoreFile, new string[] { "学号", "课程号", "分数", "考试日期" }, scoRows);

                return true;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                return false;
            }
        }

        public Student FindStudent(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return null;
            string key = id.Trim();
            return Students.Find(s => string.Equals(s.Id, key, StringComparison.OrdinalIgnoreCase));
        }

        public Course FindCourse(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
                return null;
            string key = code.Trim();
            return Courses.Find(c => string.Equals(c.Code, key, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>备份三个 CSV 到数据目录下 backup/，文件名带秒级时间戳；失败返回 null + LastError。</summary>
        public string Backup()
        {
            try
            {
                string backupDir = Path.Combine(DataDirectory, "backup");
                Directory.CreateDirectory(backupDir);
                string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
                CopyIfExists(_studentFile, Path.Combine(backupDir, "students_" + stamp + ".csv"));
                CopyIfExists(_courseFile, Path.Combine(backupDir, "courses_" + stamp + ".csv"));
                CopyIfExists(_scoreFile, Path.Combine(backupDir, "scores_" + stamp + ".csv"));
                LastError = string.Empty;
                return backupDir;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                return null;
            }
        }

        private static void CopyIfExists(string source, string dest)
        {
            if (File.Exists(source))
                File.Copy(source, dest, true);
        }

        /// <summary>种子数据：6 学生 / 5 课程 / 25 成绩（文档 9.3）。</summary>
        /// <summary>恢复演示数据：清空集合后重新生成 6/5/25 并落盘；保存失败回滚内存（待确认范围项，按文档 8.3 保守实现）。</summary>
        public bool RestoreSeed()
        {
            if (IsReadOnly)
            {
                LastError = "当前为只读模式（数据加载失败），禁止恢复演示数据";
                return false;
            }

            List<Student> oldStudents = new List<Student>(Students);
            List<Course> oldCourses = new List<Course>(Courses);
            List<Score> oldScores = new List<Score>(Scores);

            Students.Clear();
            Courses.Clear();
            Scores.Clear();
            SeedData();

            if (!Save())
            {
                LastError = "保存失败：" + LastError;
                Students.Clear();
                Students.AddRange(oldStudents);
                Courses.Clear();
                Courses.AddRange(oldCourses);
                Scores.Clear();
                Scores.AddRange(oldScores);
                return false;
            }
            return true;
        }

        private void SeedData()
        {
            Students.Add(new Student("20230001", "张三", Gender.男, 19, "计科2301", 2023));
            Students.Add(new Student("20230002", "李四", Gender.男, 20, "计科2301", 2023));
            Students.Add(new Student("20230003", "王五", Gender.女, 19, "计科2301", 2023));
            Students.Add(new Student("20230004", "赵六", Gender.女, 20, "计科2302", 2023));
            Students.Add(new Student("20230005", "钱七", Gender.男, 21, "计科2302", 2023));
            Students.Add(new Student("20230006", "孙八", Gender.女, 19, "软工2301", 2023));

            Courses.Add(new Course("C001", "程序设计基础", 4.0, true));
            Courses.Add(new Course("C002", "数据结构", 4.0, true));
            Courses.Add(new Course("C003", "计算机网络", 3.0, true));
            Courses.Add(new Course("C004", "数据库原理", 3.0, true));
            Courses.Add(new Course("C005", "人工智能导论", 2.0, false));

            DateTime d = new DateTime(2024, 1, 10);

            AddSeedScore("20230001", "C001", 92, d);
            AddSeedScore("20230001", "C002", 88, d);
            AddSeedScore("20230001", "C003", 76, d);
            AddSeedScore("20230001", "C004", 95, d);
            AddSeedScore("20230001", "C005", 84, d);

            AddSeedScore("20230002", "C001", 78, d);
            AddSeedScore("20230002", "C002", 65, d);
            AddSeedScore("20230002", "C003", 58, d);
            AddSeedScore("20230002", "C004", 72, d);
            AddSeedScore("20230002", "C005", 69, d);

            AddSeedScore("20230003", "C001", 88, d);
            AddSeedScore("20230003", "C002", 91, d);
            AddSeedScore("20230003", "C003", 84, d);
            AddSeedScore("20230003", "C004", 79, d);

            AddSeedScore("20230004", "C001", 62, d);
            AddSeedScore("20230004", "C002", 55, d);
            AddSeedScore("20230004", "C003", 71, d);
            AddSeedScore("20230004", "C005", 90, d);

            AddSeedScore("20230005", "C001", 96, d);
            AddSeedScore("20230005", "C002", 89, d);
            AddSeedScore("20230005", "C003", 93, d);
            AddSeedScore("20230005", "C004", 87, d);

            AddSeedScore("20230006", "C001", 74, d);
            AddSeedScore("20230006", "C003", 82, d);
            AddSeedScore("20230006", "C004", 66, d);
        }

        private void AddSeedScore(string studentId, string courseCode, double value, DateTime date)
        {
            Scores.Add(new Score(studentId, courseCode, value, date));
        }
    }
}
