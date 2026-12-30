using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace StudentScoreSystem.Common
{
    /// <summary>CSV 读写：UTF-8 无 BOM、CRLF、逗号分隔、引号转义、临时文件替换（文档 5.4/5.5）。</summary>
    public static class CsvFile
    {
        /// <summary>读取 CSV 全部行（含表头）；文件不存在返回空列表。</summary>
        public static List<string[]> Read(string path)
        {
            List<string[]> rows = new List<string[]>();
            if (!File.Exists(path))
                return rows;

            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            using (StreamReader reader = new StreamReader(fs, Encoding.UTF8, true))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    rows.Add(ParseLine(line));
                }
            }
            return rows;
        }

        /// <summary>写出 CSV：先写 .tmp，再按 R4 用 File.Replace（目标存在）/ File.Move（目标不存在）替换。</summary>
        public static void Write(string path, string[] headers, List<string[]> rows)
        {
            Write(path, headers, rows, false);
        }

        /// <summary>withBom=true 用于导出宽表 CSV（R3 的 Excel 兼容场景）；内部数据文件保持无 BOM。</summary>
        public static void Write(string path, string[] headers, List<string[]> rows, bool withBom)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            string tempPath = path + ".tmp";
            UTF8Encoding encoding = new UTF8Encoding(withBom);

            using (FileStream fs = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
            using (StreamWriter writer = new StreamWriter(fs, encoding))
            {
                writer.NewLine = "\r\n";

                if (headers != null && headers.Length > 0)
                    writer.WriteLine(BuildLine(headers));

                if (rows != null)
                {
                    foreach (string[] row in rows)
                        writer.WriteLine(BuildLine(row));
                }

                writer.Flush();
            }

            // R4：目标存在用 File.Replace（同卷替换），目标不存在用 File.Move；不先删再移。
            if (File.Exists(path))
                File.Replace(tempPath, path, null);
            else
                File.Move(tempPath, path);
        }

        private static string BuildLine(string[] fields)
        {
            if (fields == null || fields.Length == 0)
                return string.Empty;

            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < fields.Length; i++)
            {
                if (i > 0)
                    sb.Append(',');
                sb.Append(EscapeField(fields[i]));
            }
            return sb.ToString();
        }

        private static string EscapeField(string field)
        {
            if (field == null)
                return string.Empty;

            bool needQuote = field.IndexOf(',') >= 0
                          || field.IndexOf('"') >= 0
                          || field.IndexOf('\r') >= 0
                          || field.IndexOf('\n') >= 0;
            if (!needQuote)
                return field;

            return "\"" + field.Replace("\"", "\"\"") + "\"";
        }

        private static string[] ParseLine(string line)
        {
            List<string> fields = new List<string>();
            StringBuilder current = new StringBuilder();
            bool inQuotes = false;

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (inQuotes)
                {
                    if (c == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"')
                        {
                            current.Append('"');
                            i++;
                        }
                        else
                        {
                            inQuotes = false;
                        }
                    }
                    else
                    {
                        current.Append(c);
                    }
                }
                else
                {
                    if (c == '"')
                    {
                        inQuotes = true;
                    }
                    else if (c == ',')
                    {
                        fields.Add(current.ToString());
                        current.Length = 0;
                    }
                    else
                    {
                        current.Append(c);
                    }
                }
            }

            fields.Add(current.ToString());
            return fields.ToArray();
        }
    }
}
