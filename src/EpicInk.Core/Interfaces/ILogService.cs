namespace EpicInk.Core.Interfaces;

/// <summary>
/// Minimal structured logging surface; the implementation writes rolling files
/// under <c>%LocalAppData%\EpicInk\Logs</c>.
/// </summary>
public interface ILogService : IDisposable
{
    void Info(string message);

    void Warn(string message);

    void Error(string message, Exception? exception = null);
}
