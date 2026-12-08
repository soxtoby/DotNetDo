# Bun's status lines log as output

Bun writes two status lines to stderr: `$ <command>` before each script it runs, including lifecycle scripts during install, add, and publish, and `bun check`'s `✓ No type errors …` summary when a check passes. Default Exec logging turned each into an error, and a CI error annotation. Bun commands that run scripts instead default their output logging to one that logs stderr lines starting with `$ ` or `<mark> No type errors `, ignoring color codes, at `Information`.

- Errors in logs and CI annotations come only from real failures.
- Captured output still records the lines as stderr, so `ReadText()` and the structured readers see only the script's stdout.
- The default is set on fresh commands like ADR 0018's volume defaults. An explicit `Log` replaces it, and `null` restores the plain default.
- The check mark is matched loosely, because stderr is decoded with the console's code page.

This is a narrow exception to ADR 0018's rule against parsing tool text for severity. It covers only lines Bun itself always generates and that are never diagnostics. `bun check`'s failure summary still logs as an error. A script's own stderr that happens to start the same way also logs as `Information`.

## Considered Options

- Record the lines as stdout in captured output: mixes them into `ReadText()`, breaking scripts whose output is parsed.
- Pass `--silent` by default: hides the command from logs, where it's useful context.
- A general hook for tool commands to classify output lines: more public API for a few known cases.
- A `bun check` command with its own logging: misses `bun check` run from package scripts.
