using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

internal static class CodexLocator
{
    // Resolve the current user's installed package even before the Codex window opens.
    const string Family = "OpenAI.Codex_2p2nqsd0c76g0";
    const int MoreSpace = 122;
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern int GetPackagesByPackageFamily(string family, ref uint count,
        [Out] IntPtr[] names, ref uint length, IntPtr buffer);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern int GetPackagePathByFullName(string fullName, ref uint length, StringBuilder buffer);

    internal static string Find()
    {
        uint count = 0, length = 0;
        if (GetPackagesByPackageFamily(Family, ref count, null, ref length, IntPtr.Zero) == MoreSpace)
        {
            var names = new IntPtr[count];
            IntPtr buffer = Marshal.AllocHGlobal(checked((int)length * 2));
            try
            {
                if (GetPackagesByPackageFamily(Family, ref count, names, ref length, buffer) == 0)
                {
                    for (int i = 0; i < count; i++)
                    {
                        var name = Marshal.PtrToStringUni(names[i]);
                        uint size = 0;
                        if (GetPackagePathByFullName(name, ref size, null) != MoreSpace) continue;
                        var folder = new StringBuilder((int)size);
                        if (GetPackagePathByFullName(name, ref size, folder) != 0) continue;
                        var exe = Path.Combine(folder.ToString(), "app", "resources", "codex.exe");
                        if (File.Exists(exe)) return exe;
                    }
                }
            }
            finally { Marshal.FreeHGlobal(buffer); }
        }
        // Explicit override for non-Store users. Do not search a writable working directory.
        string configured=Environment.GetEnvironmentVariable("ROXY_CODEX_EXE");
        if(!String.IsNullOrWhiteSpace(configured) && configured.Length>3 && configured[1]==':' &&
           (configured[2]=='\\' || configured[2]=='/') &&
           String.Equals(Path.GetFileName(configured),"codex.exe",StringComparison.OrdinalIgnoreCase) &&
           File.Exists(configured))return Path.GetFullPath(configured);
        throw new FileNotFoundException("Install the Windows Codex desktop app and sign in.");
    }
}
