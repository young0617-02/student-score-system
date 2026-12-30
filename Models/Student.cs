using System;

namespace StudentScoreSystem.Models
{
    /// <summary>学生实体：在属性 setter 中守住字段不变量（文档 4.3）。</summary>
    public class Student
    {
        private string _id;
        private string _name;
        private Gender _gender;
        private int _age;
        private string _className;
        private int _enrollYear;

        public Student()
        {
        }

        public Student(string id, string name, Gender gender, int age, string className, int enrollYear)
        {
            Id = id;
            Name = name;
            Gender = gender;
            Age = age;
            ClassName = className;
            EnrollYear = enrollYear;
        }

        /// <summary>学号：R8 已裁决为 8 位数字；是否允许前导 0 待确认，当前按数字字符接受。</summary>
        public string Id
        {
            get { return _id; }
            set { _id = NormalizeId(value); }
        }

        /// <summary>姓名：20 按字符数（string.Length）校验；文档未说明字符数还是显示宽度，此处为待确认实现。</summary>
        public string Name
        {
            get { return _name; }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("姓名不能为空");
                string trimmed = value.Trim();
                if (trimmed.Length > 20)
                    throw new ArgumentException("姓名不能超过 20 个字符");
                _name = trimmed;
            }
        }

        public Gender Gender
        {
            get { return _gender; }
            set
            {
                if (value != StudentScoreSystem.Models.Gender.男 && value != StudentScoreSystem.Models.Gender.女)
                    throw new ArgumentException("性别只能是男或女");
                _gender = value;
            }
        }

        /// <summary>年龄：R10 已裁决 1 ~ 120 写入字段校验。</summary>
        public int Age
        {
            get { return _age; }
            set
            {
                if (value < 1 || value > 120)
                    throw new ArgumentException("年龄必须在 1 ~ 120 之间");
                _age = value;
            }
        }

        /// <summary>班级：长度/规范化文档未定义，当前仅校验非空并去首尾空格，此处为待确认实现。</summary>
        public string ClassName
        {
            get { return _className; }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("班级不能为空");
                _className = value.Trim();
            }
        }

        /// <summary>入学年份：R10 已裁决 1900 ~ 当前年份 + 1。</summary>
        public int EnrollYear
        {
            get { return _enrollYear; }
            set
            {
                int max = DateTime.Now.Year + 1;
                if (value < 1900 || value > max)
                    throw new ArgumentException(string.Format("入学年份必须在 1900 ~ {0} 之间", max));
                _enrollYear = value;
            }
        }

        public Student Clone()
        {
            return new Student(Id, Name, Gender, Age, ClassName, EnrollYear);
        }

        public override string ToString()
        {
            return string.Format("{0} {1} {2} {3}岁 {4} {5}级", Id, Name, Gender, Age, ClassName, EnrollYear);
        }

        /// <summary>学号规范化：去首尾空格、校验 8 位数字（R8）。</summary>
        internal static string NormalizeId(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("学号不能为空");
            string trimmed = value.Trim();
            if (trimmed.Length != 8)
                throw new ArgumentException("学号必须是 8 位数字");
            for (int i = 0; i < trimmed.Length; i++)
            {
                if (trimmed[i] < '0' || trimmed[i] > '9')
                    throw new ArgumentException("学号必须是 8 位数字");
            }
            return trimmed;
        }
    }
}
