using System.Diagnostics;
using System.Management;
using TimeSafe.Core;

namespace TimeSafe.App;

public sealed class ProcessRunner : IProcessRunner
{
    public int Run(string exePath, string arguments)
    {
        var psi = new ProcessStartInfo(exePath, arguments) { UseShellExecute = false, CreateNoWindow = true };
        using var p = Process.Start(psi) ?? throw new InvalidOperationException("Démarrage impossible.");
        p.WaitForExit();
        return p.ExitCode;
    }
}

public static class Services
{
    public static readonly string DataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "TimeSafe");
    public static readonly JsonStore<AppConfig> Config = new(Path.Combine(DataDir, "config.json"));
    public static readonly HistoryStore History = new(Path.Combine(DataDir, "history.json"));
    public static readonly string SystemDriveRoot = Path.GetPathRoot(Environment.SystemDirectory) ?? "C:\\";

    public static VeeamEngine Engine { get; } =
        new(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), File.Exists, new ProcessRunner());

    public static BackupCoordinator CreateCoordinator() =>
        new(Engine, History, () => DateTime.Now, DetectDrives, SystemDriveRoot);

    /// <summary>Disques USB (WMI). Aucun accès en écriture, lecture seule. NON TESTÉ sous Windows.</summary>
    public static IReadOnlyList<ExternalDrive> DetectDrives()
    {
        var result = new List<ExternalDrive>();
        try
        {
            using var disks = new ManagementObjectSearcher("SELECT DeviceID FROM Win32_DiskDrive WHERE InterfaceType='USB'");
            foreach (ManagementObject disk in disks.Get())
            {
                var id = ((string)disk["DeviceID"]).Replace("\\", "\\\\");
                using var parts = new ManagementObjectSearcher(
                    $"ASSOCIATORS OF {{Win32_DiskDrive.DeviceID='{id}'}} WHERE AssocClass = Win32_DiskDriveToDiskPartition");
                foreach (ManagementObject part in parts.Get())
                {
                    var pid = ((string)part["DeviceID"]).Replace("\\", "\\\\");
                    using var logicals = new ManagementObjectSearcher(
                        $"ASSOCIATORS OF {{Win32_DiskPartition.DeviceID='{pid}'}} WHERE AssocClass = Win32_LogicalDiskToPartition");
                    foreach (ManagementObject ld in logicals.Get())
                    {
                        var root = ((string)ld["DeviceID"]) + "\\";
                        var di = new DriveInfo(root);
                        if (di.IsReady && di.DriveFormat == "NTFS")
                            result.Add(new ExternalDrive(root, di.VolumeLabel, di.AvailableFreeSpace, di.TotalSize));
                    }
                }
            }
        }
        catch { /* détection impossible : liste vide, aucune action destructive */ }
        return result;
    }

    /// <summary>Crée/remplace la tâche mensuelle via schtasks.exe (pas de PowerShell).</summary>
    public static bool EnableMonthly(string exePath, int day, int hour)
    {
        Directory.CreateDirectory(DataDir);
        var xmlPath = Path.Combine(DataDir, "tache.xml");
        File.WriteAllText(xmlPath, TaskXml.Monthly(exePath, day, hour), System.Text.Encoding.Unicode);
        return new ProcessRunner().Run(Path.Combine(Environment.SystemDirectory, "schtasks.exe"),
            $"/Create /TN {TaskXml.TaskName} /XML \"{xmlPath}\" /F") == 0;
    }

    public static bool DisableMonthly() =>
        new ProcessRunner().Run(Path.Combine(Environment.SystemDirectory, "schtasks.exe"),
            $"/Delete /TN {TaskXml.TaskName} /F") == 0;
}
