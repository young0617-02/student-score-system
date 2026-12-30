using System;
using System.Text;

namespace StudentScoreSystem.Tests
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            ModelTests.Run();
            CommonTests.Run();
            DataContextTests.Run();
            ServiceTests.Run();
            StatisticsReportTests.Run();
            UiTests.Run();
            P7Tests.Run();
            SnapshotTests.Run();
            return TestRunner.Summary();
        }
    }
}
