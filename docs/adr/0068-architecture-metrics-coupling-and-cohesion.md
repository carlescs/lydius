# 0068 — Architecture metrics: coupling and cohesion

Date: 2026-12-13
Status: Accepted (the dashboard charts were revised in ADR 0071)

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
4. **Threshold rules** (Group `Architecture`, configurable `max` parameter, off by default: the server or a project turns them on, ADR 0069):
   - `csharp/high-coupling` and `typescript/high-coupling` (default `max = 25` for `Ce`).
   - `csharp/low-cohesion` and `typescript/low-cohesion` (default `max = 1` for `LCOM4`).

## Reading the rules

- **Efferent coupling (`Ce`)** is a count of distinct collaborators, so it grows with every type (or, in TypeScript, imported name) a declaration touches. A high `Ce` does not mean bad dependencies, only many of them: the type knows about a lot of the system and changes whenever any of it does.
  - C# counts every type the declaration names: base types, attributes, fields, signatures, locals, `new`, static members and extension-method classes (`Enumerable`). Framework types count; keyword types (`string`, `int`, `object`), type parameters and the type itself do not. A generic type counts its definition and its arguments separately (`List<Order>` is `List<T>` and `Order`). What a nested type uses inside its own body belongs to the nested type.
  - TypeScript has no type information (ADR 0043), so it counts the distinct *imported names* a declaration uses (types, functions, constants and decorators: an Angular component's `Component`, `inject`, `signal` and every entry of its `imports` array count), plus other type names it mentions (local and global types such as `HTMLElement`) and classes it creates with `new`. A short list of built-ins (`Promise`, `Map`, `Partial`, `console`, ...) is left out. The two languages' numbers are therefore not directly comparable.
- **`LCOM4`** counts groups of methods: two methods are in the same group when they use a common field (C#: field, auto-property or primary-constructor parameter, which in a record is also its positional property; TypeScript: field or constructor parameter property read through `this`) or one calls the other, generic methods included. In C#, properties with a body take part like methods when they use such state or another member, so a field read through a property connects the methods that use either; a property that uses neither (a constant) is left out. In TypeScript, getters and setters are methods. `1` is one cohesive whole; `2` or more means separate groups that could be separate types. Constructors are left out, and a type without methods or without fields scores `0` and is never reported. The default `max = 1` reports every type with two groups or more.

## Known limitations

Both metrics are computed per declaration from syntax (plus the semantic model in C#), so some cohesive types read as split. Each of these makes `LCOM4` too high:

- C#: static members are measured with the instance ones, so a static helper nothing calls, or a static class of independent functions, is one group per method.
- C#: overrides and interface implementations that use no field (`ToString()`, `Dispose()`) are groups of their own.
- C#: `partial` types are measured one declaration at a time.
- TypeScript: arrow-function fields (`handler = () => ...`) are fields, not methods, so what they use does not join them to other methods; static members reached through the class name are not seen; a parameter property with only `readonly` is not counted as a field.
- Angular components, whose methods are tied together by the template rather than by shared fields, often score `2` or more.

Projects that hit these can raise `max` or turn the rule off in the project's rules.
