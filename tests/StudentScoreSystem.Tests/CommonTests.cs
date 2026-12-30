using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using StudentScoreSystem.Common;

namespace StudentScoreSystem.Tests
{
    /// <summary>P2 阶段用例：CsvFile 与 ConsoleHelper。</summary>
    internal static class CommonTests
    {
        public static void Run()
        {
            Console.WriteLine();
            Console.WriteLine("== P2 Common ==");
            RunCsvFileTests();
            RunConsoleHelperTests();
        }

        private static void RunCsvFileTests()
        {
            TestRunner.Case("CsvFile：写出含逗号/引号字段并原样读回", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    string path = Path.Combine(tmp.Path, "quoted.csv");
                    List<string[]> rows = new List<string[]>();
                    rows.Add(new string[] { "20230001", "张,三" });
                    rows.Add(new string[] { "20230002", "李\"四" });
                    CsvFile.Write(path, new string[] { "学号", "姓名" }, rows);

                    string text = File.ReadAllText(path, Encoding.UTF8);
                    TestRunner.True(text.Contains("20230001,\"张,三\""), "逗号字段应加引号");
                    TestRunner.True(text.Contains("20230002,\"李\"\"四\""), "引号应双写");

                    List<string[]> read = CsvFile.Read(path);
                    TestRunner.Equal(3, read.Count, "行数");
                    TestRunner.Equal("学号", read[0][0], "表头");
                    TestRunner.Equal("张,三", read[1][1], "逗号字段读回");
                    TestRunner.Equal("李\"四", read[2][1], "引号字段读回");
                }
            });

