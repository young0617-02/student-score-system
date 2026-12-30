using System;
using System.Collections.Generic;
using System.Linq;
using StudentScoreSystem.Data;
using StudentScoreSystem.Models;

namespace StudentScoreSystem.Services
{
    /// <summary>学生业务：唯一性、改学号同步成绩外键、级联删成绩、保存失败回滚（文档 7.2）。</summary>
    public class StudentService
    {
        private readonly DataContext _db;

        public string LastMessage { get; private set; }

        public StudentService(DataContext db)
        {
            _db = db;
            LastMessage = string.Empty;
        }

        public bool Add(Student student)
        {
            if (student == null)
                return SetResult(false, "学生对象为空");
            if (_db.FindStudent(student.Id) != null)
                return SetResult(false, string.Format("学号 {0} 已存在", student.Id));

            _db.Students.Add(student);
            if (!_db.Save())
            {
                _db.Students.Remove(student);
                return SetResult(false, "保存失败：" + _db.LastError);
            }
            return SetResult(true, "已添加学生 " + student.Name);
        }

        public bool Update(string id, Student newValues)
        {
            Student old = _db.FindStudent(id);
            if (old == null)
                return SetResult(false, string.Format("学号 {0} 不存在", id));
            if (newValues == null)
                return SetResult(false, "新的学生信息为空");

            bool idChanged = !string.Equals(old.Id, newValues.Id, StringComparison.OrdinalIgnoreCase);
            if (idChanged && _db.FindStudent(newValues.Id) != null)
                return SetResult(false, string.Format("学号 {0} 已被占用", newValues.Id));

            string oldId = old.Id;
            string oldName = old.Name;
            Gender oldGender = old.Gender;
            int oldAge = old.Age;
            string oldClassName = old.ClassName;
            int oldEnrollYear = old.EnrollYear;

            old.Id = newValues.Id;
            old.Name = newValues.Name;
            old.Gender = newValues.Gender;
            old.Age = newValues.Age;
            old.ClassName = newValues.ClassName;
            old.EnrollYear = newValues.EnrollYear;

            if (idChanged)
            {
                foreach (Score sc in _db.Scores)
                {
                    if (string.Equals(sc.StudentId, oldId, StringComparison.OrdinalIgnoreCase))
                        sc.StudentId = old.Id;
                }
            }

            if (!_db.Save())
            {
                old.Id = oldId;
                old.Name = oldName;
                old.Gender = oldGender;
                old.Age = oldAge;
                old.ClassName = oldClassName;
                old.EnrollYear = oldEnrollYear;

                if (idChanged)
                {
                    foreach (Score sc in _db.Scores)
                    {
                        if (string.Equals(sc.StudentId, old.Id, StringComparison.OrdinalIgnoreCase))
                            sc.StudentId = oldId;
                    }
                }
                return SetResult(false, "保存失败：" + _db.LastError);
            }

            if (idChanged)
                return SetResult(true, string.Format("已更新学生 {0}（学号同步改为 {1}，成绩已同步）", old.Name, old.Id));
            return SetResult(true, "已更新学生 " + old.Name);
        }

        public bool Delete(string id)
        {
            Student target = _db.FindStudent(id);
            if (target == null)
                return SetResult(false, string.Format("学号 {0} 不存在", id));

            List<Score> relatedScores = _db.Scores
                .Where(s => string.Equals(s.StudentId, target.Id, StringComparison.OrdinalIgnoreCase))
                .ToList();

            _db.Students.Remove(target);
            _db.Scores.RemoveAll(s => string.Equals(s.StudentId, target.Id, StringComparison.OrdinalIgnoreCase));

            if (!_db.Save())
            {
                _db.Students.Add(target);
                _db.Scores.AddRange(relatedScores);
                return SetResult(false, "保存失败：" + _db.LastError);
            }

            return SetResult(true, string.Format("已删除学生 {0}，同时删除 {1} 条成绩", target.Name, relatedScores.Count));
        }

        public List<Student> GetAll()
        {
            return _db.Students.OrderBy(s => s.Id, StringComparer.Ordinal).ToList();
        }

        /// <summary>排序键：id / name / class / age（大在前）/ enroll（默认 id）。</summary>
        public List<Student> GetAll(string sortBy)
        {
            string key = (sortBy ?? string.Empty).Trim().ToLowerInvariant();
            IEnumerable<Student> q = _db.Students;
            switch (key)
            {
                case "name":
                    q = q.OrderBy(s => s.Name, StringComparer.Ordinal).ThenBy(s => s.Id, StringComparer.Ordinal);
                    break;
                case "class":
                    q = q.OrderBy(s => s.ClassName, StringComparer.Ordinal).ThenBy(s => s.Id, StringComparer.Ordinal);
                    break;
                case "age":
                    q = q.OrderByDescending(s => s.Age).ThenBy(s => s.Id, StringComparer.Ordinal);
                    break;
                case "enroll":
                    q = q.OrderBy(s => s.EnrollYear).ThenBy(s => s.Id, StringComparer.Ordinal);
                    break;
                default:
                    q = q.OrderBy(s => s.Id, StringComparer.Ordinal);
                    break;
            }
            return q.ToList();
        }

        /// <summary>按学号/姓名/班级模糊匹配；空关键字返回空列表。</summary>
        public List<Student> Search(string keyword)
        {
            if (string.IsNullOrWhiteSpace(keyword))
                return new List<Student>();
            string kw = keyword.Trim();
            return _db.Students
                .Where(s => s.Id.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0
                         || s.Name.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0
                         || s.ClassName.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderBy(s => s.Id, StringComparer.Ordinal)
                .ToList();
        }

        /// <summary>全部班级名去重并按 Ordinal 排序（供添加学生时提示已有班级）。</summary>
        public List<string> GetAllClassNames()
        {
            return _db.Students
                .Select(s => s.ClassName)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(x => x, StringComparer.Ordinal)
                .ToList();
        }

        private bool SetResult(bool result, string message)
        {
            LastMessage = message ?? string.Empty;
            return result;
        }
    }
}
