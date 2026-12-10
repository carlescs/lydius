using Lydius.Api.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Lydius.Api.Live;

/// <summary>
/// The SignalR hub the dashboard listens on (ADR 0055). Clients only receive; they never call the server. Signed-in
/// users only (session cookie): every user sees every project (ADR 0015), so one audience is enough.
/// </summary>
[Authorize(Policy = LydiusAuthentication.UserPolicy)]
internal sealed class LiveHub : Hub
{
    public const string Path = "/api/live";
}
