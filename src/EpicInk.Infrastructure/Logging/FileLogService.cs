using System.Globalization;
using System.Text;
using EpicInk.Core.Interfaces;

namespace EpicInk.Infrastructure.Logging;

/// <summary>
/// Lightweight rolling file logger writing one file per day to
/// <c>%LocalAppData%\EpicInk\Logs</c>. Log volume in this app is tiny, so a
/// simple lock-protected writer beats pulling in a logging framework.
/// </summary>
public sealed class FileLogService : ILogService
{
    private readonly object _gate = new();
    private readonly string _directory;
    private StreamWriter? _writer;
    private DateTime _writerDate;
    private bool _disposed;

    public FileLogService()
        : this(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "EpicInk",
            "Logs"))
    {
    }

    /// <summary>Test-friendly constructor with an explicit log directory.</summary>
    public FileLogService(string directory)
    {
        _directory = directory;
    }

    /// <inheritdoc />
    public void Info(string message) => Write("INF", message, null);

    /// <inheritdoc />
    public void Warn(string message) => Write("WRN", message, null);

    /// <inheritdoc />
    public void Error(string message, Exception? exception = null) => Write("ERR", message, exception);

    /// <inheritdoc />
    public void Dispose()
    {
        lock (_gate)
        {
            _writer?.Dispose();
            _writer = null;
            _disposed = true;
        }
    }

    private void Write(string level, string message, Exception? exception)
    {
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            try
            {
                StreamWriter writer = GetWriter();
                var line = new StringBuilder(128)
                    .Append(DateTime.Now.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture))
                    .Append(" [").Append(level).Append("] ")
                    .Append(message);
                if (exception is not null)
                {
                    line.AppendLine().Append(exception);
                }

                writer.WriteLine(line.ToString());
            }
            catch (IOException)
            {
                // Logging must never take the application down.
            }
        }
    }

    private StreamWriter GetWriter()
    {
        DateTime today = DateTime.Today;
        if (_writer is null || _writerDate != today)
        {
            _writer?.Dispose();
            Directory.CreateDirectory(_directory);
            string path = Path.Combine(_directory, $"epicink-{today:yyyyMMdd}.log");
            _writer = new StreamWriter(path, append: true) { AutoFlush = true };
            _writerDate = today;
        }

        return _writer;
    }
}
