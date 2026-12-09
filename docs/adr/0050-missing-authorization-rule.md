# 0050 — Endpoints without authorization

Status: accepted (M5). Follows ADR 0049.

## Context

Broken access control (OWASP A01) most often comes down to an endpoint nobody remembered to protect: a new admin
action without `[Authorize]`, or a Minimal API endpoint mapped outside its protected group. Whether an endpoint without
an attribute is open depends on what the app turns on by default: a fallback policy protects every endpoint without
authorization metadata, a global `AuthorizeFilter` protects every controller, and `RequireAuthorization()` on
`MapControllers()` or on a route group protects what it maps. That setup lives in `Program.cs`, while rules see one
file at a time.

## Decision

- **`csharp/missing-authorization` (Medium, CWE-862).** It reports controller actions, Razor page models and Minimal API
  endpoints (`MapGet`, `MapPost`, `MapPut`, `MapDelete`, `MapPatch`, `MapMethods`, `Map`, `MapFallback` with a route
  pattern) that say nothing about access: no `[Authorize]` or `[AllowAnonymous]` on the action, the class or a base
  class, and no `RequireAuthorization()` or `AllowAnonymous()` on the endpoint or a group it is mapped on. Explicit
  `[AllowAnonymous]` and `AllowAnonymous()` mark public endpoints, so a public sign-in page is one attribute away from
  quiet. Attributes built on `AuthorizeAttribute`, or named for authorization (`[ApiKeyAuth]`), count as protection.
  `WithMetadata(new AuthorizeAttribute())` does too.
- **App-wide defaults are read from the whole compilation**, once per compilation (`ConditionalWeakTable`), as the
  rule's `SemanticModel` gives it:
  - a fallback policy (`FallbackPolicy = …` or `SetFallbackPolicy(…)`, not `null`) protects everything: no findings;
  - a global `AuthorizeFilter` (`Filters.Add(new AuthorizeFilter(…))`) or `RequireAuthorization()` chained on
    `MapControllers`, `MapControllerRoute`, `MapDefaultControllerRoute` or `MapAreaControllerRoute` protects
    controllers;
  - `RequireAuthorization()` on `MapRazorPages()` or any `AuthorizeFolder`/`AuthorizePage` convention protects pages;
  - apps that never call `AddAuthentication`, `AddAuthorization`, `AddAuthorizationBuilder`, `AddIdentity*`,
    `AddJwtBearer`, Microsoft Identity Web or `RequireAuthorization`, and use no `[Authorize]`, get no findings: they
    are public, or protect themselves in ways the rule cannot see (`UseAuthorization()` alone is in every template, so
    it does not count).
- **Groups are followed** through locals (`var admin = app.MapGroup("/admin").RequireAuthorization()`, also
  `admin.RequireAuthorization();` later), nested `MapGroup`s, chains, and into the methods that map endpoints on a
  parameter (`public static IEndpointRouteBuilder MapAdminEndpoints(this IEndpointRouteBuilder api)`): every call of
  that method in the compilation must pass a protected group. A call that passes the app itself, or an unprotected
  group, makes the endpoints open. When no call is found, or the builder is a field or property, the rule cannot tell
  and says nothing. Calls are indexed by name once per compilation.
- **One finding per controller** when none of its actions says anything (on the base list, so the fingerprint stays
  put), and one per action when only some do: those are the likeliest mistakes.
- **Lydius's own API states its access.** Its public endpoints (`/api/info`, `/api/setup/admin`, `/api/auth/session`,
  `sign-in`, `sign-out`, the passkey sign-in steps and the SPA's 404 fallbacks) now call `.AllowAnonymous()`. Behaviour
  does not change: there is no fallback policy, and none of them is in a protected group.

## Consequences

- Precision rests on seeing the setup: an app whose `Program.cs` is in another project than its controllers (a
  shared startup library) can get findings the fallback policy would have prevented; it turns the rule off, or adds
  the attributes.
- Endpoints protected only by endpoint filters, middleware or custom conventions are reported; `[AllowAnonymous]`
  would be wrong there, so such projects allow the line or turn the rule off.
- Inherited actions of an abstract base controller are not reported (only actions declared in concrete classes).
