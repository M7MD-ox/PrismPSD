using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace PsdQuickExporter.Services;

public static class SendToInstaller
{
    private const string ShellVerbName = "PrismPSD";
    private const string ShellVerbLabel = "Export with PrismPSD";

    public static string GetShortcutPath() =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Microsoft",
            "Windows",
            "SendTo",
            "PrismPSD.lnk");

    public static bool IsInstalled()
    {
        if (!File.Exists(GetShortcutPath()))
            return false;

        using var shellKey = Registry.CurrentUser.OpenSubKey($@"Software\Classes\SystemFileAssociations\.psd\shell\{ShellVerbName}\command");
        return shellKey is not null;
    }

    public static void Install()
    {
        var exePath = Environment.ProcessPath
            ?? throw new InvalidOperationException("Unable to determine PrismPSD executable path.");

        InstallSendToShortcut(exePath);
        InstallContextMenu(exePath);
        InstallOpenWith(exePath);
    }

    private static void InstallSendToShortcut(string exePath)
    {
        var sendToDirectory = Path.GetDirectoryName(GetShortcutPath())!;
        Directory.CreateDirectory(sendToDirectory);

        var shellType = Type.GetTypeFromProgID("WScript.Shell")
            ?? throw new InvalidOperationException("WScript.Shell is not available.");

        dynamic shell = Activator.CreateInstance(shellType)!;
        try
        {
            dynamic shortcut = shell.CreateShortcut(GetShortcutPath());
            shortcut.TargetPath = exePath;
            shortcut.WorkingDirectory = Path.GetDirectoryName(exePath) ?? AppContext.BaseDirectory;
            shortcut.IconLocation = $"{exePath},0";
            shortcut.Description = "PrismPSD — Fast PSD to JPG/PNG Exporter";
            shortcut.Save();
        }
        finally
        {
            if (Marshal.IsComObject(shell))
                Marshal.FinalReleaseComObject(shell);
        }
    }

    private static void InstallContextMenu(string exePath)
    {
        using var verbKey = Registry.CurrentUser.CreateSubKey($@"Software\Classes\SystemFileAssociations\.psd\shell\{ShellVerbName}");
        verbKey.SetValue(null, ShellVerbLabel);
        verbKey.SetValue("MUIVerb", ShellVerbLabel);
        verbKey.SetValue("Icon", $"\"{exePath}\",0");
        verbKey.SetValue("MultiSelectModel", "Player");

        using var commandKey = verbKey.CreateSubKey("command");
        commandKey.SetValue(null, $"\"{exePath}\" \"%1\"");
    }

    private static void InstallOpenWith(string exePath)
    {
        var exeName = Path.GetFileName(exePath);
        using var appKey = Registry.CurrentUser.CreateSubKey($@"Software\Classes\Applications\{exeName}");
        using var commandKey = appKey.CreateSubKey(@"shell\open\command");
        commandKey.SetValue(null, $"\"{exePath}\" \"%1\"");

        using var supportedTypes = appKey.CreateSubKey("SupportedTypes");
        supportedTypes.SetValue(".psd", string.Empty);
    }
}
