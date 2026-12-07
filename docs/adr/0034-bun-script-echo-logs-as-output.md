# Bun's script echo logs as output

Bun writes `$ <command>` to stderr before each script it runs, including lifecycle scripts during install, add, and publish. Default Exec logging turned each echo into an error, and a CI error annotation. Bun commands that run scripts instead default their output logging to one that logs stderr lines starting with `$ `, ignoring color codes, at `Information`.

- Errors in logs and CI annotations come only from real failures.
- Captured output still records the echo as stderr, so `ReadText()` and the structured readers see only the script's stdout.
- The default is set on fresh commands like ADR 0018's volume defaults. An explicit `Log` replaces it, and `null` restores the plain default.

This is a narrow exception to ADR 0018's rule against parsing tool text for severity. It covers only a line Bun itself always generates and that is never a diagnostic. A script's own stderr that happens to start with `$ ` also logs as `Information`.

## Considered Options

- Record the echo as stdout in captured output: mixes it into `ReadText()`, breaking scripts whose output is parsed.
- Pass `--silent` by default: hides the command from logs, where it's useful context.
- A general hook for tool commands to classify output lines: more public API for one known case.
