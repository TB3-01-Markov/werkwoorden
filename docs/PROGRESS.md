# Progress

MVP = scaffold + US-01 … US-24. One pull request per user story, merged when CI is green.

> **Status (2026-12-14):** all steps are built and tested locally as a chain of branches
> (each branch = previous one + one story). The GitHub repository was still empty, so no pull
> request could be opened yet: a PR needs a `main` branch to target, and pushing directly to `main`
> is not allowed. As soon as `main` exists, the branches are pushed and merged one PR at a time
> in the order below.

Local checks for every step: `dotnet build` (warnings as errors) and `dotnet test` — the same steps as CI.
Final state: 211 tests, all green.

| Step | Status | Branch |
|------|--------|----|
| Scaffold: solution, projects, tests, CI | done | chore/scaffold |
| US-01 Verb table | done | feature/us-01-verb-table |
| US-02 Search by any form | done | feature/us-02-search |
| US-03 Reference filters | done | feature/us-03-filters |
| US-04 Verb page | done | feature/us-04-verb-page |
| US-05 Theory | done | feature/us-05-theory |
| US-06 Choose a theme | done | feature/us-06-themes |
| US-07 Random set | done | feature/us-07-random |
| US-08 Flip a card | done | feature/us-08-flip-card |
| US-09 Card toolbar | done | feature/us-09-card-toolbar |
| US-10 Self-check | done | feature/us-10-self-check |
| US-11 Icon or translation | done | feature/us-11-icon-or-translation |
| US-12 Kiezen task | done | feature/us-12-kiezen |
| US-13 Kiezen answer | done | feature/us-13-kiezen-answer |
| US-14 Series result | done | feature/us-14-series-result |
| US-15 Invullen input | done | feature/us-15-invullen-input |
| US-16 Invullen check | done | feature/us-16-invullen-check |
| US-17 Guest progress | done | feature/us-17-guest-progress |
| US-18 Mastered verbs | done | feature/us-18-mastered |
| US-19 Interface language | done | feature/us-19-interface-language |
| US-20 Translation language | done | feature/us-20-translation-language |
| US-21 Works on a phone | done | feature/us-21-phone |
| US-22 About and footer | done | feature/us-22-about |
| US-23 Report a mistake | done | feature/us-23-report |
| US-24 Content validation in the build | done | feature/us-24-content-validation |

## Next

MVP (US-01 … US-24) is built. Next: open the pull requests on GitHub as soon as `main` exists (see the note at the top), then v2 starting with US-25 (accounts).
