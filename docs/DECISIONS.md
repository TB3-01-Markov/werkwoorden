# Decisions

Decisions taken during implementation where the design document (concept,
architecture, user stories, mock-ups) gave no answer. Newest at the bottom.

| # | Story | Decision | Why |
|---|-------|----------|-----|
| D-01 | Scaffold | Solution file is `Kofschip.slnx` (the .NET 10 default format). | Default of `dotnet new sln` in .NET 10. |
| D-02 | Scaffold | `TreatWarningsAsErrors` is on for all projects (`Directory.Build.props`). | Keeps the codebase clean from day one; CI fails on new warnings. |
| D-03 | Scaffold | The SDK is pinned with `global.json` (10.0.100, `latestFeature` roll-forward); CI reads the same file. | Local build and CI use the same SDK band. |
| D-04 | Scaffold | Code, comments, commits and docs are in English; the UI is localized later (US-19). | As requested. |
| D-05 | Scaffold | The test project pins `Microsoft.Extensions.Validation` 10.0.16. | bUnit pulls 10.0.13 transitively, which has a known high-severity advisory (NU1903 fails the build with warnings-as-errors). |
| D-06 | Scaffold | The empty repository has no `main` yet, so the very first commit (`Initial commit`, empty) has to exist on `main` before any PR can target it. Everything else goes through PRs. | A pull request needs a base branch. |
