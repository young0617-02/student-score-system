using System;
using System.Collections.Generic;
using System.Linq;
using StudentScoreSystem.Data;
using StudentScoreSystem.Models;

namespace StudentScoreSystem.Services
{
    public class StudentStat
    {
        public string StudentId { get; set; }
        public string Name { get; set; }
        public string ClassName { get; set; }
        public int CourseCount { get; set; }
        public double TotalScore { get; set; }
        public double Average { get; set; }
        public double MaxScore { get; set; }
        public double MinScore { get; set; }
        public int FailCount { get; set; }
        public double GradePoint { get; set; }
        public int Rank { get; set; }
    }

    public class CourseStat
    {
        public string CourseCode { get; set; }
        public string CourseName { get; set; }
        public double Credit { get; set; }
        public bool IsRequired { get; set; }
        public int StudentCount { get; set; }
        public double Average { get; set; }
        public double MaxScore { get; set; }
        public double MinScore { get; set; }
        public int PassCount { get; set; }
        public double PassRate { get; set; }
        public Dictionary<GradeLevel, int> LevelCount { get; set; }
    }

    public class ClassStat
    {
        public string ClassName { get; set; }
        public int StudentCount { get; set; }
        public int ScoreCount { get; set; }
        public double Average { get; set; }
        public double MaxScore { get; set; }
        public double MinScore { get; set; }
        public int FailCount { get; set; }
        public double PassRate { get; set; }
        public double StdDev { get; set; }
    }

    public class OverviewStat
    {
        public int StudentCount { get; set; }
        public int CourseCount { get; set; }
        public int ScoreCount { get; set; }
        public double Average { get; set; }
        public double MaxScore { get; set; }
        public double MinScore { get; set; }
        public double PassRate { get; set; }
        public int FailCount { get; set; }
        public double StdDev { get; set; }
        public string MaxStudentName { get; set; }
        public string MaxCourseName { get; set; }
    }

    /// <summary>统计与排名：只返回结果，不打印；口径见需求确认版 1.5 节（文档 7.5/7.6）。</summary>
    public class StatisticsService
    {
        private readonly DataContext _db;

        public StatisticsService(DataContext db)
        {
            _db = db;
        }

        public StudentStat GetStudentStat(string studentId)
        {
            Student stu = _db.FindStudent(studentId);
            if (stu == null)
                return null;

            List<Score> scores = _db.Scores
                .Where(s => string.Equals(s.StudentId, studentId, StringComparison.OrdinalIgnoreCase))
                .ToList();

            StudentStat stat = new StudentStat();
            stat.StudentId = stu.Id;
            stat.Name = stu.Name;
            stat.ClassName = stu.ClassName;
            stat.CourseCount = scores.Count;
            if (scores.Count == 0)
                return stat;

            stat.TotalScore = Math.Round(scores.Sum(s => s.Value), 2);
            stat.Average = Math.Round(scores.Average(s => s.Value), 2);
            stat.MaxScore = scores.Max(s => s.Value);
            stat.MinScore = scores.Min(s => s.Value);
            stat.FailCount = scores.Count(s => !s.IsPass);
            // 排行榜/班级报表的“绩点”列：各门课程绩点的简单平均（口径见需求确认版 D3）。
            stat.GradePoint = Math.Round(scores.Average(s => s.GradePoint), 2);
            return stat;
        }

        public CourseStat GetCourseStat(string courseCode)
        {
            Course course = _db.FindCourse(courseCode);
            if (course == null)
                return null;

            List<Score> scores = _db.Scores
                .Where(s => string.Equals(s.CourseCode, course.Code, StringComparison.OrdinalIgnoreCase))
                .ToList();

            CourseStat stat = new CourseStat();
            stat.CourseCode = course.Code;
            stat.CourseName = course.Name;
            stat.Credit = course.Credit;
            stat.IsRequired = course.IsRequired;
            if (scores.Count == 0)
            {
                stat.LevelCount = EmptyLevelCount();
                return stat;
            }

            stat.StudentCount = scores.Count;
            stat.Average = Math.Round(scores.Average(s => s.Value), 2);
            stat.MaxScore = scores.Max(s => s.Value);
            stat.MinScore = scores.Min(s => s.Value);
            stat.PassCount = scores.Count(s => s.IsPass);
            stat.PassRate = (double)stat.PassCount / stat.StudentCount;
            stat.LevelCount = CountByLevel(scores);
            return stat;
        }

        public List<CourseStat> GetAllCourseStats()
        {
            return _db.Courses
                .OrderBy(c => c.Code, StringComparer.Ordinal)
                .Select(c => GetCourseStat(c.Code))
                .ToList();
        }

        public ClassStat GetClassStat(string className)
        {
            List<Student> students = _db.Students
                .Where(s => string.Equals(s.ClassName, className, StringComparison.OrdinalIgnoreCase))
                .ToList();

            ClassStat stat = new ClassStat();
            stat.ClassName = className;
            stat.StudentCount = students.Count;

            HashSet<string> ids = new HashSet<string>(
                students.Select(s => s.Id), StringComparer.OrdinalIgnoreCase);
            List<Score> scores = _db.Scores
                .Where(s => ids.Contains(s.StudentId))
                .ToList();

            stat.ScoreCount = scores.Count;
            if (scores.Count == 0)
                return stat;

            double rawAverage = scores.Average(s => s.Value);
            stat.Average = Math.Round(rawAverage, 2);
            stat.MaxScore = scores.Max(s => s.Value);
            stat.MinScore = scores.Min(s => s.Value);
            stat.FailCount = scores.Count(s => !s.IsPass);
            stat.PassRate = (double)(scores.Count - stat.FailCount) / scores.Count;
            double variance = scores.Sum(s => (s.Value - rawAverage) * (s.Value - rawAverage)) / scores.Count;
            stat.StdDev = Math.Round(Math.Sqrt(variance), 2);
            return stat;
        }

