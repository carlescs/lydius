# Lydius.Analyzers.CSharp

The Roslyn host for C# rules. `ProjectLoader` opens the repository's solution (or projects) with
MSBuild for full type information, and falls back to compiling the files against the .NET framework
when MSBuild cannot load them. `CSharpAnalyzer` runs the `ICSharpRule`s it is given; the rules come
from plugins (ADR 0040), the built-in ones from `src/Lydius.Rules.CSharp` (see its README for the list).
See `docs/adr/0008-csharp-sast.md` for the host's design.

It also reports the compiler's own errors and warnings as `compiler/<id>` issues (`CompilerFindings`), for projects
that loaded with everything their build has. See `docs/adr/0081-compiler-diagnostics.md`.
