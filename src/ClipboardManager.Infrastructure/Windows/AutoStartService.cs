using ClipboardManager.Contracts;
using Microsoft.Win32;

namespace ClipboardManager.Infrastructure;

/// <summary>
/// 开机自启服务：写入 HKCU\Software\Microsoft\Windows\CurrentVersion\Run（规范 §32）。
/// 只在用户显式开启时写入，绝不默认修改。
/// </summary>
public sealed class AutoStartService : IAutoStartService
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "ClipboardManager";

    /// <summary>开机自启时附带的命令行参数：应用静默驻留托盘，不弹出主窗口。</summary>
    public const string SilentArgument = "--autostart";

    public bool IsEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath);
        return key?.GetValue(ValueName) is not null;
    }

    public void Enable()
    {
        var executablePath = Environment.ProcessPath;
        if (string.IsNullOrEmpty(executablePath))
        {
            return;
        }

        using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath);
        key?.SetValue(ValueName, $"\"{executablePath}\" {SilentArgument}");
    }

    public void MigrateLegacyEntry()
    {
        var executablePath = Environment.ProcessPath;
        if (string.IsNullOrEmpty(executablePath))
        {
            return;
        }

        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true);
        if (key?.GetValue(ValueName) is not string current
            || current.Contains(SilentArgument, StringComparison.Ordinal)
            || !current.Contains(executablePath, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        key.SetValue(ValueName, $"\"{executablePath}\" {SilentArgument}");
    }

    public void Disable()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true);
        key?.DeleteValue(ValueName, throwOnMissingValue: false);
    }
}
