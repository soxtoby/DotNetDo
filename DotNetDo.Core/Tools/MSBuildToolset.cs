using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using Microsoft.Build.Locator;

namespace DotNetDo;

/// <summary>Selects the installation that supplies <see cref="Tools.MSBuild"/> and <see cref="Tools.VSTest"/>.</summary>
/// <remarks>
/// The toolset only selects the executable a command runs. Project evaluation through <see cref="Do.Solution"/> and
/// <see cref="ProjectInfo"/> always uses the .NET SDK, because a .NET process can't load Visual Studio's MSBuild.
/// </remarks>
public enum MSBuildToolset
{
    /// <summary>The newest installed .NET SDK that the current .NET runtime supports.</summary>
    DotNetSdk,
    /// <summary>
    /// The newest Visual Studio or Build Tools for Visual Studio installation that includes the MSBuild component, found with
    /// <c>vswhere</c>; Windows only. Use it for projects that only Visual Studio's MSBuild can build, such as non-SDK-style
    /// .NET Framework projects that use <c>PackageReference</c> or <c>licenses.licx</c> files.
    /// </summary>
    VisualStudio,
}

/// <summary>The directories an installed toolset supplies MSBuild and VSTest from.</summary>
/// <param name="MSBuildDirectory">The directory containing MSBuild, which is searched first for VSTest.</param>
/// <param name="VisualStudioRoot">A Visual Studio installation root, whose test tools are the fallback for VSTest.</param>
sealed record MSBuildInstallation(AbsolutePath MSBuildDirectory, AbsolutePath? VisualStudioRoot)
{
    static readonly Lazy<MSBuildInstallation> NewestDotNetSdk = new(LocateDotNetSdk);
    static readonly Lazy<MSBuildInstallation> NewestVisualStudio = new(VisualStudioInstallation.Locate);

    public static MSBuildInstallation Newest(MSBuildToolset toolset) =>
        toolset switch
            {
                MSBuildToolset.DotNetSdk => NewestDotNetSdk.Value,
                MSBuildToolset.VisualStudio => NewestVisualStudio.Value,
                _ => throw new ArgumentOutOfRangeException(nameof(toolset), toolset, "Unknown MSBuild toolset."),
            };

    public string MSBuild =>
        Resolve(MSBuildDirectory, "MSBuild")
        ?? throw new FileNotFoundException($"MSBuild was not found under '{MSBuildDirectory}'.");

    public string VSTest =>
        VSTestDirectories
            .Select(directory => Resolve(directory, "vstest.console"))
            .WhereNotNull()
            .FirstOrDefault()
        ?? throw new FileNotFoundException($"VSTest was not found under {VSTestDirectories.Select(directory => $"'{directory}'").JoinWith(" or ")}.");

    IEnumerable<AbsolutePath> VSTestDirectories =>
        VisualStudioRoot is { } root
            ? [MSBuildDirectory, root / "Common7" / "IDE" / "CommonExtensions" / "Microsoft" / "TestWindow"]
            : [MSBuildDirectory];

    static MSBuildInstallation LocateDotNetSdk()
    {
        var sdk = MSBuildLocator.QueryVisualStudioInstances()
            .OrderByDescending(candidate => candidate.Version)
            .FirstOrDefault()
            ?? throw new InvalidOperationException("No .NET SDK was found.");

        return new(AbsolutePath.Parse(sdk.MSBuildPath), VisualStudioRoot: null);
    }

    static string? Resolve(AbsolutePath directory, string fileName)
    {
        var executable = directory / $"{fileName}.exe";
        var assembly = directory / $"{fileName}.dll";

        return executable.IsExistingFile ? executable.QuotedArgument()
            : assembly.IsExistingFile ? $"dotnet {assembly.QuotedArgument()}"
            : null;
    }
}

/// <summary>Finds the newest Visual Studio or Build Tools for Visual Studio installation that includes MSBuild.</summary>
static class VisualStudioInstallation
{
    const string Requirement = "Install Visual Studio or Build Tools for Visual Studio with the MSBuild component.";

    public static MSBuildInstallation Locate()
    {
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("Visual Studio's MSBuild toolset is only available on Windows.");

        var root = FindRoot(Do.ProgramFilesX86 / "Microsoft Visual Studio" / "Installer" / "vswhere.exe");
        return FromRoot(root, RuntimeInformation.OSArchitecture);
    }

    internal static AbsolutePath FindRoot(AbsolutePath vswhere) =>
        vswhere.IsExistingFile
            ? ParseRoot(Query(vswhere))
            : throw new FileNotFoundException($"The Visual Studio Installer's vswhere.exe was not found at '{vswhere}'. {Requirement}", vswhere);

    internal static AbsolutePath ParseRoot(string vswhereJson)
    {
        using var document = JsonDocument.Parse(vswhereJson);
        return document.RootElement.EnumerateArray()
            .Select(instance => instance.GetProperty("installationPath").GetString())
            .FirstOrDefault() is { } installationPath
            ? AbsolutePath.Parse(installationPath)
            : throw new InvalidOperationException($"No Visual Studio installation with MSBuild was found. {Requirement}");
    }

    internal static MSBuildInstallation FromRoot(AbsolutePath root, Architecture architecture) =>
        new(root / "MSBuild" / "Current" / "Bin" / (architecture == Architecture.Arm64 ? "arm64" : "amd64"), root);

    // Not Do.Exec: rendering a command is synchronous, and Do.Exec decodes output with the console code page,
    // which garbles the non-ASCII text in vswhere's UTF-8 JSON.
    static string Query(AbsolutePath vswhere)
    {
        // -products * includes Build Tools, which vswhere skips by default.
        var startInfo = new ProcessStartInfo(vswhere, ["-latest", "-products", "*", "-requires", "Microsoft.Component.MSBuild", "-format", "json", "-utf8"])
            {
                RedirectStandardOutput = true,
                StandardOutputEncoding = Encoding.UTF8,
            };
        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException($"Failed to start '{vswhere}'.");
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();

        return process.ExitCode == 0
            ? output
            : throw new InvalidOperationException($"'{vswhere}' failed with exit code {process.ExitCode}.");
    }
}
