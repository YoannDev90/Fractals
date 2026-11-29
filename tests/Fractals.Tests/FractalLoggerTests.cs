using System;
using System.IO;
using Xunit;

namespace Fractals.Tests
{
    public class FractalLoggerTests
    {
        [Fact]
        public void GetRecentLogs_ReturnsCurrentSessionLines()
        {
            string directory = Path.Combine(
                Path.GetTempPath(), "fractals-tests", Guid.NewGuid().ToString("N"));

            try
            {
                using var logger = new FractalLogger(true, "DEBUG", 30, directory);
                logger.Log("copy-logs-test", "INFO");

                string logs = logger.GetRecentLogs();

                Assert.Contains("copy-logs-test", logs);
                Assert.Contains("[INFO]", logs);
            }
            finally
            {
                if (Directory.Exists(directory))
                    Directory.Delete(directory, recursive: true);
            }
        }
    }
}
