using System;

namespace StudentScoreSystem.Models
{
    /// <summary>课程实体：学分范围常量集中在类内（文档 12.4 建议）。</summary>
    public class Course
    {
        public const double MinCredit = 0.5;
        public const double MaxCredit = 10.0;

        private string _code;
        private string _name;
        private double _credit;

        public Course()
        {
        }

        public Course(string code, string name, double credit, bool isRequired)
        {
            Code = code;
            Name = name;
            Credit = credit;
            IsRequired = isRequired;
        }

        /// <summary>课程号：R9 暂按 C + 3 位数字（C001~C999）；是否允许 C000/纯数字待确认。</summary>
        public string Code
        {
            get { return _code; }
            set { _code = NormalizeCode(value); }
        }

        /// <summary>课程名称：长度文档未定义，当前仅校验非空并去首尾空格，此处为待确认实现。</summary>
        public string Name
        {
            get { return _name; }
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("课程名称不能为空");
                _name = value.Trim();
            }
        }

        /// <summary>学分：0.5 ~ 10，与文档 2.2 规则及 12.4 提示语一致。</summary>
        public double Credit
        {
            get { return _credit; }
            set
            {
                if (double.IsNaN(value) || double.IsInfinity(value) || value < MinCredit || value > MaxCredit)
                    throw new ArgumentException("学分必须在 0.5 ~ 10 之间");
                _credit = value;
            }
        }

        public bool IsRequired { get; set; }

        public override string ToString()
        {
            return string.Format("{0} {1} {2:0.##}学分 {3}", Code, Name, Credit, IsRequired ? "必修" : "选修");
        }

        /// <summary>课程号规范化：去首尾空格、转大写、校验 C + 3 位数字（R9）。</summary>
        internal static string NormalizeCode(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("课程号不能为空");
            string normalized = value.Trim().ToUpperInvariant();
            if (normalized.Length != 4 || normalized[0] != 'C')
                throw new ArgumentException("课程号必须是 C + 3 位数字（如 C001）");
            for (int i = 1; i < 4; i++)
            {
                if (normalized[i] < '0' || normalized[i] > '9')
                    throw new ArgumentException("课程号必须是 C + 3 位数字（如 C001）");
            }
            if (normalized == "C000")
                throw new ArgumentException("课程号必须在 C001 ~ C999 之间");
            return normalized;
        }
    }

    /// <summary>成绩实体：等级/绩点/是否及格由分数现算，不落盘（文档 4.4）。</summary>
    public class Score
    {
        /// <summary>及格线单一数据源（R2）：IsPass/Level/GradePoint 均引用此常量。</summary>
        public const double PassLine = 60.0;
        public const double MinValue = 0.0;
        public const double MaxValue = 100.0;

        private string _studentId;
        private string _courseCode;
        private double _value;
        private DateTime _examDate;

        public Score()
        {
        }

        public Score(string studentId, string courseCode, double value, DateTime examDate)
        {
            StudentId = studentId;
            CourseCode = courseCode;
            Value = value;
            ExamDate = examDate;
        }

        public string StudentId
        {
            get { return _studentId; }
            set { _studentId = Student.NormalizeId(value); }
        }

        public string CourseCode
        {
            get { return _courseCode; }
            set { _courseCode = Course.NormalizeCode(value); }
        }

        /// <summary>分数：0 ~ 100；模型层守住不变量，服务层仍按文档 7.3 保留防御性校验。</summary>
        public double Value
        {
            get { return _value; }
            set
            {
                if (double.IsNaN(value) || double.IsInfinity(value) || value < MinValue || value > MaxValue)
                    throw new ArgumentException("分数必须在 0 ~ 100 之间");
                _value = value;
            }
        }

        public DateTime ExamDate
        {
            get { return _examDate; }
            set { _examDate = value; }
        }

        public GradeLevel Level
        {
            get
            {
                if (Value >= 90) return GradeLevel.优秀;
                if (Value >= 80) return GradeLevel.良好;
                if (Value >= 70) return GradeLevel.中等;
                if (Value >= PassLine) return GradeLevel.及格;
                return GradeLevel.不及格;
            }
        }

        /// <summary>绩点：文档未写明公式，按输出反推为及格后 (分数 - 50) / 10、不及格记 0（待确认假设）。</summary>
        public double GradePoint
        {
            get
            {
                if (Value < PassLine) return 0;
                return (Value - 50.0) / 10.0;
            }
        }

        public bool IsPass
        {
            get { return Value >= PassLine; }
        }
    }
}
