# Licensing

Lydius uses two licenses (ADR 0074).

| Part | License | Paths |
| --- | --- | --- |
| The CLI and everything it runs: the domain model, the plugin SDK, analyzers, built-in rules and coverage readers | [Apache-2.0](LICENSE-APACHE) | `src/Lydius.Cli`, `src/Lydius.Core`, `src/Lydius.Plugins`, `src/Lydius.Coverage`, `src/Lydius.Analyzers.*`, `src/Lydius.Rules.*` |
| Everything else: the server (API, worker, data), the dashboard, tests, scripts, deployment files, docs and the website | [AGPL-3.0-only](LICENSE) | `src/Lydius.Api`, `src/Lydius.Worker`, `src/Lydius.Data`, `web/`, and every path not listed above |

What this means:

- **Running the CLI in your CI**, including on proprietary code, puts no obligation on your code. The CLI and its libraries are Apache-2.0.
- **Writing a rule plugin** against `Lydius.Plugins` and `Lydius.Core` is under Apache-2.0. You may license your plugin however you like.
- **Self-hosting the server** for your own team is free under the AGPL. If you modify the server and let others use it over a network, section 13 of the AGPL requires you to offer those users the modified source.

NuGet packages state their license in their metadata (`PackageLicenseExpression` in `Directory.Build.props`).

## Contributions

Unless stated otherwise, a contribution is licensed under the license of the files it changes (inbound = outbound).
