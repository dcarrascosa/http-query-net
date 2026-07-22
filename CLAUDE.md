# CLAUDE.md

Guidance for AI assistants (and humans) working in this repository.

## Project

`http-query-net` — an **educational, runnable demo** of the HTTP `QUERY` method in
.NET 10. The goal is didactic: the code, the docs, and the **git history itself**
should teach *why* `QUERY` exists and *how* to use it from both the server and the
client side in modern .NET.

## Hard rules

### Commits & Pull Requests — NO authoring / attribution
- **Never** add a `Co-Authored-By:` trailer to commits.
- **Never** add "Generated with Claude Code", "🤖", or any tool-attribution
  footer to commit messages or PR descriptions.
- Commits are authored solely by the human git identity configured on the machine.
- This is also enforced via `.claude/settings.json` (`includeCoAuthoredBy: false`),
  but treat it as a rule regardless of tooling.

### Commit style
- **Atomic commits that tell a story.** Each commit compiles, does one thing, and
  reads like a chapter of a tutorial when viewed with `git log`.
- Conventional Commits format: `type(scope): summary` (e.g. `feat(api): ...`).
- Imperative mood, concise subject, body only when it adds teaching value.

## Tech stack
- **.NET 10** (SDK 10.0.x). C# with nullable reference types enabled.
- **ASP.NET Core Minimal API** for the server. Uses `HttpMethods.Query`
  (first-class in ASP.NET Core 10) rather than the magic string `"QUERY"`.
- **HttpClient** with `HttpMethod.Query` (first-class in .NET 10) on the client.
- **.NET Aspire** (13.x) for local orchestration + dashboard.
- **xUnit** + `WebApplicationFactory` for integration tests.
- Static **HTML + vanilla JS** playground served by the API (uses `fetch` with
  `method: 'QUERY'`).

## Conventions
- `src/` for shippable projects, `tests/` for test projects.
- Shared DTOs live in `HttpQueryDemo.Contracts`.
- Keep dependencies minimal; prefer framework-provided APIs so the demo stays
  focused on the HTTP verb, not on libraries.
- Common build settings live in `Directory.Build.props`.

## Build & run
```bash
dotnet build
dotnet run --project src/HttpQueryDemo.AppHost   # full experience via Aspire
dotnet test
```
