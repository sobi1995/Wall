using System.Text;

namespace Wall.Core.Services;

public sealed class LogService
{
    private readonly object _gate = new();
    private readonly string _file;

    public LogService()
    {
        AppPaths.EnsureCreated();
        _file = Path.Combine(AppPaths.LogFolder, $"wall-{DateTime.Now:yyyyMMdd}.log");
        CleanupOldLogs();
    }

    public void Info(string message) => Write("INFO", message);
    public void Warn(string message) => Write("WARN", message);
    public void Error(string message, Exception? ex = null) =>
        Write("ERROR", ex is null ? message : $"{message} | {ex.GetType().Name}: {ex.Message}");

    private void Write(string level, string message)
    {
        var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] {message}{Environment.NewLine}";
        lock (_gate)
        {
            File.AppendAllText(_file, line, Encoding.UTF8);
        }
    }

    private static void CleanupOldLogs()
    {
        try
        {
            foreach (var file in Directory.GetFiles(AppPaths.LogFolder, "wall-*.log"))
            {
                if (File.GetCreationTime(file) < DateTime.Now.AddDays(-14))
                    File.Delete(file);
            }
        }
        catch
        {
            // Logging must never crash the app.
        }
    }
}
