using System;
using System.Collections.Generic;
using System.Linq;
using StudentScoreSystem.Data;
using StudentScoreSystem.Models;

namespace StudentScoreSystem.Services
{
    /// <summary>课程业务：唯一性、学分范围、改课程号同步成绩外键、级联删成绩、保存失败回滚（文档 7.2）。</summary>
    public class CourseService
    {
        private readonly DataContext _db;

        public string LastMessage { get; private set; }

        public CourseService(DataContext db)
        {
            _db = db;
            LastMessage = string.Empty;
        }

        public bool Add(Course course)
        {
            if (course == null)
                return SetResult(false, "课程对象为空");
            // 防御性校验：模型 setter 已先拦截，此处按文档 12.4 保留服务层检查。
            if (double.IsNaN(course.Credit) || double.IsInfinity(course.Credit)
                || course.Credit < Course.MinCredit || course.Credit > Course.MaxCredit)
                return SetResult(false, "学分必须在 0.5 ~ 10 之间");
            if (_db.FindCourse(course.Code) != null)
                return SetResult(false, string.Format("课程号 {0} 已存在", course.Code));

            _db.Courses.Add(course);
            if (!_db.Save())
            {
                _db.Courses.Remove(course);
                return SetResult(false, "保存失败：" + _db.LastError);
            }
            return SetResult(true, "已添加课程 " + course.Name);
        }

        public bool Update(string code, Course newValues)
        {
            Course old = _db.FindCourse(code);
            if (old == null)
                return SetResult(false, string.Format("课程号 {0} 不存在", code));
            if (newValues == null)
                return SetResult(false, "新的课程信息为空");
            if (double.IsNaN(newValues.Credit) || double.IsInfinity(newValues.Credit)
                || newValues.Credit < Course.MinCredit || newValues.Credit > Course.MaxCredit)
                return SetResult(false, "学分必须在 0.5 ~ 10 之间");

            bool codeChanged = !string.Equals(old.Code, newValues.Code, StringComparison.OrdinalIgnoreCase);
            if (codeChanged && _db.FindCourse(newValues.Code) != null)
                return SetResult(false, string.Format("课程号 {0} 已被占用", newValues.Code));

            string oldCode = old.Code;
            string oldName = old.Name;
            double oldCredit = old.Credit;
            bool oldRequired = old.IsRequired;

            old.Code = newValues.Code;
            old.Name = newValues.Name;
            old.Credit = newValues.Credit;
            old.IsRequired = newValues.IsRequired;

            if (codeChanged)
            {
                foreach (Score sc in _db.Scores)
                {
                    if (string.Equals(sc.CourseCode, oldCode, StringComparison.OrdinalIgnoreCase))
                        sc.CourseCode = old.Code;
                }
            }

            if (!_db.Save())
            {
                old.Code = oldCode;
                old.Name = oldName;
                old.Credit = oldCredit;
                old.IsRequired = oldRequired;

                if (codeChanged)
                {
                    foreach (Score sc in _db.Scores)
                    {
                        if (string.Equals(sc.CourseCode, old.Code, StringComparison.OrdinalIgnoreCase))
                            sc.CourseCode = oldCode;
                    }
                }
                return SetResult(false, "保存失败：" + _db.LastError);
            }

            if (codeChanged)
                return SetResult(true, string.Format("已更新课程 {0}（课程号同步改为 {1}，成绩已同步）", old.Name, old.Code));
            return SetResult(true, "已更新课程 " + old.Name);
        }

        public bool Delete(string code)
        {
            Course target = _db.FindCourse(code);
            if (target == null)
                return SetResult(false, string.Format("课程号 {0} 不存在", code));

            List<Score> relatedScores = _db.Scores
                .Where(s => string.Equals(s.CourseCode, target.Code, StringComparison.OrdinalIgnoreCase))
                .ToList();

            _db.Courses.Remove(target);
            _db.Scores.RemoveAll(s => string.Equals(s.CourseCode, target.Code, StringComparison.OrdinalIgnoreCase));

            if (!_db.Save())
            {
                _db.Courses.Add(target);
                _db.Scores.AddRange(relatedScores);
                return SetResult(false, "保存失败：" + _db.LastError);
            }

            return SetResult(true, string.Format("已删除课程 {0}，同时删除 {1} 条相关成绩", target.Name, relatedScores.Count));
        }

        public List<Course> GetAll()
        {
            return _db.Courses.OrderBy(c => c.Code, StringComparer.Ordinal).ToList();
        }

        /// <summary>排序键：code / name / credit（高在前）/ required（必修优先），默认 code。</summary>
        public List<Course> GetAll(string sortBy)
        {
            string key = (sortBy ?? string.Empty).Trim().ToLowerInvariant();
            IEnumerable<Course> q = _db.Courses;
            switch (key)
            {
                case "name":
                    q = q.OrderBy(c => c.Name, StringComparer.Ordinal).ThenBy(c => c.Code, StringComparer.Ordinal);
                    break;
                case "credit":
                    q = q.OrderByDescending(c => c.Credit).ThenBy(c => c.Code, StringComparer.Ordinal);
                    break;
                case "required":
                    q = q.OrderByDescending(c => c.IsRequired).ThenBy(c => c.Code, StringComparer.Ordinal);
                    break;
                default:
                    q = q.OrderBy(c => c.Code, StringComparer.Ordinal);
                    break;
            }
            return q.ToList();
        }

        public List<Course> Search(string keyword)
        {
            if (string.IsNullOrWhiteSpace(keyword))
                return new List<Course>();
            string kw = keyword.Trim();
            return _db.Courses
                .Where(c => c.Code.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0
                         || c.Name.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderBy(c => c.Code, StringComparer.Ordinal)
                .ToList();
        }

        /// <summary>每门课程的选课人数（成绩条数），键为课程号、大小写不敏感。</summary>
        public Dictionary<string, int> GetScoreCountByCourse()
        {
            return _db.Scores
                .GroupBy(s => s.CourseCode, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.Count(), StringComparer.OrdinalIgnoreCase);
        }

        private bool SetResult(bool result, string message)
        {
            LastMessage = message ?? string.Empty;
            return result;
        }
    }
}
