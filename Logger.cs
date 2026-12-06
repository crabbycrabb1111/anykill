using System.IO;
using System.Text;

namespace KillAny;

internal static class Logger
{
    private static readonly object Gate = new();
    private static string? _path;

    public static bool Enabled { get; set; } = true;

    public static void Init()
    {
        try
        {
            string dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "KillAny");
            Directory.CreateDirectory(dir);
            _path = Path.Combine(dir, "killany.log");

            if (File.Exists(_path) && new FileInfo(_path).Length > 1_000_000)
                File.Delete(_path);
        }
        catch
        {
            _path = null;
        }
    }

    public static void Info(string message) => Write("INFO", message);
    public static void Warn(string message) => Write("WARN", message);

    public static void Error(string message, Exception? exception = null)
    {
        string text = exception is null
            ? message
            : $"{message} :: {exception.GetType().Name}: {exception.Message}";
        Write("ERROR", text);
    }

    private static void Write(string level, string message)
    {
        if (!Enabled)
            return;

        lock (Gate)
        {
            try
            {
                if (string.IsNullOrEmpty(_path))
                    return;

                var sb = new StringBuilder();
                sb.Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"));
                sb.Append(" [").Append(level).Append("] ");
                sb.Append(message);
                sb.AppendLine();
                File.AppendAllText(_path, sb.ToString(), Encoding.UTF8);
            }
            catch
            {
                // Logging must never take down the application.
            }
        }
    }
}
