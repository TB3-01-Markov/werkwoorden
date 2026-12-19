# Container image of the site, for Docker hostings (Render) and local runs:
#   docker build -t werkwoorden .
#   docker run -p 8080:8080 werkwoorden        → http://localhost:8080

# --- build: restore and publish only the web project ---
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Project files first, so the restore layer is cached while only code changes.
COPY global.json Directory.Build.props ./
COPY src/Werkwoorden.Domain/Werkwoorden.Domain.csproj src/Werkwoorden.Domain/
COPY src/Werkwoorden.Content/Werkwoorden.Content.csproj src/Werkwoorden.Content/
COPY src/Werkwoorden.Infrastructure/Werkwoorden.Infrastructure.csproj src/Werkwoorden.Infrastructure/
COPY src/Werkwoorden.Web/Werkwoorden.Web.csproj src/Werkwoorden.Web/
RUN dotnet restore src/Werkwoorden.Web/Werkwoorden.Web.csproj

COPY src/ src/
RUN dotnet publish src/Werkwoorden.Web/Werkwoorden.Web.csproj --no-restore -c Release -o /app

# --- run: ASP.NET Core runtime only (includes ICU for the interface languages) ---
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .

# The image runs as the non-root user "app", which cannot write to /app. SQLite (error reports) and the
# Data Protection keys go to /data; on a hosting with a disk, mount it there to keep them across deploys.
USER root
RUN mkdir -p /data && chown app:app /data
USER app
ENV ConnectionStrings__Werkwoorden="Data Source=/data/werkwoorden.db" \
    DataProtection__KeysPath=/data/keys

# 8080 by default; a hosting that sets PORT (Render: 10000) gets that port instead (Program.cs).
EXPOSE 8080
ENTRYPOINT ["dotnet", "Werkwoorden.Web.dll"]
