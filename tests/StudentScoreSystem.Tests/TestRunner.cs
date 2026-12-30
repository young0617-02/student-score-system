using System;
using System.Collections.Generic;

namespace StudentScoreSystem.Tests
{
    /// <summary>零第三方依赖的轻量测试运行器：逐条执行用例，汇总通过/失败并返回退出码。</summary>
    internal static class TestRunner
    {
        private static int _passed;
        private static int _failed;
        private static readonly List<string> Failures = new List<string>();

        public static void Case(string name, Action action)
        {
            try
            {
                action();
                _passed++;
                Console.WriteLine("  PASS  " + name);
            }
            catch (Exception ex)
            {
                _failed++;
                Failures.Add(name + " -> " + ex.Message);
                Console.WriteLine("  FAIL  " + name + " : " + ex.Message);
            }
        }

        public static void Equal<T>(T expected, T actual, string message)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
                throw new Exception((message ?? string.Empty) + " 期望=" + expected + " 实际=" + actual);
        }

        public static void Near(double expected, double actual, double tolerance, string message)
        {
            if (Math.Abs(expected - actual) > tolerance)
                throw new Exception((message ?? string.Empty) + " 期望=" + expected + " 实际=" + actual);
        }

        public static void True(bool condition, string message)
        {
            if (!condition)
                throw new Exception(message ?? "条件不成立");
        }

        public static void Throws<TException>(Action action, string expectedMessagePart) where TException : Exception
        {
            try
            {
                action();
            }
            catch (TException ex)
            {
                if (!string.IsNullOrEmpty(expectedMessagePart) &&
                    ex.Message.IndexOf(expectedMessagePart, StringComparison.Ordinal) < 0)
                {
                    throw new Exception("异常消息不符，期望包含「" + expectedMessagePart + "」，实际「" + ex.Message + "」");
                }
                return;
            }
            catch (Exception ex)
            {
                throw new Exception("异常类型不符，期望 " + typeof(TException).Name + "，实际 " + ex.GetType().Name + "：" + ex.Message);
            }
            throw new Exception("未抛出期望异常 " + typeof(TException).Name);
        }

        public static int Summary()
        {
            Console.WriteLine();
            Console.WriteLine("通过 " + _passed + "，失败 " + _failed);
            if (_failed > 0)
            {
                Console.WriteLine("失败明细：");
                foreach (string f in Failures)
                    Console.WriteLine("  - " + f);
            }
            return _failed == 0 ? 0 : 1;
        }
    }

    /// <summary>测试用临时目录：用例结束自动递归清理。</summary>
    internal sealed class TempDir : IDisposable
    {
        public string Path { get; private set; }

        public TempDir()
        {
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "sss_test_" + Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(Path);
        }

        public void Dispose()
        {
            try
            {
                if (System.IO.Directory.Exists(Path))
                    System.IO.Directory.Delete(Path, true);
            }
            catch (Exception)
            {
            }
        }
    }
}
