using System.Runtime.InteropServices;

namespace WorldClock;

/// <summary>Tells the Microsoft Store version from the one installed with WorldClockSetup.exe.</summary>
internal static class StorePackage
{
    private const int NoPackage = 15700; // APPMODEL_ERROR_NO_PACKAGE

    private static uint _length;

    /// <summary>The Store updates this version itself, and Windows manages its start with a startup task.</summary>
    public static bool IsCurrent { get; } = GetCurrentPackageFullName(ref _length, IntPtr.Zero) != NoPackage;

    [DllImport("kernel32.dll")]
    private static extern int GetCurrentPackageFullName(ref uint length, IntPtr name);
}