        public List<ClassStat> GetAllClassStats()
        {
            return _db.Students
                .Select(s => s.ClassName)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(x => x, StringComparer.Ordinal)
                .Select(c => GetClassStat(c))
                .ToList();
        }

        public List<ClassStat> GetClassRanking()
        {
            return GetAllClassStats()
                .OrderByDescending(c => c.Average)
                .ThenBy(c => c.ClassName, StringComparer.Ordinal)
                .ToList();
        }

        public OverviewStat GetOverview()
        {
            OverviewStat ov = new OverviewStat();
            ov.StudentCount = _db.Students.Count;
            ov.CourseCount = _db.Courses.Count;
            ov.ScoreCount = _db.Scores.Count;
            ov.MaxStudentName = string.Empty;
            ov.MaxCourseName = string.Empty;
            if (_db.Scores.Count == 0)
                return ov;

            double rawAverage = _db.Scores.Average(s => s.Value);
            ov.Average = Math.Round(rawAverage, 2);
            ov.MaxScore = _db.Scores.Max(s => s.Value);
            ov.MinScore = _db.Scores.Min(s => s.Value);
            int passCount = _db.Scores.Count(s => s.IsPass);
            ov.PassRate = (double)passCount / _db.Scores.Count;
            ov.FailCount = _db.Scores.Count - passCount;
            double variance = _db.Scores.Sum(s => (s.Value - rawAverage) * (s.Value - rawAverage)) / _db.Scores.Count;
            ov.StdDev = Math.Round(Math.Sqrt(variance), 2);

            Score top = _db.Scores
                .OrderByDescending(s => s.Value)
                .ThenBy(s => s.StudentId, StringComparer.Ordinal)
                .ThenBy(s => s.CourseCode, StringComparer.Ordinal)
                .FirstOrDefault();
            if (top != null)
            {
                Student stu = _db.FindStudent(top.StudentId);
                Course course = _db.FindCourse(top.CourseCode);
                ov.MaxStudentName = stu != null ? stu.Name : string.Empty;
                ov.MaxCourseName = course != null ? course.Name : string.Empty;
            }
            return ov;
        }

        /// <summary>排行榜：按平均分降序、并列名次、次排序学号升序；R5 未考者不参与排名。</summary>
        public List<StudentStat> GetStudentRanking(string className)
        {
            List<Student> students;
            if (string.IsNullOrWhiteSpace(className))
            {
                students = _db.Students.ToList();
            }
            else
            {
                students = _db.Students
                    .Where(s => string.Equals(s.ClassName, className, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            List<StudentStat> list = new List<StudentStat>();
            foreach (Student s in students)
            {
                StudentStat stat = GetStudentStat(s.Id);
                if (stat != null && stat.CourseCount > 0)
                    list.Add(stat);
            }

            list = list
                .OrderByDescending(x => x.Average)
                .ThenBy(x => x.StudentId, StringComparer.Ordinal)
                .ToList();

            int rank = 0;
            double lastAverage = double.NaN;
            for (int i = 0; i < list.Count; i++)
            {
                if (double.IsNaN(lastAverage) || Math.Abs(list[i].Average - lastAverage) > 0.0001)
                {
                    rank = i + 1;
                    lastAverage = list[i].Average;
                }
                list[i].Rank = rank;
            }
            return list;
        }

        /// <summary>成绩分布 5 段：键名与 11.25 输出对齐。</summary>
        public List<KeyValuePair<string, int>> GetDistribution()
        {
            Dictionary<GradeLevel, int> counts = CountByLevel(_db.Scores);
            List<KeyValuePair<string, int>> dist = new List<KeyValuePair<string, int>>();
            dist.Add(new KeyValuePair<string, int>("90-100 优秀", counts[GradeLevel.优秀]));
            dist.Add(new KeyValuePair<string, int>("80-89  良好", counts[GradeLevel.良好]));
            dist.Add(new KeyValuePair<string, int>("70-79  中等", counts[GradeLevel.中等]));
            dist.Add(new KeyValuePair<string, int>("60-69  及格", counts[GradeLevel.及格]));
            dist.Add(new KeyValuePair<string, int>("0-59   不及格", counts[GradeLevel.不及格]));
            return dist;
        }

        private static Dictionary<GradeLevel, int> EmptyLevelCount()
        {
            Dictionary<GradeLevel, int> dict = new Dictionary<GradeLevel, int>();
            dict[GradeLevel.优秀] = 0;
            dict[GradeLevel.良好] = 0;
            dict[GradeLevel.中等] = 0;
            dict[GradeLevel.及格] = 0;
            dict[GradeLevel.不及格] = 0;
            return dict;
        }

        private static Dictionary<GradeLevel, int> CountByLevel(List<Score> scores)
        {
            Dictionary<GradeLevel, int> dict = EmptyLevelCount();
            foreach (Score s in scores)
                dict[s.Level] = dict[s.Level] + 1;
            return dict;
        }
    }
}
