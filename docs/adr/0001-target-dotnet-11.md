# 0001 — Target .NET 11

- Status: accepted
- Date: 2026-12-02

## Context

The plan called for .NET 10 (LTS). .NET 11 (STS) is the current release, and it is what the development environment ships with.

## Decision

Target `net11.0` for all projects. The SDK is pinned in `global.json` (`rollForward: latestFeature`) and the target framework is set once in `Directory.Build.props`.

## Consequences

- Newest language and library features (C# latest, EF Core 11, xUnit v3 on Microsoft.Testing.Platform).
- STS support window is shorter than LTS; plan to move to .NET 12 (LTS) when it ships. Changing `TargetFramework` in one file is the whole migration for the framework itself.
