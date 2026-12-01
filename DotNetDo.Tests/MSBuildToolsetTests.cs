using System.Runtime.InteropServices;
using System.Text.Json;
using Xunit;

namespace DotNetDo.Tests;

public sealed class MSBuildToolsetTests
{
    [Fact]
    public void Default_toolset_runs_the_dotnet_SDK()
    {
        var msbuild = Tools.MSBuild.ToString();
        var vstest = Tools.VSTest.ToString();

        Assert.Matches("""^(dotnet )?"?.+[/\\]sdk[/\\][^/\\]+[/\\]MSBuild\.(dll|exe)"? """, msbuild);
        Assert.Matches("""^(dotnet )?"?.+[/\\]sdk[/\\][^/\\]+[/\\]vstest\.console\.(dll|exe)"?$""", vstest);
    }

    [Fact]
    public void Visual_Studio_toolset_off_Windows_is_unsupported()
    {
        if (OperatingSystem.IsWindows())
            return;

        var sut = Tools.MSBuild with { Toolset = MSBuildToolset.VisualStudio };

        Assert.Throws<PlatformNotSupportedException>(() => sut.ToString());
    }

    [Fact]
    public void Visual_Studio_lookup_without_vswhere_names_the_requirement()
    {
        var vswhere = Do.CreateTempDirectory("dotnetdo-vswhere-") / "vswhere.exe";
        try
        {
            var result = Assert.Throws<FileNotFoundException>(() => VisualStudioInstallation.FindRoot(vswhere));

            Assert.Contains("Visual Studio or Build Tools for Visual Studio with the MSBuild component", result.Message);
        }
        finally
        {
            vswhere.Parent.Delete();
        }
    }

    [Fact]
    public void Visual_Studio_lookup_reads_the_installation_path_from_vswhere_JSON()
    {
        var installationPath = AbsolutePath.Parse(Path.Combine(Path.GetTempPath(), "Microsoft Visual Studio", "18", "BuildTools"));
        var vswhereJson = $$"""
            [
              {
                "instanceId": "b391c7b5",
                "installationName": "VisualStudio/18.12.1+12412.261",
                "installationPath": {{JsonSerializer.Serialize(installationPath.ToString())}},
                "installationVersion": "18.12.12412.261",
                "productId": "Microsoft.VisualStudio.Product.BuildTools",
                "displayName": "Visual Studio Build Tools 2026",
                "catalog": { "productDisplayVersion": "18.12.1" }
              }
            ]
            """;

        var result = VisualStudioInstallation.ParseRoot(vswhereJson);

        Assert.Equal(installationPath, result);
    }

    [Fact]
    public void Visual_Studio_lookup_without_an_installation_names_the_requirement()
    {
        var result = Assert.Throws<InvalidOperationException>(() => VisualStudioInstallation.ParseRoot("[]"));

        Assert.Contains("Visual Studio or Build Tools for Visual Studio with the MSBuild component", result.Message);
    }

    [Theory]
    [InlineData(Architecture.X64, "amd64")]
    [InlineData(Architecture.Arm64, "arm64")]
    public void Visual_Studio_installation_runs_its_native_MSBuild_and_TestWindow_VSTest(Architecture architecture, string binDirectoryName)
    {
        var root = Do.CreateTempDirectory("dotnetdo-visual-studio-");
        try
        {
            var msbuild = CreateFile(root / "MSBuild" / "Current" / "Bin" / binDirectoryName / "MSBuild.exe");
            var vstest = CreateFile(root / "Common7" / "IDE" / "CommonExtensions" / "Microsoft" / "TestWindow" / "vstest.console.exe");

            var sut = VisualStudioInstallation.FromRoot(root, architecture);

            Assert.Equal(msbuild.QuotedArgument(), sut.MSBuild);
            Assert.Equal(vstest.QuotedArgument(), sut.VSTest);
        }
        finally
        {
            root.Delete();
        }
    }

    static AbsolutePath CreateFile(AbsolutePath path)
    {
        Directory.CreateDirectory(path.Parent);
        File.WriteAllText(path, "");
        return path;
    }
}
