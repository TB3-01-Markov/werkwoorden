# Deployment (velixir)

The site runs on [velixir](https://velixir.net) as app **werkwoorden** (`werkwoorden.velixir.run`).
velixir builds from source on its servers with Nixpacks; nothing is built locally.

## How the build works

- `nixpacks.toml` restores and publishes only `src/Werkwoorden.Web` (not the tests) into `out/` and starts it from
  there, so `wwwroot` and `Data` are found. `Procfile` has the same start command for velixir's own process setup.
- .NET: Microsoft's prebuilt SDK 10 from a pinned Nix package set (`nixpacks.toml`, D-114, D-115).
- The app listens on the port in `PORT` (velixir sets it; 8080 by default) on all interfaces.
- `.gitattributes` keeps files LF, because `velixir deploy` uploads the working copy as it is.

## First deploy (Windows, from `C:\projects\werkwoorden`)

```
git pull
dotnet tool install --global Velixir.Cli
velixir login
velixir init --app <app id from the dashboard URL>
velixir deploy
```

`velixir init` writes `.velixir.json` (which app this folder deploys to). Later deploys: `git pull`, `velixir deploy`.
If a build fails: `velixir build-log --tail 80`.

## Settings in the dashboard

| Where | Setting | Value | Why |
|-------|---------|-------|-----|
| Environment | `Hosting__TrustAllProxies` | `true` | velixir's edge proxy sends `X-Forwarded-Proto: https`; then cookies get `Secure` (D-93) |
| Environment | `AllowedHosts` | `werkwoorden.velixir.run` (add a custom domain with `;`) | only answer for the site's own host names |
| Scaling → Runtime | HTTP health probe | on, path `/health` | a deploy that does not start fails, the old version keeps serving |
| Scaling | Replicas | 1 | Blazor Server keeps the page's state on one server |

## Data

- Progress lives in the visitor's browser; the server stores only "report a mistake" messages in SQLite.
- Without a volume the database file is lost at every deploy (acceptable for reports for now).
- With a volume (paid plans): create it at `/data`, then set
  `ConnectionStrings__Werkwoorden=Data Source=/data/werkwoorden.db` and `DataProtection__KeysPath=/data/keys`
  (keys are needed once accounts exist, D-104).
