namespace TimeSafe.Core;

public static class SafetyGuard
{
    public static (bool Ok, string Reason) ValidateTarget(
        string? targetRoot, string systemDriveRoot, IReadOnlyList<ExternalDrive> detectedExternal)
    {
        if (string.IsNullOrWhiteSpace(targetRoot))
            return (false, "Aucun disque de sauvegarde n'a été choisi.");
        var t = Norm(targetRoot);
        if (string.Equals(t, Norm(systemDriveRoot), StringComparison.OrdinalIgnoreCase))
            return (false, "Ce disque est celui de Windows. Choisissez un disque externe.");
        var found = detectedExternal.FirstOrDefault(d => string.Equals(Norm(d.RootPath), t, StringComparison.OrdinalIgnoreCase));
        if (found is null)
            return (false, "Votre disque de sauvegarde n'est pas branché.");
        if (found.FreeBytes <= 0)
            return (false, "Le disque de sauvegarde est plein.");
        return (true, "");
    }

    private static string Norm(string p) => p.Trim().TrimEnd('\\', '/') + "\\";
}
