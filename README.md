# Werkwoorden — Dutch verb trainer

Werkwoorden is a web trainer for Dutch verbs: past tenses (imperfectum, perfectum,
plusquamperfectum), irregular verbs and the most frequent verbs. It works on a
laptop and on a phone; no account is needed.

Sister project of [de-het-woorden](https://github.com/TB3-01-Markov/de-het-woorden).

## Stack

- .NET 10, Blazor Web App (static SSR + Interactive Server for exercises)
- Content (verbs, themes, sentences, texts, theory) in JSON/Markdown files in the repo,
  loaded into memory at startup and validated by tests
- SQLite + EF Core for user data
- xUnit + bUnit, GitHub Actions

## Solution layout

```
src/
  Werkwoorden.Domain/          models and pure logic, no packages
  Werkwoorden.Content/         JSON content and loader/validator
  Werkwoorden.Infrastructure/  EF Core, SQLite
  Werkwoorden.Web/             Blazor Web App
tests/
  Werkwoorden.Tests/           Domain/, Content/, Components/ (bUnit)
```

Dependencies go one way: Domain depends on nothing; Content and Infrastructure
depend only on Domain; Web puts everything together.

## Run locally

```bash
dotnet run --project src/Werkwoorden.Web
dotnet test
```

## Interface texts

All interface strings are in `tools/i18n/strings.json` (key → nl, en, fr, de, es, ru, uk).
After editing it, run `python3 tools/i18n/gen-resx.py` to regenerate the `.resx` files;
a test fails if they are out of date.

## Docs

- [docs/PROGRESS.md](docs/PROGRESS.md) — what is done and what is next
- [docs/DECISIONS.md](docs/DECISIONS.md) — decisions not covered by the design document

Developed by Kostiantyn Markov with the help of Claude.
