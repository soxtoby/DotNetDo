namespace DotNetDo;

/// <summary>Builds selected applications and copies each one, with its dependencies, to a folder ready for deployment.</summary>
/// <remarks>
/// <c>dotnet publish</c> on its own defaults to the <c>Release</c> configuration, but this command passes
/// <see cref="Tools.DotNet.Configuration"/>, so it publishes <c>Debug</c> locally unless configured otherwise. A publish with
/// <see cref="NoBuild"/> then finds the outputs of an earlier <see cref="Tools.DotNet.Build"/>.
/// <para>
/// Set <see cref="DotNetTargetCommand.Targets"/> to the application's project when setting
/// <see cref="DotNetBuildOptionsCommand.Output"/>. Publishing the whole solution to one output directory copies every
/// project's files into it.
/// </para>
/// <para>
/// Set publish-specific MSBuild properties, such as <c>PublishSingleFile</c>, <c>PublishTrimmed</c>, or
/// <c>PublishReadyToRun</c>, through <see cref="DotNetBuildOptionsCommand.Properties"/>.
/// </para>
/// </remarks>
public sealed record DotNetPublish : DotNetBuildOptionsCommand
{
    /// <summary>Sets the version of the published application.</summary>
    public string? Version { get; init; }
    /// <summary>Publishes only the specified target framework, which must exist in the project.</summary>
    public string? Framework { get; init; }
    /// <summary>Skips building and restoring before publishing; build outputs must already exist.</summary>
    public bool NoBuild { get; init; }
    /// <summary>Bundles the .NET runtime when <see langword="true"/>, or relies on an installed runtime when <see langword="false"/>; <see langword="null"/> leaves project defaults unchanged.</summary>
    public bool? SelfContained { get; init; }
    /// <summary>Shorthand target architecture combined with the default runtime identifier.</summary>
    public string? Architecture { get; init; }
    /// <summary>Shorthand target operating system combined with the default runtime identifier.</summary>
    public string? OperatingSystem { get; init; }
    /// <summary>Target manifest files listing packages to leave out of the published output because the target environment already provides them.</summary>
    public IReadOnlyList<string> Manifests { get; init => field = value.ToArray(); } = [];

    /// <inheritdoc />
    protected override IReadOnlyList<string?> CommandParts =>
        [
            "dotnet publish",
            .. BuildParts,
            Arg("--framework", Framework),
            Arg("--no-build", NoBuild),
            Arg("--self-contained", "--no-self-contained", SelfContained),
            Arg("--arch", Architecture),
            Arg("--os", OperatingSystem),
            Args("--manifest", Manifests, " --manifest "),
            .. MSBuildPropertyParts(
                Version,
                renderVersion: true,
                ("TargetFramework", Framework),
                ("SelfContained", SelfContained)),
        ];
}
