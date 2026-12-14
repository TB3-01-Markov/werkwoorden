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
| D-07 | US-01 | MVP starts with 181 verbs: the common irregular verbs plus frequent regular verbs, chosen so that each of the 22 themes has at least 8 verbs. | Concept: "all irregular + most frequent regular"; the exact list is left open. More verbs can be added as data only. |
| D-08 | US-01 | `frequencyRank` is an approximate rank (author's estimate, 1 = most frequent), not yet taken from SUBTLEX-NL. | The SUBTLEX-NL licence still has to be checked (concept). Ranks can be replaced later without code changes. |
| D-09 | US-01 | `zullen` is not in the reference. | It has no participle, so it cannot have all forms the validator requires. |
| D-10 | US-01 | Verb type values: `weak` (follows ’t kofschip), `strong` (irregular, including suppletive verbs like zijn, hebben, brengen) and `mixed` (one part weak, one part strong: lachen–lachte–gelachen, vragen–vroeg–gevraagd). | Matches "правильный / неправильный / смешанный" in the concept and `"type": "strong"` in the architecture example. |
| D-11 | US-01 | staan, zitten, liggen use `hebben` (standard Dutch of the Netherlands). | One standard is needed for automatic checking; Flemish "is gestaan" can be added later as an alternative answer. |
| D-12 | US-01 | Reflexive verbs are keyed by the verb itself (`vergissen`, `aankleden`) with `"reflexive": true` and shown as "zich vergissen". | The verb page URL stays `/werkwoorden/vergissen`. |
| D-13 | US-01 | Icon for hebben is a square, for zijn a diamond; colours as in the mock-ups (blue / pink). | "Colour and icon, not only colour". |
| D-14 | US-01 | On screens ≤ 720 px every table row is shown as a card with labels, so the reference never scrolls sideways. | US-01: "readable on a phone without horizontal scrolling". |
| D-15 | US-01 | Icons are OpenMoji 17.0 colour SVGs; only the 91 icons in use are copied to `wwwroot/icons/`. Verbs without a fitting icon have `"icon": null`. | Open icon set chosen in the concept; keeps the repo small. Attribution (CC BY-SA 4.0) goes on /over (US-22). |
| D-16 | US-01 | Until US-19/US-20 the interface text is English and the translation language is English. | Localization is its own story. |
| D-17 | US-02 | Search matches a form exactly or by prefix ("lie" already shows lopen); exact form matches are listed first, then prefix matches, then translations; inside a group by frequency. Translations in all six languages are searched, whatever language is selected. | Results update while typing, so prefix matching gives useful results before the word is complete. |
| D-18 | US-02 | `TextNormalizer.Fold` (lower case, collapsed spaces, diacritics removed) lives in Domain and is reused by answer checking. | Same rules for search and for the trema check in AnswerChecker. |
| D-19 | US-03 | Filter URL keys are Dutch, like the page addresses: `thema`, `type` (`regelmatig` / `onregelmatig` / `gemengd`), `hulp` (`hebben` / `zijn`), `scheidbaar=1`, `niveau`, `top` (50/100/200), and `q` for the search text. | Architecture uses Dutch addresses and `?thema=…&niveau=…`. |
| D-20 | US-03 | The level filter means "up to this level" (A2 = A1 + A2). The hulp filter keeps verbs that *can* take that auxiliary (lopen appears under both). | A learner at A2 also needs A1 verbs; lopen really is used with both. |
| D-21 | US-03 | "Learn this set" passes the filter itself to Kaarten/Kiezen (`/kaarten?thema=…`). With a search text it passes the explicit verb list (`?ww=lopen,gaan`). | Short, readable links; the same keys are used by the set picker (US-06/07). |
| D-22 | US-04 | The verb page is statically rendered and uses `NavigationManager.NotFound()` for unknown verbs, so the response is a real HTTP 404. The shared 404 page has a search form (GET `/werkwoorden?q=…`), so every 404 offers search. | Static pages per architecture; a 404 status matters for search engines. |
| D-23 | US-04 | The example sentence highlights the imperfectum form (and the separable prefix). | US-05 asks for highlighted forms in theory examples; the same component is reused. |
| D-24 | US-05 | Theory has six sections with stable slugs: `tijden`, `kofschip`, `hebben-of-zijn`, `onregelmatige-werkwoorden`, `scheidbare-werkwoorden`, `modale-werkwoorden`. Sub-topics have fixed anchors (`{#z-en-v}`, `{#meervoud}`, `{#deelwoord}` …) that are the same in every language, so "Why?" can link to `/uitleg/kofschip#z-en-v`. | US-05: every section has its own address; "Why?" leads straight there. |
| D-25 | US-05 | Theory is Markdown with a small front matter. Dutch: `title`, `order`, `version`. Translations: `title`, `source-version`, `reviewed-by` (`ai` / `human`). Marked forms use `==…==`, wrong forms `~~…~~`. Raw HTML is disabled. | Architecture: version of the Dutch source and reviewer in each translation file. |
| D-26 | US-05 | A translation is shown only if its `source-version` equals the current Dutch `version`; otherwise the page shows Dutch only (and the content test in US-24 fails). | Never show a translation of an older text. |
| D-27 | US-05 | The "Translate" button is a link (`?vertaling=1`), so /uitleg stays a static page and works without JavaScript. Dutch examples stay Dutch inside translations. | Architecture: /uitleg is static. |
| D-28 | US-05 | All translations are marked `reviewed-by: ai` (a separate AI review pass); human review is for later. | Concept: "for now a neural network, a separate pass; human edits later if needed". |
| D-29 | US-06 | The set picker is its own page, `/oefenen` ("What do we learn?" in the mock-up). Kaarten and every exercise show the current set at the top (`VerbSetBar`); it links to `/oefenen?mode=…` to change it. | Mock-up "Выбор набора" with start buttons Kaarten / Kiezen / Invullen. |
| D-30 | US-06 | The last chosen set is stored in `localStorage` (`kofschip.lastSet`, as a query string). A page opened without a set uses it; without it the theme "Basiswerkwoorden" (`basis`). | "Last chosen theme is remembered"; a default is needed for a first visit. |
| D-31 | US-06 | A random choice (a theme with more than 20 verbs, or "Random") uses a `seed` that is part of the link, so the same link gives the same verbs. | Sharing a set by link; later also needed for groups (same questions for everyone). |
| D-32 | US-06 | A filtered list from the reference (US-03) is treated like a theme: more than 20 matching verbs → 20 random ones. | Same rule everywhere, one picker. |
| D-33 | US-07 | The random panel shows the chosen verbs as chips, so "Another set" visibly changes something before starting. "Irregular only" means strong and mixed verbs (everything that does not follow ’t kofschip alone). | The mock-up shows only the button; without a preview the button would do nothing visible. |
| D-34 | US-07 | The warning appears when fewer than 8 verbs match; the set is still usable. | US-07: "the site warns", it does not block. |
| D-35 | US-08 | The whole card face is a `<button>`: click, tap, Enter and Space all use the native button behaviour, and the card is reachable with Tab. The side content is in an `aria-live` region. | US-08 asks for click, tap, Enter or Space; a real button needs no custom key handlers. |
| D-36 | US-08 | Kaarten shows the forms for hij/zij/het (heeft/is, had/was) and the imperfectum plural under the singular ("mv. liepen"). | Same as the reference table and the mock-up. |
