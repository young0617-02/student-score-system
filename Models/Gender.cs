namespace StudentScoreSystem.Models
{
    /// <summary>性别：与文件存储约定对齐，1 = 男，2 = 女。</summary>
    public enum Gender
    {
        男 = 1,
        女 = 2
    }

    /// <summary>成绩等级：数值递增表示成绩由低到高，便于使用 &gt;= 比较。</summary>
    public enum GradeLevel
    {
        不及格 = 1,
        及格 = 2,
        中等 = 3,
        良好 = 4,
        优秀 = 5
    }
}
