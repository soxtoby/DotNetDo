using Xunit;

namespace DotNetDo.Tests;

[Collection("DotNet configuration")]
public sealed class DotNetConfigurationTests
{
    [Fact]
    public void DotNet_Configuration_set_applies_to_commands_created_afterward()
    {
        WithConfiguration("Staging", () =>
            {
                Assert.Equal("Staging", Tools.DotNet.Build.Configuration);
                Assert.Equal("Staging", Tools.DotNet.Clean.Configuration);
                Assert.Equal("Staging", Tools.DotNet.Pack.Configuration);
                Assert.Equal("Staging", Tools.DotNet.Publish.Configuration);
                Assert.Equal("Staging", Tools.DotNet.Test.Configuration);
                Assert.Equal("Staging", Tools.DotNet.Watch.Configuration);
                Assert.Contains("--configuration Staging", Tools.DotNet.Pack.ToString());
            });
    }

    [Fact]
    public void DotNet_Configuration_set_leaves_existing_commands_unchanged()
    {
        var original = Tools.DotNet.Configuration;
        var sut = Tools.DotNet.Build;

        WithConfiguration("Staging", () => Assert.Equal(original, sut.Configuration));
    }

    [Fact]
    public void DotNet_Configuration_set_does_not_apply_to_MSBuild()
    {
        var original = Tools.DotNet.Configuration;

        WithConfiguration("Staging", () => Assert.Equal(original, Tools.MSBuild.Properties["Configuration"]));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void DotNet_Configuration_set_to_blank_value_throws(string? configuration)
    {
        Assert.ThrowsAny<ArgumentException>(() => Tools.DotNet.Configuration = configuration!);
    }

    static void WithConfiguration(string configuration, Action action)
    {
        var original = Tools.DotNet.Configuration;
        try
        {
            Tools.DotNet.Configuration = configuration;
            action();
        }
        finally
        {
            Tools.DotNet.Configuration = original;
        }
    }
}

[CollectionDefinition("DotNet configuration", DisableParallelization = true)]
public sealed class DotNetConfigurationCollection { }
