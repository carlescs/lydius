# 0068 — Architecture metrics: coupling and cohesion

Date: 2026-12-13
Status: Accepted

## Context

Lydius already measures method-level cyclomatic and cognitive complexity via plugin rules (`csharp/cyclomatic-complexity`, `csharp/cognitive-complexity`), but has no visibility into structural architecture health — how tightly coupled types and modules are, or how cohesive classes are.

## Decision

Add first-class **coupling and cohesion** metrics across both **C#** (Roslyn) and **TypeScript/JavaScript** (tree-sitter), at both **type** and **module/namespace** granularity, complemented by configurable threshold rules:

1. **Metrics computed during `lydius scan`**:
   - **Type level** (`UploadedTypeMetrics`):
     - **Efferent Coupling (`Ce`)**: distinct non-primitive types referenced by a type.
     - **Afferent Coupling (`Ca`)**: distinct workspace types that depend on this type.
     - **Instability (`I`)**: `Ce / (Ca + Ce)` (`0.0` when `Ca + Ce == 0`).
     - **Cohesion (`LCOM4`)**: number of connected components among non-constructor methods sharing fields/auto-properties or calling each other (`0` when no methods or no fields, `1` when cohesive, `>1` when a type has multiple responsibilities).
   - **Module / namespace level** (`UploadedModuleMetrics` — C# namespaces and TS/JS directories):
     - **Afferent Coupling (`Ca`)** and **Efferent Coupling (`Ce`)** across module boundaries.
     - **Instability (`I`)** = `Ce / (Ca + Ce)`.
     - **Abstractness (`A`)** = `AbstractTypes / TotalTypes`.
     - **Distance from Main Sequence (`D`)** = `|A + I - 1|`.
2. **Storage & API**:
   - `AnalysisUploadRequest` gains an optional `ArchitectureMetrics` payload (`UploadedArchitectureMetrics`).
   - `Analysis` stores summary columns (`ArchitectureModuleCount`, `ArchitectureTypeCount`, `ArchitectureAvgInstability`, `ArchitectureAvgDistance`, `ArchitectureMaxDistance`, `ArchitectureMaxCoupling`, `ArchitectureMaxLcom4`, `ArchitectureLowCohesionTypes`) and references a content-addressed `ContentBlob` (`ArchitectureMetricsHash`) for the full module/type JSON.
   - `GET /api/analyses/{id}/architecture` returns the summary, modules, and filtered/sorted/paged types.
3. **Dashboard**:
   - Analyses with architecture metrics show an **Architecture** tab (`app-architecture-tab`) with summary tiles, filters, a Modules table, and a paginated Types table.
4. **Threshold rules** (Group `Architecture`, configurable `max` parameter):
   - `csharp/high-coupling` and `typescript/high-coupling` (default `max = 25` for `Ce`).
   - `csharp/low-cohesion` and `typescript/low-cohesion` (default `max = 1` for `LCOM4`).
