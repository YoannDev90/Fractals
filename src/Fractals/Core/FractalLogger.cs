using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

namespace Fractals
{
    /// <summary>
    /// Application logging system
    /// </summary>
    public class FractalLogger : IDisposable
    {
        private readonly StreamWriter? _logWriter;
        private readonly bool _enabled;
        private readonly int _minLevel;
        private readonly List<string> _recentLines = new();
        private const int MaxBufferedLines = 2000;

        public FractalLogger(bool enabled = true, string level = "INFO", int retentionDays = 30, string? logDirectory = null)
        {
            _enabled = enabled;
            _minLevel = ParseLevel(level);
            if (!_enabled) return;

            string directory = logDirectory ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Fractals");

            var logFilePath = Path.Combine(directory, $"fractals_{DateTime.Now:yyyyMMdd}.log");

            try
            {
                if (!Directory.Exists(directory))
                    Directory.CreateDirectory(directory);

                PurgeOldLogs(directory, retentionDays);

                _logWriter = new StreamWriter(logFilePath, append: true)
                {
                    AutoFlush = true
                };

                _logWriter.WriteLine($"\n========== {Localization.Format("LogSessionStarted", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"))} ==========");
            }
            catch (Exception ex)
            {
                Debug.WriteLine(Localization.Format("LogLoggingInitError", ex.Message));
            }
        }

        public void Log(string message, string level = "INFO")
        {
            if (!_enabled || ParseLevel(level) < _minLevel) return;

            var timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
            var logMessage = $"[{timestamp}] [{level}] {message}";

            Debug.WriteLine(logMessage);
            Console.WriteLine(logMessage);

            lock (_recentLines)
            {
                _recentLines.Add(logMessage);
                if (_recentLines.Count > MaxBufferedLines)
                    _recentLines.RemoveAt(0);
            }

            try
            {
                _logWriter?.WriteLine(logMessage);
            }
            catch (Exception ex)
            {
                Debug.WriteLine(Localization.Format("LogWriteError", ex.Message));
            }
        }

        public void LogError(string message, Exception? ex = null)
        {
            var errorMessage = ex != null ? $"{message} : {ex.Message}" : message;
            Log(errorMessage, "ERROR");
            if (ex != null)
            {
                Log($"StackTrace: {ex.StackTrace}", "ERROR");
            }
        }

        /// <summary>
        /// Returns the current session's buffered log lines for clipboard export.
        /// </summary>
        public string GetRecentLogs()
        {
            lock (_recentLines)
            {
                return string.Join(Environment.NewLine, _recentLines);
            }
        }

        private static int ParseLevel(string level) => level?.ToUpperInvariant() switch
        {
            "DEBUG" => 0,
            "WARNING" or "WARN" => 2,
            "ERROR" => 3,
            _ => 1
        };

        private static void PurgeOldLogs(string directory, int retentionDays)
        {
            if (retentionDays <= 0) return;

            var cutoff = DateTime.Now.AddDays(-retentionDays);
            foreach (var file in Directory.EnumerateFiles(directory, "fractals_*.log"))
            {
                try
                {
                    if (File.GetLastWriteTime(file) < cutoff)
                        File.Delete(file);
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        public void Dispose()
        {
            _logWriter?.Dispose();
        }
    }
}
