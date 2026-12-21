# Progress — Werkwoorden

MVP = scaffold + US-01 … US-24. One pull request per user story, merged when CI is green.

> **Live (2026-12-21):** http://werkwoorden.runasp.net (MonsterASP.NET free plan, HTTP only for now; see `docs/DEPLOYMENT.md`).
>
> **Status (2026-12-15):** MVP is done; the findings of both external code reviews are fixed (#36 – #47 and #49 – #54, 326 tests).
>
> **Status (2026-12-14):** MVP is done. Every step was merged through its own pull request (#1 – #25) after a green CI run.

MVP final state: 211 tests, all green in CI. Current test count: see the latest section below.

| Step | Status | PR |
|------|--------|----|
| Scaffold: solution, projects, tests, CI | done | #1 |
| US-01 Verb table | done | #2 |
| US-02 Search by any form | done | #3 |
| US-03 Reference filters | done | #4 |
| US-04 Verb page | done | #5 |
| US-05 Theory | done | #6 |
| US-06 Choose a theme | done | #7 |
| US-07 Random set | done | #8 |
| US-08 Flip a card | done | #9 |
| US-09 Card toolbar | done | #10 |
| US-10 Self-check | done | #11 |
| US-11 Icon or translation | done | #12 |
| US-12 Kiezen task | done | #13 |
| US-13 Kiezen answer | done | #14 |
| US-14 Series result | done | #15 |
| US-15 Invullen input | done | #16 |
| US-16 Invullen check | done | #17 |
| US-17 Guest progress | done | #18 |
| US-18 Mastered verbs | done | #19 |
| US-19 Interface language | done | #20 |
| US-20 Translation language | done | #21 |
| US-21 Works on a phone | done | #22 |
| US-22 About and footer | done | #23 |
| US-23 Report a mistake | done | #24 |
| US-24 Content validation in the build | done | #25 |

## Refactoring after the MVP

| Step | What | PR |
|------|------|----|
| R1 | Fix: progress loaded twice could lose an answer; auto-next after leaving Kiezen | #29 |
| R2 | One code path for recorded answers | #30 |
| R3 | `ExercisePage` base: shared set loading for Kaarten, Kiezen, Invullen | #31 |
| R4 | Kiezen split into GapSentence, AnswerFeedback, TimerBar, KiezenSummary; delay from settings | #32 |
| R5 | `IExerciseGenerator` per mode, `Shuffled()`, filter parse helpers | #33 |
| R6 | `ContentData` record, DTOs in their own files | #34 |
| R7 | Service registration per area, footer from settings, explicit auxiliary in "Why?", `tools/i18n` | #35 |

## Fixes after the code review (2026-12-14)

An external review ("Werkwoorden — анализ кода") listed bugs B-01…B-13 and security notes S-01…S-08. They are fixed in groups F1…F6, one PR each.

| Step | What | PR | Tests |
|------|------|----|-------|
| F1 | B-01 large progress broke the connection; B-04 deep normalize of stored progress | #36 | 237 |
| F2 | B-02 two open tabs overwrote each other's progress | #37 | 243 |
| F3 | B-03 double clicks, B-07 seed in the address, B-10 keys with modifiers, B-13 small fixes | #38 | 247 |
| F4 | B-06 content checked at startup and /healthz, B-11 duplicate ids, B-12 strict enum names, S-01 safe theory Markdown | #39 | 268 |
| F5 | B-05 control characters in return addresses, S-02…S-08 hosting and security | #40 | 277 |
| F6 | B-08 realistic regularized forms, B-09 auxiliary distractors for verbs with hebben and zijn | #46 | 292 |
| F7 | Refactoring notes: verb list computed once and search after a pause, theme verbs cached, Markdown cached (F4), form labels in one class, `.editorconfig`, project file and DTO cleanup, `phone-check.py` arguments | #47 | 293 |

Not done on purpose (see D-99): the header points badge still opens a circuit on static pages; the content security policy still allows inline scripts; analyzers are not enforced in the build.

## Fixes after the second code review (2026-12-15)

A second external review ("Werkwoorden — глубокий анализ кода", commit b16717b) found N-01…N-09 and a few smaller notes. Fixed in groups G1…G5.

| Step | What | PR | Tests |
|------|------|----|-------|
| G1 | N-01 a reset could be undone by another tab; N-02 progress of a newer format or with one broken entry was wiped; N-04 non-ASCII return address gave 500 | #49 | 299 |
| G2 | N-03 search and filters no longer reload the page from the server; N-07 "Again" puts the new seed in the address | #50 | 300 |
| G3 | Integration tests of the whole site (headers, 404, seed redirect, language links, health check, error page); Data Protection keys on the volume; phone check in CI (informative) | #51, #52 | 313 |
| G4 | N-05 gap read by screen readers, N-06 NFC answers, N-08 theory links checked on the parsed text, N-09 file name in enum errors; one language list; placeholder test; strict level in addresses; one address per verb page | #53 | 325 |
| G5 | Content: 22 more plusquamperfectum sentences in Kiezen (4 → 26) and a first Invullen text with plusquamperfectum ("Te laat thuis", theme tijd); the auxiliary of a participle gap is read from the sentence | #54 | 326 |

Still open from the second review (see D-109): Flemish *ik ben gezeten / gestaan / gelegen* (D-11); sentences for the 48 verbs that have none and texts for the 77 verbs not in any text; an own deterministic random generator before group competitions; a page to read error reports, and `DateTimeOffset` in SQLite, before v2.

## Third analysis (2026-12-21)

Analyzers at `latest-all` (only style and naming findings in product code), every page and mode in all 7 languages in
Production mode (no console, network or server errors), code reading of the parts changed since the second review.
Fixed: progress lost after a refused write, deploy script paths on Windows (D-120). 332 tests.

## Code improvements (2026-12-21)

- The recommended .NET analyzers run in every build and in CI; a finding fails the build (D-121).
- Logging through source-generated `[LoggerMessage]` methods (D-121).
- Keyboard shortcuts are a reusable `KeyShortcuts` component; new seeds come from `VerbSetRequest.NewSeed()` (D-122).

Checked: every page and mode in all 7 languages in Production mode, Kiezen answered with the keyboard only. 334 tests.

## Next

v2, starting with US-25 (accounts). The site runs on MonsterASP.NET (D-118); before accounts:
- HTTPS for the site (MonsterASP's free certificate or a custom domain), then `Hosting__TrustAllProxies=true` or the proxy address (D-93) and `AllowedHosts=<the site's domain>`;
- Data Protection keys in a folder that survives deploys, e.g. `DataProtection__KeysPath=App_Data/keys` (D-104);
- decide on the open Dependabot PRs (major version updates of GitHub Actions).

Ideas for later (not bugs): keyboard shortcuts for Kaarten (space turns the card, arrows go on) with `KeyShortcuts`;
a deterministic random generator before group competitions (D-109); a CSP without `'unsafe-inline'` for scripts
(needs a nonce for Blazor's import map).
