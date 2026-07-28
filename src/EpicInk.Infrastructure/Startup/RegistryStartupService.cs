using System.Runtime.Versioning;
using EpicInk.Core.Interfaces;
using Microsoft.Win32;

namespace EpicInk.Infrastructure.Startup;

/// <summary>
/// Registers the application under
/// <c>HKCU\Software\Microsoft\Windows\CurrentVersion\Run</c> so it launches at login.
/// Uses HKCU (not HKLM) so no elevation is required.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class RegistryStartupService(ILogService log) : IStartupService
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "EpicInk";

    /// <inheritdoc />
    public bool IsEnabled()
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKeyPath);
            return key?.GetValue(ValueName) is not null;
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or IOException)
        {
            log.Error("Startup: could not read the Run registry key.", ex);
            return false;
        }
    }

    /// <inheritdoc />
    public void SetEnabled(bool enabled)
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true);
            if (key is null)
            {
                log.Warn("Startup: Run registry key not found.");
                return;
            }

            if (enabled)
            {
                string? exePath = Environment.ProcessPath;
                if (string.IsNullOrEmpty(exePath))
                {
                    log.Warn("Startup: process path unavailable; cannot enable auto-start.");
                    return;
                }

                key.SetValue(ValueName, $"\"{exePath}\"");
                log.Info("Startup: auto-start enabled.");
            }
            else
            {
                key.DeleteValue(ValueName, throwOnMissingValue: false);
                log.Info("Startup: auto-start disabled.");
            }
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or IOException or UnauthorizedAccessException)
        {
            log.Error("Startup: could not update the Run registry key.", ex);
        }
    }
}