            TestRunner.Case("CsvFile：UTF-8 无 BOM 且换行为 CRLF", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    string path = Path.Combine(tmp.Path, "format.csv");
                    CsvFile.Write(path, new string[] { "学号", "姓名" }, new List<string[]> { new string[] { "20230001", "张三" } });
                    byte[] bytes = File.ReadAllBytes(path);
                    TestRunner.True(!(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF), "不应写 BOM");
                    string text = Encoding.UTF8.GetString(bytes);
                    TestRunner.True(text.Contains("\r\n"), "应使用 CRLF");
                    for (int i = 0; i < text.Length; i++)
                    {
                        if (text[i] == '\n')
                            TestRunner.True(i > 0 && text[i - 1] == '\r', "不应出现孤立 LF");
                    }
                }
            });

            TestRunner.Case("CsvFile：读不存在的文件返回空列表", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    List<string[]> rows = CsvFile.Read(Path.Combine(tmp.Path, "none.csv"));
                    TestRunner.Equal(0, rows.Count, "不存在文件");
                }
            });

            TestRunner.Case("CsvFile：读空文件与只有表头的文件", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    string empty = Path.Combine(tmp.Path, "empty.csv");
                    File.WriteAllText(empty, string.Empty, new UTF8Encoding(false));
                    TestRunner.Equal(0, CsvFile.Read(empty).Count, "空文件");

                    string headerOnly = Path.Combine(tmp.Path, "header.csv");
                    File.WriteAllText(headerOnly, "学号,姓名\r\n", new UTF8Encoding(false));
                    List<string[]> rows = CsvFile.Read(headerOnly);
                    TestRunner.Equal(1, rows.Count, "只有表头");
                    TestRunner.Equal("学号", rows[0][0], "表头字段");
                }
            });

            TestRunner.Case("CsvFile：读带 BOM 的 UTF-8 文件不残留 BOM 字符", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    string path = Path.Combine(tmp.Path, "bom.csv");
                    File.WriteAllText(path, "学号,姓名\r\n20230001,张三\r\n", new UTF8Encoding(true));
                    List<string[]> rows = CsvFile.Read(path);
                    TestRunner.Equal(2, rows.Count, "行数");
                    TestRunner.Equal("学号", rows[0][0], "首字段不带 BOM");
                    TestRunner.Equal("张三", rows[1][1], "数据");
                }
            });

            TestRunner.Case("CsvFile：解析引号内逗号、双引号与空字段", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    string path = Path.Combine(tmp.Path, "parse.csv");
                    File.WriteAllText(path, "a,b,c,d\r\n\"x,y\",\"he said \"\"hi\"\"\",,\r\n", new UTF8Encoding(false));
                    List<string[]> rows = CsvFile.Read(path);
                    TestRunner.Equal(2, rows.Count, "行数");
                    TestRunner.Equal(4, rows[1].Length, "字段数");
                    TestRunner.Equal("x,y", rows[1][0], "引号内逗号");
                    TestRunner.Equal("he said \"hi\"", rows[1][1], "双引号转义");
                    TestRunner.Equal(string.Empty, rows[1][2], "空字段");
                    TestRunner.Equal(string.Empty, rows[1][3], "末尾空字段");
                }
            });

            TestRunner.Case("CsvFile：自动建目录，写入后不残留 .tmp（R4 替换）", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    string path = Path.Combine(tmp.Path, "sub", "dir", "data.csv");
                    CsvFile.Write(path, new string[] { "列1" }, new List<string[]> { new string[] { "旧值" } });
                    TestRunner.True(File.Exists(path), "应创建多级目录并写文件");
                    TestRunner.True(!File.Exists(path + ".tmp"), "不应残留 .tmp");

                    CsvFile.Write(path, new string[] { "列1" }, new List<string[]> { new string[] { "新值" } });
                    List<string[]> rows = CsvFile.Read(path);
                    TestRunner.Equal("新值", rows[1][0], "第二次写入应替换旧文件");
                    TestRunner.True(!File.Exists(path + ".tmp"), "替换后不应残留 .tmp");
                }
            });

            TestRunner.Case("CsvFile：表头与数据均为 null 时写出空文件", delegate
            {
                using (TempDir tmp = new TempDir())
                {
                    string path = Path.Combine(tmp.Path, "nulls.csv");
                    CsvFile.Write(path, null, null);
                    TestRunner.True(File.Exists(path), "文件存在");
                    TestRunner.Equal(0, new FileInfo(path).Length, "文件长度 0");
                    TestRunner.Equal(0, CsvFile.Read(path).Count, "读回 0 行");
                }
            });
        }

        private static void RunConsoleHelperTests()
        {
            TestRunner.Case("ConsoleHelper：汉字/ASCII 显示宽度", delegate
            {
                TestRunner.Equal(4, ConsoleHelper.DisplayWidth("张三"), "两个汉字");
                TestRunner.Equal(8, ConsoleHelper.DisplayWidth("ZhangSan"), "8 个 ASCII");
                TestRunner.Equal(8, ConsoleHelper.DisplayWidth("计科2301"), "混合");
                TestRunner.Equal(0, ConsoleHelper.DisplayWidth(""), "空串");
                TestRunner.Equal(0, ConsoleHelper.DisplayWidth(null), "null");
                TestRunner.Equal(2, ConsoleHelper.DisplayWidth("，"), "全角标点");
            });

            TestRunner.Case("ConsoleHelper：PadRight/PadLeft 按显示宽度补齐", delegate
            {
                TestRunner.Equal("张三  ", ConsoleHelper.PadRight("张三", 6), "PadRight");
                TestRunner.Equal("  张三", ConsoleHelper.PadLeft("张三", 6), "PadLeft");
                TestRunner.Equal("张三", ConsoleHelper.PadRight("张三", 2), "宽度已够不补");
                TestRunner.Equal("张三", ConsoleHelper.PadLeft("张三", 2), "宽度已够不补");
                TestRunner.Equal("    ", ConsoleHelper.PadRight(null, 4), "null 补空格");
            });

            TestRunner.Case("ConsoleHelper：Table 对齐、分隔线宽度、末列不补空格", delegate
            {
                List<string[]> rows = new List<string[]>();
                rows.Add(new string[] { "1", "20230001", "张三", "计科2301" });
                rows.Add(new string[] { "2", "20230002", "李四", "计科2302" });
                string output = Capture(string.Empty, delegate
                {
                    ConsoleHelper.Table(new string[] { "序号", "学号", "姓名", "班级" }, rows, "RLLL");
                });
                string[] lines = output.Replace("\r\n", "\n").Split(new char[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
                TestRunner.Equal(4, lines.Length, "输出行数（表头+分隔线+2 数据行）");
                TestRunner.Equal("序号  学号      姓名  班级", lines[0], "表头");
                TestRunner.Equal(new string('-', 30), lines[1], "分隔线宽度 = 各列宽之和 + (列数-1)*2");
                TestRunner.Equal("   1  20230001  张三  计科2301", lines[2], "第 1 行（序号右对齐）");
                TestRunner.Equal("   2  20230002  李四  计科2302", lines[3], "第 2 行");
                foreach (string line in lines)
                    TestRunner.Equal(line.TrimEnd(), line, "不应有行尾空格");
            });

            TestRunner.Case("ConsoleHelper：Table 无数据时输出（无数据）", delegate
            {
                string output = Capture(string.Empty, delegate
                {
                    ConsoleHelper.Table(new string[] { "学号" }, null, null);
                });
                TestRunner.True(output.Contains("（无数据）"), "应输出（无数据）");
            });

            TestRunner.Case("ConsoleHelper：Table 末列为空时不补空格", delegate
            {
                List<string[]> rows = new List<string[]>();
                rows.Add(new string[] { "20230001", "" });
                string output = Capture(string.Empty, delegate
                {
                    ConsoleHelper.Table(new string[] { "学号", "备注" }, rows, "LL");
                });
                string[] lines = output.Replace("\r\n", "\n").Split(new char[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
                TestRunner.Equal("20230001  ", lines[2], "末列空单元格不补空格");
            });

            TestRunner.Case("ConsoleHelper：Confirm 默认否/默认是/空回车/非法输入重问/EOF", delegate
            {
                bool r = false;
                string o1 = Capture("y\n", delegate { r = ConsoleHelper.Confirm("确认删除？", false); });
                TestRunner.True(r, "y 应返回 true");
                TestRunner.True(o1.Contains("[y/N]"), "默认否提示 [y/N]");

                string o2 = Capture("\n", delegate { r = ConsoleHelper.Confirm("确认删除？", false); });
                TestRunner.True(!r, "默认否时空回车应为 false");

                string o3 = Capture("\n", delegate { r = ConsoleHelper.Confirm("是否继续？", true); });
                TestRunner.True(r, "默认是时空回车应为 true");
                TestRunner.True(o3.Contains("[Y/n]"), "默认是提示 [Y/n]");

                string o4 = Capture("n\n", delegate { r = ConsoleHelper.Confirm("是否继续？", true); });
                TestRunner.True(!r, "n 应返回 false");

                string o5 = Capture("x\ny\n", delegate { r = ConsoleHelper.Confirm("确认？", false); });
                TestRunner.True(r, "非法输入后重问，y 返回 true");
                TestRunner.True(o5.Contains("请输入 y 或 n"), "非法输入应提示");

                string o6 = Capture(string.Empty, delegate { r = ConsoleHelper.Confirm("确认？", false); });
                TestRunner.True(!r, "EOF 返回默认值");
            });

            TestRunner.Case("ConsoleHelper：ReadInt 合法/空/非数字/越界/取消/EOF", delegate
            {
                int v = -1;
                Capture("42\n", delegate { v = ConsoleHelper.ReadInt("数：", 0, 100, false); });
                TestRunner.Equal(42, v, "合法整数");

                string out1 = Capture("\nabc\n150\n88\n", delegate { v = ConsoleHelper.ReadInt("数：", 0, 100, false); });
                TestRunner.Equal(88, v, "重问后取合法值");
                TestRunner.True(out1.Contains("输入不能为空"), "空输入提示");
                TestRunner.True(out1.Contains("不是合法的整数"), "非数字提示");
                TestRunner.True(out1.Contains("数值必须在 0 ~ 100 之间"), "越界提示");

                Capture("0\n", delegate { v = ConsoleHelper.ReadInt("序号：", 1, 10, true); });
                TestRunner.Equal(0, v, "allowCancel 时 0 返回 0");

                Capture(string.Empty, delegate { v = ConsoleHelper.ReadInt("数：", 5, 10, false); });
                TestRunner.Equal(5, v, "EOF 返回下界");
            });

            TestRunner.Case("ConsoleHelper：ReadDouble 合法/越界/取消/EOF", delegate
            {
                double d = -1;
                Capture("88.5\n", delegate { d = ConsoleHelper.ReadDouble("分数：", 0, 100, false); });
                TestRunner.Near(88.5, d, 0.0001, "合法小数");

                string out1 = Capture("0.3\n3.5\n", delegate { d = ConsoleHelper.ReadDouble("学分：", 0.5, 10, false); });
                TestRunner.Near(3.5, d, 0.0001, "越界后取合法值");
                TestRunner.True(out1.Contains("数值必须在 0.5 ~ 10 之间"), "学分越界提示");

                Capture("0\n", delegate { d = ConsoleHelper.ReadDouble("分数：", 0, 100, true); });
                TestRunner.Near(0, d, 0.0001, "取消返回 0");

                Capture(string.Empty, delegate { d = ConsoleHelper.ReadDouble("学分：", 0.5, 10, false); });
                TestRunner.Near(0.5, d, 0.0001, "EOF 返回下界");
            });

            TestRunner.Case("ConsoleHelper：ReadDate 严格 yyyy-MM-dd/默认值/错误重问/EOF", delegate
            {
                DateTime def = new DateTime(2024, 1, 1);
                DateTime v = DateTime.MinValue;
                Capture("2024-01-10\n", delegate { v = ConsoleHelper.ReadDate("日期：", def); });
                TestRunner.Equal(new DateTime(2024, 1, 10), v, "合法日期");

                Capture("\n", delegate { v = ConsoleHelper.ReadDate("日期：", def); });
                TestRunner.Equal(def, v, "空回车用默认值");

                string out1 = Capture("2024/1/5\n2024-01-10\n", delegate { v = ConsoleHelper.ReadDate("日期：", def); });
                TestRunner.Equal(new DateTime(2024, 1, 10), v, "错误格式后重问");
                TestRunner.True(out1.Contains("yyyy-MM-dd"), "错误提示含 yyyy-MM-dd");

                Capture(string.Empty, delegate { v = ConsoleHelper.ReadDate("日期：", def); });
                TestRunner.Equal(def, v, "EOF 返回默认值");
            });

            TestRunner.Case("ConsoleHelper：ReadString/ReadOptionalLine 空输入与 EOF", delegate
            {
                string s = null;
                string out1 = Capture("\n张三\n", delegate { s = ConsoleHelper.ReadString("姓名："); });
                TestRunner.Equal("张三", s, "必填字符串重问");
                TestRunner.True(out1.Contains("输入不能为空"), "空输入提示");

                Capture(string.Empty, delegate { s = ConsoleHelper.ReadString("姓名："); });
                TestRunner.Equal(null, s, "EOF 返回 null");

                Capture("\n", delegate { s = ConsoleHelper.ReadOptionalLine("班级："); });
                TestRunner.Equal(string.Empty, s, "可选输入空回车 = 跳过");

                Capture("0\n", delegate { s = ConsoleHelper.ReadOptionalLine("班级：", true); });
                TestRunner.Equal(null, s, "允许取消时 0 = 返回");

                Capture("计科2301\n", delegate { s = ConsoleHelper.ReadOptionalLine("班级：", true); });
                TestRunner.Equal("计科2301", s, "正常输入");

                Capture(string.Empty, delegate { s = ConsoleHelper.ReadOptionalLine("班级：", true); });
                TestRunner.Equal(null, s, "EOF 返回 null");
            });

            TestRunner.Case("ConsoleHelper：ReadMenuChoice 合法/0/非法/越界/空/EOF", delegate
            {
                int v = -2;
                Capture("3\n", delegate { v = ConsoleHelper.ReadMenuChoice(5); });
                TestRunner.Equal(3, v, "合法");
                Capture("0\n", delegate { v = ConsoleHelper.ReadMenuChoice(5); });
                TestRunner.Equal(0, v, "0");
                Capture("abc\n", delegate { v = ConsoleHelper.ReadMenuChoice(5); });
                TestRunner.Equal(-1, v, "非数字");
                Capture("9\n", delegate { v = ConsoleHelper.ReadMenuChoice(5); });
                TestRunner.Equal(-1, v, "越界");
                Capture("\n", delegate { v = ConsoleHelper.ReadMenuChoice(5); });
                TestRunner.Equal(-1, v, "空输入");
                Capture(string.Empty, delegate { v = ConsoleHelper.ReadMenuChoice(5); });
                TestRunner.Equal(0, v, "EOF 返回 0");
            });

            TestRunner.Case("ConsoleHelper：Ok/Error/Warn 前缀与颜色安全", delegate
            {
                string output = Capture(string.Empty, delegate
                {
                    ConsoleHelper.Ok("已添加");
                    ConsoleHelper.Error("出错了");
                    ConsoleHelper.Warn("注意");
                });
                TestRunner.True(output.Contains("√ 已添加"), "Ok 前缀");
                TestRunner.True(output.Contains("× 出错了"), "Error 前缀");
                TestRunner.True(output.Contains("! 注意"), "Warn 前缀");
            });

            TestRunner.Case("ConsoleHelper：Title/SubTitle/Line/Pause/ClearScreen 不抛异常", delegate
            {
                string output = Capture(string.Empty, delegate
                {
                    ConsoleHelper.Title("学生列表");
                    ConsoleHelper.SubTitle("恢复为演示数据");
                    ConsoleHelper.Line('=', 5);
                    ConsoleHelper.Pause();
                    ConsoleHelper.ClearScreen();
                });
                TestRunner.True(output.Contains("【学生列表】"), "Title");
                TestRunner.True(output.Contains(new string('-', 78)), "Title 分隔线 78");
                TestRunner.True(output.Contains("【恢复为演示数据】"), "SubTitle");
                TestRunner.True(output.Contains("====="), "Line");
            });
        }

        private static string Capture(string input, Action action)
        {
            TextWriter oldOut = Console.Out;
            TextReader oldIn = Console.In;
            StringWriter sw = new StringWriter();
            try
            {
                Console.SetIn(new StringReader(input));
                Console.SetOut(sw);
                action();
            }
            finally
            {
                Console.SetOut(oldOut);
                Console.SetIn(oldIn);
            }
            return sw.ToString();
        }
    }
}
