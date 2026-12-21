# Deployment

The site runs on [MonsterASP.NET](https://www.monsterasp.net) (free ASP.NET hosting on Windows/IIS, D-118) at
http://werkwoorden.runasp.net (live since 2026-12-21). HTTPS is not part of the free plan; MonsterASP enables it on
request or with Premium. The `Dockerfile` (Render or any container hosting) and the velixir setup below are kept as
alternatives.

## MonsterASP.NET (current)

### From Git Bash (FTPS)

```
git pull
tools/deploy/monsterasp.sh
```

The script asks for the FTP password (Control Panel → website → Deploy → FTP / SFTP access), publishes the web project,
puts `app_offline.htm` up (IIS locks the DLLs of a running site), uploads everything except `.pdb` files over one FTPS
connection, and removes `app_offline.htm` again. `App_Data` is not touched. Host, user and folder can be overridden
with `FTP_HOST`, `FTP_USER`, `FTP_ROOT`.

### From the Control Panel (Git deploy)

1. Control Panel → Websites → werkwoorden.runasp.net → **Git deploy**.
2. Repository URL `https://github.com/TB3-01-Markov/werkwoorden.git` (public, no token), **Load**, branch `main`.
3. Deployment type **Build .NET app**; project **Werkwoorden.Web** (not the tests). **Enable Git deploy**.
4. To publish: **Pull latest**, then **Build & publish**. On the free plan this is manual; deploy on push is Premium.

`dotnet publish` writes `web.config` for IIS. Error reports go to SQLite in `App_Data/werkwoorden.db`, which
publishing does not touch, so they survive deploys. Learners' progress is in their browsers.

## Render (alternative)

1. Sign in at render.com with GitHub.
2. **New → Blueprint**, choose the repository `TB3-01-Markov/werkwoorden`. Render reads `render.yaml`: a free Docker web
   service "werkwoorden" in Frankfurt, health check `/health`, `Hosting__TrustAllProxies=true`.
3. Every push to `main` builds and deploys again. The address is `https://werkwoorden.onrender.com` (or with a suffix if
   the name is taken).

Free web services sleep after 15 minutes without visitors; the next visit wakes the site in about a minute. The disk
is not kept: error reports in SQLite are lost at every deploy or sleep. Learners' progress is in their browsers and is
not affected.

Locally: `docker build -t werkwoorden .` and `docker run -p 8080:8080 werkwoorden`.

## velixir (on hold)

The site runs on [velixir](https://velixir.net) as app **werkwoorden** (`werkwoorden.velixir.run`).
velixir builds from source on its servers with Nixpacks; nothing is built locally.

### How the build works

- `nixpacks.toml` restores and publishes only `src/Werkwoorden.Web` (not the tests) into `out/` and starts it from
  there, so `wwwroot` and `Data` are found. `Procfile` has the same start command for velixir's own process setup.
- .NET: Microsoft's prebuilt SDK 10 from a pinned Nix package set (`nixpacks.toml`, D-114, D-115).
- The app listens on the port in `PORT` (velixir sets it; 8080 by default) on all interfaces.
- `.gitattributes` keeps files LF, because `velixir deploy` uploads the working copy as it is.

### First deploy (Windows, from `C:\projects\werkwoorden`)

```
git pull
dotnet tool install --global Velixir.Cli
velixir login
velixir init --app <app id from the dashboard URL>
velixir deploy
```

`velixir init` writes `.velixir.json` (which app this folder deploys to). Later deploys: `git pull`, `velixir deploy`.
If a build fails: `velixir build-log --tail 80`.

### Settings in the dashboard

| Where | Setting | Value | Why |
|-------|---------|-------|-----|
| Environment | `Hosting__TrustAllProxies` | `true` | velixir's edge proxy sends `X-Forwarded-Proto: https`; then cookies get `Secure` (D-93) |
| Environment | `AllowedHosts` | `werkwoorden.velixir.run` (add a custom domain with `;`) | only answer for the site's own host names |
| Scaling → Runtime | HTTP health probe | on, path `/health` | a deploy that does not start fails, the old version keeps serving |
| Scaling | Replicas | 1 | Blazor Server keeps the page's state on one server |

### Data

- Progress lives in the visitor's browser; the server stores only "report a mistake" messages in SQLite.
- Without a volume the database file is lost at every deploy (acceptable for reports for now).
- With a volume (paid plans): create it at `/data`, then set
  `ConnectionStrings__Werkwoorden=Data Source=/data/werkwoorden.db` and `DataProtection__KeysPath=/data/keys`
  (keys are needed once accounts exist, D-104).
