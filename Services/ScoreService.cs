using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using StudentScoreSystem.Data;
using StudentScoreSystem.Models;

namespace StudentScoreSystem.Services
{
    /// <summary>成绩业务：四道校验、同生同课唯一、条件查询、不及格名单、保存失败回滚（文档 7.3/7.4/9.5）。</summary>
    public class ScoreService
    {
        private readonly DataContext _db;

        public string LastMessage { get; private set; }

        public ScoreService(DataContext db)
        {
            _db = db;
            LastMessage = string.Empty;
        }

        public bool Add(Score score)
        {
            if (score == null)
                return SetResult(false, "成绩对象为空");
            if (double.IsNaN(score.Value) || double.IsInfinity(score.Value)
                || score.Value < Score.MinValue || score.Value > Score.MaxValue)
                return SetResult(false, "分数必须在 0 ~ 100 之间");

            Student student = _db.FindStudent(score.StudentId);
            if (student == null)
                return SetResult(false, string.Format("学号 {0} 不存在，请先添加该学生", score.StudentId));

            Course course = _db.FindCourse(score.CourseCode);
            if (course == null)
                return SetResult(false, string.Format("课程号 {0} 不存在，请先添加该课程", score.CourseCode));

            if (FindScore(score.StudentId, score.CourseCode) != null)
                return SetResult(false, string.Format("学号 {0} 的课程 {1} 已有成绩，请用「修改」而不是「录入」", score.StudentId, score.CourseCode));

            _db.Scores.Add(score);
            if (!_db.Save())
            {
                _db.Scores.Remove(score);
                return SetResult(false, "保存失败：" + _db.LastError);
            }

            return SetResult(true, string.Format("已录入 {0} 的 {1} 成绩 {2} 分",
                student.Name, course.Name, score.Value.ToString("0.##", CultureInfo.InvariantCulture)));
        }

        public bool Update(string studentId, string courseCode, double newValue, DateTime newDate)
        {
            Score score = FindScore(studentId, courseCode);
            if (score == null)
                return SetResult(false, string.Format("学号 {0} 的课程 {1} 没有成绩记录", studentId, courseCode));
            if (double.IsNaN(newValue) || double.IsInfinity(newValue)
                || newValue < Score.MinValue || newValue > Score.MaxValue)
                return SetResult(false, "分数必须在 0 ~ 100 之间");

            double oldValue = score.Value;
            DateTime oldDate = score.ExamDate;
            score.Value = newValue;
            score.ExamDate = newDate;

            if (!_db.Save())
            {
                score.Value = oldValue;
                score.ExamDate = oldDate;
                return SetResult(false, "保存失败：" + _db.LastError);
            }

            return SetResult(true, string.Format("学号 {0} 的课程 {1} 成绩已改为 {2} 分（原 {3} 分）",
                studentId, courseCode,
                newValue.ToString("0.##", CultureInfo.InvariantCulture),
                oldValue.ToString("0.##", CultureInfo.InvariantCulture)));
        }

        public bool Delete(string studentId, string courseCode)
        {
            Score score = FindScore(studentId, courseCode);
            if (score == null)
                return SetResult(false, string.Format("学号 {0} 的课程 {1} 没有成绩记录", studentId, courseCode));

            _db.Scores.Remove(score);
            if (!_db.Save())
            {
                _db.Scores.Add(score);
                return SetResult(false, "保存失败：" + _db.LastError);
            }

            return SetResult(true, string.Format("已删除学号 {0} 课程 {1} 的成绩", studentId, courseCode));
        }

        public List<Score> GetAll()
        {
            return _db.Scores
                .OrderBy(s => s.StudentId, StringComparer.Ordinal)
                .ThenBy(s => s.CourseCode, StringComparer.Ordinal)
                .ToList();
        }

        public List<Score> GetByStudent(string studentId)
        {
            return _db.Scores
                .Where(s => string.Equals(s.StudentId, studentId, StringComparison.OrdinalIgnoreCase))
                .OrderBy(s => s.CourseCode, StringComparer.Ordinal)
                .ToList();
        }

        public List<Score> GetByCourse(string courseCode)
        {
            return _db.Scores
                .Where(s => string.Equals(s.CourseCode, courseCode, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(s => s.Value)
                .ThenBy(s => s.StudentId, StringComparer.Ordinal)
                .ToList();
        }

        /// <summary>条件查询：学生关键字（学号/姓名）、课程号、分数区间，任意组合。</summary>
        public List<Score> Query(string studentKeyword, string courseCode, double minValue, double maxValue)
        {
            IEnumerable<Score> q = _db.Scores;

            if (!string.IsNullOrWhiteSpace(studentKeyword))
            {
                string kw = studentKeyword.Trim();
                HashSet<string> ids = new HashSet<string>(
                    _db.Students
                       .Where(s => s.Id.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0
                                || s.Name.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0)
                       .Select(s => s.Id),
                    StringComparer.OrdinalIgnoreCase);
                q = q.Where(s => ids.Contains(s.StudentId));
            }

            if (!string.IsNullOrWhiteSpace(courseCode))
            {
                string code = courseCode.Trim();
                q = q.Where(s => string.Equals(s.CourseCode, code, StringComparison.OrdinalIgnoreCase));
            }

            q = q.Where(s => s.Value >= minValue && s.Value <= maxValue);

            return q.OrderBy(s => s.StudentId, StringComparer.Ordinal)
                    .ThenBy(s => s.CourseCode, StringComparer.Ordinal)
                    .ToList();
        }

        public List<Score> GetFailing()
        {
            return _db.Scores
                .Where(s => !s.IsPass)
                .OrderBy(s => s.StudentId, StringComparer.Ordinal)
                .ThenBy(s => s.CourseCode, StringComparer.Ordinal)
                .ToList();
        }

        private Score FindScore(string studentId, string courseCode)
        {
            foreach (Score s in _db.Scores)
            {
                if (string.Equals(s.StudentId, studentId, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(s.CourseCode, courseCode, StringComparison.OrdinalIgnoreCase))
                    return s;
            }
            return null;
        }

        private bool SetResult(bool result, string message)
        {
            LastMessage = message ?? string.Empty;
            return result;
        }
    }
}
