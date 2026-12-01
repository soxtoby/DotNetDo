# .NET commands share a settable build configuration

`dotnet pack` defaults to `Release` while `dotnet build` and `dotnet test` default to `Debug`, so leaving local builds to native defaults made build and pack disagree. .NET commands instead always pass `Tools.DotNet.Configuration`, a settable process default that starts as `Debug` locally and `Release` in CI.

- A local build followed by a `--no-build` pack or test finds its outputs.
- Scripts override the configuration once instead of on every command, and read it to locate outputs.
- Commands snapshot it when created, like `Logging.Level`.

MSBuild seeds its `Configuration` property from the same locality default but does not read the .NET setting, since it is a single command that can be configured directly.

## Considered Options

- Native defaults locally: `dotnet build` and `dotnet pack` disagree.
- A universal `Do.Configuration`: implies one build mode across tool families, but settings like Node's `NODE_ENV` change installs and tests rather than selecting outputs.
- A built-in `configuration` task parameter: every task would get a parameter that static task help and completion must discover.
