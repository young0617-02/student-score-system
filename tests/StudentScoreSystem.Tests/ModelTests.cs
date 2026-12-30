using System;
using StudentScoreSystem.Models;

namespace StudentScoreSystem.Tests
{
    /// <summary>P1 阶段用例：枚举、Student、Course、Score 的不变量与计算属性。</summary>
    internal static class ModelTests
    {
        public static void Run()
        {
            Console.WriteLine("== P1 Models ==");

            TestRunner.Case("枚举数值：Gender 男=1 女=2", delegate
            {
                TestRunner.Equal(1, (int)Gender.男, "Gender.男");
                TestRunner.Equal(2, (int)Gender.女, "Gender.女");
            });

            TestRunner.Case("枚举数值：GradeLevel 1~5 且可比较", delegate
            {
                TestRunner.Equal(1, (int)GradeLevel.不及格, "不及格");
                TestRunner.Equal(2, (int)GradeLevel.及格, "及格");
                TestRunner.Equal(3, (int)GradeLevel.中等, "中等");
                TestRunner.Equal(4, (int)GradeLevel.良好, "良好");
                TestRunner.Equal(5, (int)GradeLevel.优秀, "优秀");
                TestRunner.True(GradeLevel.优秀 >= GradeLevel.及格, "优秀应 >= 及格");
                TestRunner.True(GradeLevel.不及格 < GradeLevel.及格, "不及格应 < 及格");
            });

            TestRunner.Case("Student 正常构造与 ToString", delegate
            {
                Student s = new Student("20230001", "张三", Gender.男, 19, "计科2301", 2023);
                TestRunner.Equal("20230001", s.Id, "Id");
                TestRunner.Equal("张三", s.Name, "Name");
                TestRunner.Equal(Gender.男, s.Gender, "Gender");
                TestRunner.Equal(19, s.Age, "Age");
                TestRunner.Equal("计科2301", s.ClassName, "ClassName");
                TestRunner.Equal(2023, s.EnrollYear, "EnrollYear");
                TestRunner.Equal("20230001 张三 男 19岁 计科2301 2023级", s.ToString(), "ToString");
            });

            TestRunner.Case("Student 学号：空、长度、非数字均拒绝（R8）", delegate
            {
                TestRunner.Throws<ArgumentException>(delegate { new Student().Id = "   "; }, "学号不能为空");
                TestRunner.Throws<ArgumentException>(delegate { new Student().Id = "123"; }, "8 位数字");
                TestRunner.Throws<ArgumentException>(delegate { new Student().Id = "2023000A"; }, "8 位数字");
                TestRunner.Throws<ArgumentException>(delegate { new Student().Id = "202300011"; }, "8 位数字");
            });

            TestRunner.Case("Student 学号：去首尾空格后接受 8 位数字", delegate
            {
                Student s = new Student();
                s.Id = " 20230001 ";
                TestRunner.Equal("20230001", s.Id, "Id 去空格");
            });

            TestRunner.Case("Student 姓名：空与超长拒绝，20 字边界接受", delegate
            {
                TestRunner.Throws<ArgumentException>(delegate { new Student().Name = "  "; }, "姓名不能为空");
                TestRunner.Throws<ArgumentException>(delegate { new Student().Name = new string('张', 21); }, "20");
                Student s = new Student();
                s.Name = new string('张', 20);
                TestRunner.Equal(20, s.Name.Length, "20 字姓名");
            });

            TestRunner.Case("Student 性别：只接受男/女", delegate
            {
                Student s = new Student();
                s.Gender = Gender.女;
                TestRunner.Equal(Gender.女, s.Gender, "Gender");
                TestRunner.Throws<ArgumentException>(delegate { new Student().Gender = (Gender)3; }, "性别");
            });

            TestRunner.Case("Student 年龄：1~120 边界（R10）", delegate
            {
                Student s = new Student();
                s.Age = 1;
                s.Age = 120;
                TestRunner.Throws<ArgumentException>(delegate { new Student().Age = 0; }, "1 ~ 120");
                TestRunner.Throws<ArgumentException>(delegate { new Student().Age = 121; }, "1 ~ 120");
            });

            TestRunner.Case("Student 班级：空拒绝，去首尾空格", delegate
            {
                TestRunner.Throws<ArgumentException>(delegate { new Student().ClassName = " "; }, "班级不能为空");
                Student s = new Student();
                s.ClassName = " 计科2301 ";
                TestRunner.Equal("计科2301", s.ClassName, "ClassName");
            });

            TestRunner.Case("Student 入学年份：1900 ~ 当前年+1（R10）", delegate
            {
                int max = DateTime.Now.Year + 1;
                Student s = new Student();
                s.EnrollYear = 1900;
                s.EnrollYear = max;
                TestRunner.Throws<ArgumentException>(delegate { new Student().EnrollYear = 1899; }, "1900");
                TestRunner.Throws<ArgumentException>(delegate { new Student().EnrollYear = max + 1; }, "1900");
            });

            TestRunner.Case("Student Clone 为独立副本", delegate
            {
                Student s = new Student("20230001", "张三", Gender.男, 19, "计科2301", 2023);
                Student c = s.Clone();
                TestRunner.Equal(s.ToString(), c.ToString(), "Clone 内容");
                c.Age = 20;
                TestRunner.Equal(19, s.Age, "原对象不受影响");
            });

            TestRunner.Case("Course 正常构造与 ToString", delegate
            {
                Course c1 = new Course("C001", "程序设计基础", 4, true);
                TestRunner.Equal("C001", c1.Code, "Code");
                TestRunner.Equal("程序设计基础", c1.Name, "Name");
                TestRunner.Near(4, c1.Credit, 0.0001, "Credit");
                TestRunner.True(c1.IsRequired, "IsRequired");
                TestRunner.Equal("C001 程序设计基础 4学分 必修", c1.ToString(), "ToString 必修");

                Course c2 = new Course("C005", "人工智能导论", 2, false);
                TestRunner.Equal("C005 人工智能导论 2学分 选修", c2.ToString(), "ToString 选修");
            });

            TestRunner.Case("Course 课程号：空、格式、C000 拒绝，小写归一化（R9）", delegate
            {
                TestRunner.Throws<ArgumentException>(delegate { new Course().Code = " "; }, "课程号不能为空");
                TestRunner.Throws<ArgumentException>(delegate { new Course().Code = "C01"; }, "C + 3 位数字");
                TestRunner.Throws<ArgumentException>(delegate { new Course().Code = "D001"; }, "C + 3 位数字");
                TestRunner.Throws<ArgumentException>(delegate { new Course().Code = "C00A"; }, "C + 3 位数字");
                TestRunner.Throws<ArgumentException>(delegate { new Course().Code = "C000"; }, "C001 ~ C999");

                Course c = new Course();
                c.Code = " c006 ";
                TestRunner.Equal("C006", c.Code, "小写与空格归一化");
            });

            TestRunner.Case("Course 名称：空拒绝，去首尾空格", delegate
            {
                TestRunner.Throws<ArgumentException>(delegate { new Course().Name = "  "; }, "课程名称不能为空");
                Course c = new Course();
                c.Name = " 数据结构 ";
                TestRunner.Equal("数据结构", c.Name, "Name");
            });

            TestRunner.Case("Course 学分：0.5~10 边界（含小数）", delegate
            {
                Course c = new Course();
                c.Credit = 0.5;
                c.Credit = 10;
                c.Credit = 3.5;
                TestRunner.Near(3.5, c.Credit, 0.0001, "3.5 学分");
                TestRunner.Throws<ArgumentException>(delegate { new Course().Credit = 0.49; }, "0.5 ~ 10");
                TestRunner.Throws<ArgumentException>(delegate { new Course().Credit = 10.01; }, "0.5 ~ 10");
                TestRunner.Throws<ArgumentException>(delegate { new Course().Credit = double.NaN; }, "0.5 ~ 10");
            });

            TestRunner.Case("Score 正常构造与属性", delegate
            {
                DateTime d = new DateTime(2024, 1, 10);
                Score s = new Score("20230001", "C001", 92, d);
                TestRunner.Equal("20230001", s.StudentId, "StudentId");
                TestRunner.Equal("C001", s.CourseCode, "CourseCode");
                TestRunner.Near(92, s.Value, 0.0001, "Value");
                TestRunner.Equal(d, s.ExamDate, "ExamDate");
                TestRunner.Equal("20230001", s.StudentId, "StudentId 再次读取");
            });

            TestRunner.Case("Score 学号/课程号校验与归一化", delegate
            {
                DateTime d = new DateTime(2024, 1, 10);
                TestRunner.Throws<ArgumentException>(delegate { new Score("2023000A", "C001", 80, d); }, "8 位数字");
                TestRunner.Throws<ArgumentException>(delegate { new Score("20230001", "D001", 80, d); }, "C + 3 位数字");
                Score s = new Score(" 20230001 ", " c001 ", 80, d);
                TestRunner.Equal("20230001", s.StudentId, "StudentId");
                TestRunner.Equal("C001", s.CourseCode, "CourseCode");
            });

            TestRunner.Case("Score 分数范围：0~100（模型层）", delegate
            {
                DateTime d = new DateTime(2024, 1, 10);
                Score s = new Score("20230001", "C001", 0, d);
                s.Value = 100;
                TestRunner.Near(100, s.Value, 0.0001, "100 分");
                TestRunner.Throws<ArgumentException>(delegate { new Score("20230001", "C001", -0.01, d); }, "0 ~ 100");
                TestRunner.Throws<ArgumentException>(delegate { new Score("20230001", "C001", 100.01, d); }, "0 ~ 100");
                TestRunner.Throws<ArgumentException>(delegate { new Score("20230001", "C001", double.NaN, d); }, "0 ~ 100");
            });

            TestRunner.Case("Score 等级：90/80/70/60 边界", delegate
            {
                DateTime d = new DateTime(2024, 1, 10);
                TestRunner.Equal(GradeLevel.优秀, MakeScore(100, d).Level, "100");
                TestRunner.Equal(GradeLevel.优秀, MakeScore(90, d).Level, "90");
                TestRunner.Equal(GradeLevel.良好, MakeScore(89.99, d).Level, "89.99");
                TestRunner.Equal(GradeLevel.良好, MakeScore(80, d).Level, "80");
                TestRunner.Equal(GradeLevel.中等, MakeScore(79.99, d).Level, "79.99");
                TestRunner.Equal(GradeLevel.中等, MakeScore(70, d).Level, "70");
                TestRunner.Equal(GradeLevel.及格, MakeScore(69.99, d).Level, "69.99");
                TestRunner.Equal(GradeLevel.及格, MakeScore(60, d).Level, "60");
                TestRunner.Equal(GradeLevel.不及格, MakeScore(59.99, d).Level, "59.99");
                TestRunner.Equal(GradeLevel.不及格, MakeScore(0, d).Level, "0");
            });

            TestRunner.Case("Score 是否及格：60 分边界（R2 常量）", delegate
            {
                DateTime d = new DateTime(2024, 1, 10);
                TestRunner.Near(60.0, Score.PassLine, 0.0001, "PassLine");
                TestRunner.True(MakeScore(60, d).IsPass, "60 应及格");
                TestRunner.True(MakeScore(100, d).IsPass, "100 应及格");
                TestRunner.True(!MakeScore(59.99, d).IsPass, "59.99 应不及格");
                TestRunner.True(!MakeScore(0, d).IsPass, "0 应不及格");
            });

            TestRunner.Case("Score 绩点：按反推公式 (分数-50)/10，不及格记 0", delegate
            {
                DateTime d = new DateTime(2024, 1, 10);
                TestRunner.Near(5.0, MakeScore(100, d).GradePoint, 0.0001, "100");
                TestRunner.Near(4.2, MakeScore(92, d).GradePoint, 0.0001, "92");
                TestRunner.Near(3.8, MakeScore(88, d).GradePoint, 0.0001, "88");
                TestRunner.Near(2.6, MakeScore(76, d).GradePoint, 0.0001, "76");
                TestRunner.Near(4.5, MakeScore(95, d).GradePoint, 0.0001, "95");
                TestRunner.Near(3.4, MakeScore(84, d).GradePoint, 0.0001, "84");
                TestRunner.Near(1.0, MakeScore(60, d).GradePoint, 0.0001, "60");
                TestRunner.Near(0.0, MakeScore(59.99, d).GradePoint, 0.0001, "59.99");
                TestRunner.Near(0.0, MakeScore(0, d).GradePoint, 0.0001, "0");
            });
        }

        private static Score MakeScore(double value, DateTime date)
        {
            return new Score("20230001", "C001", value, date);
        }
    }
}
