# Contributing to Analytics

Authors and reviewers follow the [RiseOn revision 1 rules](https://github.com/riseongamestudio/upm/blob/3e7b6ad00d5cec42a6cc8aeae0413d229fa3d0d1/CONTRIBUTING.md). Launcher, lint, and release use the same immutable tooling SHA `3e7b6ad00d5cec42a6cc8aeae0413d229fa3d0d1`; update SHA and digest only after reviewing the tooling diff.

Use Python 3.11+, run `python tools/riseon.py bootstrap`, and install requirements from the returned path. The launcher verifies SHA/digest; an exact UPM clone can be supplied with `--tooling-root <clone-upm>`. Verify bootstrap in a fresh copy without cache and confirm the pin is public before accepting CI.

```text
python tools/riseon.py check --root . --worktree --repository riseongamestudio/Analytics
python tools/riseon.py check --root . --ref HEAD --repository riseongamestudio/Analytics
```

Record behavior and migration in `[Unreleased]`; check links, dependencies, C# BOM/CRLF/no final newline, and preserve existing GUIDs. Review Odin/no-Odin Editor/Android/iOS logs from a [fresh sandbox](https://github.com/riseongamestudio/upm/blob/3e7b6ad00d5cec42a6cc8aeae0413d229fa3d0d1/docs/sandbox.md); UI/native changes also need relevant images, interaction, build, or device evidence. Lint does not replace those checks.

Publishers follow the [release process](https://github.com/riseongamestudio/upm/blob/3e7b6ad00d5cec42a6cc8aeae0413d229fa3d0d1/docs/standards/release.md), commit code first, verify dependency closure, and dry-run before authorized remote actions. Lint reads the repository without secrets. Export-ignore excludes launcher, workflows, and tooling configuration from package archives.

## Current wave contract

Unity 6000.7.0f1 is the minimum supported Editor. Use the active package IDs and current Core/Bootstrap APIs. This breaking wave carries no aliases, old-layout migration or compatibility shims; Auth keeps its existing name.

The package's AI issue provider is read-only. Collect diagnostics through the installed Core AI tooling and review blocking issues in Project Settings. Collection does not apply catalog/key changes, start native services, fetch or push Remote Config, build content, or repair local ownership. Those actions remain explicit authoring operations. Analytics setup/catalog/validation now has typed headless actions; use its documented preview/execute transaction, never call native services to verify authoring. Analytics owns the aggregate `analytics` provider for its installed services; Remote Config uses `remoteconfig`; Localization uses `localization`.

The offline source check does not establish runtime, native, generator parity, registry dependency closure or release acceptance. Preserve red receipts and run only gates affected by changed inputs. Generator commands must use isolated process-local .NET home, temp and NuGet directories with ASP.NET certificate generation, global-tools PATH changes and telemetry disabled.
