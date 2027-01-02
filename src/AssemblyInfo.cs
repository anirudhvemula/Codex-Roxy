using System.Reflection;

[assembly: AssemblyTitle("Roxy")]
[assembly: AssemblyDescription("Codex usage and reset timers for Windows")]
[assembly: AssemblyCompany("anirudhvemula")]
[assembly: AssemblyProduct("Codex-Roxy")]
[assembly: AssemblyVersion(BuildVersion.Value+".0")]
[assembly: AssemblyFileVersion(BuildVersion.Value+".0")]
[assembly: AssemblyInformationalVersion(BuildVersion.Value)]

internal static class BuildVersion
{
    internal const string Value="1.8.0";
}
