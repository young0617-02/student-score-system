using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace StudentScoreSystem.Common
{
    /// <summary>控制台输入输出、校验重问、中文宽度对齐（文档 6/8 章）。全 static，不保存状态。</summary>
    public static class ConsoleHelper
    {
        private const int TitleLineWidth = 78;

        // ---------- 输出样式 ----------

        public static void Title(string text)
        {
            if (!string.IsNullOrEmpty(text))
                Console.WriteLine("【" + text + "】");
            Line('-', TitleLineWidth);
        }

        public static void SubTitle(string text)
        {
            if (!string.IsNullOrEmpty(text))
                Console.WriteLine("【" + text + "】");
        }

        public static void Ok(string message)
        {
            WriteColoredLine("√ " + (message ?? string.Empty), ConsoleColor.Green);
        }

        public static void Error(string message)
        {
            WriteColoredLine("× " + (message ?? string.Empty), ConsoleColor.Red);
        }

        public static void Warn(string message)
        {
            WriteColoredLine("! " + (message ?? string.Empty), ConsoleColor.Yellow);
        }

        public static void Line(char c, int count)
        {
            if (count <= 0)
                return;
            Console.WriteLine(new string(c, count));
        }

        /// <summary>等待回车；输入流结束（Ctrl+Z）时直接返回，不崩溃。</summary>
        public static void Pause()
        {
            Console.WriteLine();
            Console.Write("按回车继续……");
            Console.ReadLine();
        }

        /// <summary>输出被重定向时不调 Clear，避免 IOException（文档 6.5）。</summary>
        public static void ClearScreen()
        {
            if (!Console.IsOutputRedirected)
            {
                try { Console.Clear(); }
                catch (IOException) { }
            }
        }

        // ---------- 确认 ----------

        public static bool Confirm(string prompt, bool defaultValue)
        {
            while (true)
            {
                Console.Write((prompt ?? string.Empty) + (defaultValue ? " [Y/n] " : " [y/N] "));
                string input = Console.ReadLine();
                if (input == null)
                    return defaultValue;

                input = input.Trim().ToLowerInvariant();
                if (input.Length == 0)
                    return defaultValue;
                if (input == "y" || input == "yes")
                    return true;
                if (input == "n" || input == "no")
                    return false;

                Error("请输入 y 或 n");
            }
        }

        // ---------- 菜单与输入 ----------

        /// <summary>读取菜单选择：合法返回 0~max，非法返回 -1；EOF 返回 0（退出/返回）。</summary>
        public static int ReadMenuChoice(int max)
        {
            Console.Write("请选择操作（0 返回上级）：");
            string input = Console.ReadLine();
            if (input == null)
                return 0;

            input = input.Trim();
            if (input.Length == 0)
                return -1;

            int value;
            if (!int.TryParse(input, out value))
                return -1;
            if (value < 0 || value > max)
                return -1;
            return value;
        }

        /// <summary>读整数并校验范围；allowCancel 时输入 0 返回 0；EOF 返回下界。</summary>
        public static int ReadInt(string label, int min, int max, bool allowCancel = false)
        {
            while (true)
            {
                Console.Write(label);
                string input = Console.ReadLine();
                if (input == null)
                    return min;

                input = input.Trim();
                if (allowCancel && input == "0")
                    return 0;

                if (input.Length == 0)
                {
                    Error("输入不能为空");
                    continue;
                }

                int value;
                if (!int.TryParse(input, out value))
                {
                    Error("「" + input + "」不是合法的整数");
                    continue;
                }

                if (value < min || value > max)
                {
                    Error("数值必须在 " + min + " ~ " + max + " 之间");
                    continue;
                }

                return value;
            }
        }

        /// <summary>读整数并校验范围；空输入/EOF 返回 defaultValue。</summary>
        public static int ReadInt(string label, int min, int max, int defaultValue)
        {
            while (true)
            {
                Console.Write(label);
                string input = Console.ReadLine();
                if (input == null)
                    return defaultValue;

                input = input.Trim();
                if (input.Length == 0)
                    return defaultValue;

                int value;
                if (!int.TryParse(input, out value))
                {
                    Error("「" + input + "」不是合法的整数");
                    continue;
                }

                if (value < min || value > max)
                {
                    Error("数值必须在 " + min + " ~ " + max + " 之间");
                    continue;
                }

                return value;
            }
        }

        /// <summary>读小数并校验范围；allowCancel 时输入 0 返回 0；EOF 返回下界。</summary>
        public static double ReadDouble(string label, double min, double max, bool allowCancel = false)
        {
            while (true)
            {
                Console.Write(label);
                string input = Console.ReadLine();
                if (input == null)
                    return min;

                input = input.Trim();
                if (allowCancel && input == "0")
                    return 0;

                if (input.Length == 0)
                {
                    Error("输入不能为空");
                    continue;
                }

                double value;
                if (!double.TryParse(input, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
                    || double.IsNaN(value) || double.IsInfinity(value))
                {
                    Error("「" + input + "」不是合法的数字");
                    continue;
                }

                if (value < min || value > max)
                {
                    Error("数值必须在 " + FormatNumber(min) + " ~ " + FormatNumber(max) + " 之间");
                    continue;
                }

                return value;
            }
        }

        /// <summary>读小数并校验范围；空输入/EOF 返回 defaultValue。</summary>
        public static double ReadDouble(string label, double min, double max, double defaultValue)
        {
            while (true)
            {
                Console.Write(label);
                string input = Console.ReadLine();
                if (input == null)
                    return defaultValue;

                input = input.Trim();
                if (input.Length == 0)
                    return defaultValue;

                double value;
                if (!double.TryParse(input, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
                    || double.IsNaN(value) || double.IsInfinity(value))
                {
                    Error("「" + input + "」不是合法的数字");
                    continue;
                }

                if (value < min || value > max)
                {
                    Error("数值必须在 " + FormatNumber(min) + " ~ " + FormatNumber(max) + " 之间");
                    continue;
                }

                return value;
            }
        }

        /// <summary>必填字符串：空输入重问；EOF 返回 null。</summary>
        public static string ReadString(string label)
        {
            while (true)
            {
                Console.Write(label);
                string input = Console.ReadLine();
                if (input == null)
                    return null;

                input = input.Trim();
                if (input.Length == 0)
                {
                    Error("输入不能为空");
                    continue;
                }
                return input;
            }
        }

        /// <summary>可选字符串：空回车表示跳过；allowCancel 时 0 返回 null；EOF 返回 null。</summary>
        public static string ReadOptionalLine(string label, bool allowCancel = false)
        {
            Console.Write(label);
            string input = Console.ReadLine();
            if (input == null)
                return null;

            input = input.Trim();
            if (allowCancel && input == "0")
                return null;
            return input;
        }

        /// <summary>读日期：严格 yyyy-MM-dd；空回车用默认值；EOF 用默认值。</summary>
        public static DateTime ReadDate(string label, DateTime defaultValue)
        {
            while (true)
            {
                Console.Write(label);
                string input = Console.ReadLine();
                if (input == null)
                    return defaultValue;

                input = input.Trim();
                if (input.Length == 0)
                    return defaultValue;

                DateTime value;
                if (!DateTime.TryParseExact(input, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out value))
                {
                    Error("日期格式必须是 yyyy-MM-dd");
                    continue;
                }
                return value;
            }
        }

        // ---------- 中文宽度与表格 ----------

        /// <summary>计算控制台显示宽度：汉字/全角字符按 2 格，ASCII 按 1 格（文档 6.4）。</summary>
        public static int DisplayWidth(string text)
        {
            if (string.IsNullOrEmpty(text))
                return 0;

            int width = 0;
            foreach (char c in text)
            {
                if ((c >= 0x1100 && c <= 0x115F) ||
                    (c >= 0x2E80 && c <= 0xA4CF) ||
                    (c >= 0xAC00 && c <= 0xD7A3) ||
                    (c >= 0xF900 && c <= 0xFAFF) ||
                    (c >= 0xFE30 && c <= 0xFE6F) ||
                    (c >= 0xFF00 && c <= 0xFF60) ||
                    (c >= 0xFFE0 && c <= 0xFFE6))
                {
                    width += 2;
                }
                else
                {
                    width += 1;
                }
            }
            return width;
        }

        public static string PadRight(string text, int width)
        {
            if (text == null)
                text = string.Empty;
            int current = DisplayWidth(text);
            if (current >= width)
                return text;
            return text + new string(' ', width - current);
        }

        public static string PadLeft(string text, int width)
        {
            if (text == null)
                text = string.Empty;
            int current = DisplayWidth(text);
            if (current >= width)
                return text;
            return new string(' ', width - current) + text;
        }

        /// <summary>按显示宽度打印表格；aligns 中 R 表示右对齐，其余左对齐；最后一列不补空格。</summary>
        public static void Table(string[] headers, List<string[]> rows, string aligns = null)
        {
            if (headers == null || headers.Length == 0)
                return;

            int[] widths = new int[headers.Length];
            for (int i = 0; i < headers.Length; i++)
                widths[i] = DisplayWidth(headers[i]);

            if (rows != null)
            {
                foreach (string[] row in rows)
                {
                    for (int i = 0; i < row.Length && i < widths.Length; i++)
                    {
                        int w = DisplayWidth(row[i]);
                        if (w > widths[i])
                            widths[i] = w;
                    }
                }
            }

            char[] alignChars = new char[headers.Length];
            for (int i = 0; i < alignChars.Length; i++)
            {
                if (aligns != null && i < aligns.Length)
                    alignChars[i] = char.ToUpperInvariant(aligns[i]);
                else
                    alignChars[i] = 'L';
            }

            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < headers.Length; i++)
            {
                if (i == headers.Length - 1)
                    sb.Append(headers[i]);
                else
                    sb.Append(PadRight(headers[i], widths[i]) + "  ");
            }
            Console.WriteLine(sb.ToString());

            int totalWidth = 0;
            for (int i = 0; i < widths.Length; i++)
                totalWidth += widths[i];
            totalWidth += (widths.Length - 1) * 2;
            Line('-', totalWidth);

            if (rows != null && rows.Count > 0)
            {
                foreach (string[] row in rows)
                {
                    StringBuilder line = new StringBuilder();
                    for (int i = 0; i < headers.Length; i++)
                    {
                        string cell = (i < row.Length) ? row[i] : string.Empty;
                        if (i == headers.Length - 1)
                        {
                            if (string.IsNullOrEmpty(cell))
                                line.Append(string.Empty);
                            else
                                line.Append(alignChars[i] == 'R' ? PadLeft(cell, widths[i]) : cell);
                        }
                        else
                        {
                            line.Append(alignChars[i] == 'R' ? PadLeft(cell, widths[i]) : PadRight(cell, widths[i]));
                            line.Append("  ");
                        }
                    }
                    Console.WriteLine(line.ToString());
                }
            }
            else
            {
                Console.WriteLine("（无数据）");
            }
        }

        // ---------- 内部辅助 ----------

        private static string FormatNumber(double value)
        {
            return value.ToString("0.##", CultureInfo.InvariantCulture);
        }

        private static void WriteColoredLine(string text, ConsoleColor color)
        {
            bool changed = false;
            ConsoleColor original = ConsoleColor.Gray;
            try
            {
                original = Console.ForegroundColor;
                Console.ForegroundColor = color;
                changed = true;
            }
            catch (IOException) { }
            catch (PlatformNotSupportedException) { }

            Console.WriteLine(text);

            if (changed)
            {
                try { Console.ForegroundColor = original; }
                catch (IOException) { }
                catch (PlatformNotSupportedException) { }
            }
        }
    }
}
