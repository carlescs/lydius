# Coverage fixture

A small repository (`repo/`) and coverage reports for it (`reports/`), one per format Lydius reads, each written as
if the tests ran on another machine, so matching their paths to the repository is part of what the tests check.

| Report | Format | Paths as written | Expected |
| --- | --- | --- | --- |
| `reports/coverage.cobertura.xml` | Cobertura | `<source>/home/runner/work/app/app/src/</source>` + `Calc/Calculator.cs` | `src/Calc/Calculator.cs`: lines 7 (3 hits), 12 (2, branches 1/2), 13 (2), 15 (0), 18 (2), 23 (0, nested class): 4 of 6 covered. `Calc/Deleted.cs` matches no file. The `<methods>` lines are not counted twice. |
| `reports/lcov.info` | LCOV | `/builds/group/app/web/math.ts`, two records | `web/math.ts`: lines 2 (5), 5 (1, branches 1/2), 6 (0 + 2), 8 (0): 3 of 4 covered. |
| `reports/coverage.opencover.xml` | OpenCover | `C:\agent\_work\1\s\src\Calc\Calculator.cs` | `src/Calc/Calculator.cs`: lines 7 (1), 12 (1, branches 2/2), 15 (1), 20 (0, file from `FileRef`): 3 of 4 covered. The skipped module and method are left out. |

All three merged: `src/Calc/Calculator.cs` lines 7 (4), 12 (3, branches 2/2), 13, 15 (1), 18, 20 (0), 23 (0): 5 of 7 covered;
`web/math.ts` as above.

`.gitignore` here undoes the repository's `coverage*.xml` and `coverage*.info` rules for these files.
