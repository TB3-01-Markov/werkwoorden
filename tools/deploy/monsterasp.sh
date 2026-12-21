#!/usr/bin/env bash
# Publishes the site and uploads it to MonsterASP.NET by FTPS. Runs in Git Bash on Windows (and on Linux/macOS).
#
#   tools/deploy/monsterasp.sh
#
# Asks for the FTP password (Control Panel → website → Deploy → FTP / SFTP access → Password → Show).
# Other settings can be changed with environment variables, e.g. FTP_HOST=… tools/deploy/monsterasp.sh
#
# While uploading, app_offline.htm stops the site (IIS keeps the DLLs locked otherwise) and shows a short
# "back in a minute" page; it is removed at the end. App_Data (error reports) is never touched.
set -euo pipefail

FTP_HOST="${FTP_HOST:-site119688.siteasp.net}"
FTP_USER="${FTP_USER:-site119688}"
FTP_ROOT="${FTP_ROOT:-/wwwroot}"
FTP_TLS="${FTP_TLS---ssl-reqd}"    # FTPS (explicit TLS); FTP_TLS="" (empty) only for a local test server

cd "$(dirname "$0")/../.."
if [ -z "${FTP_PASSWORD:-}" ]; then
    read -r -s -p "FTP password for $FTP_USER@$FTP_HOST: " FTP_PASSWORD
    echo
fi

ftp() { curl --silent --show-error $FTP_TLS --user "$FTP_USER:$FTP_PASSWORD" "$@"; }

# Git Bash / MSYS2 turn /tmp/… into C:/… only for arguments of Windows programs, not inside curl's list file.
# Native curl and dotnet need Windows paths there; on Linux and macOS paths stay as they are.
native() { if command -v cygpath >/dev/null 2>&1; then cygpath -m "$1"; else printf '%s' "$1"; fi; }

echo "● Signing in to $FTP_HOST…"
if ! ftp --list-only "ftp://$FTP_HOST$FTP_ROOT/" -o /dev/null; then
    echo "✗ FTP sign-in failed. \"530\" means a wrong user or password." >&2
    echo "  In Git Bash paste with Shift+Insert or right-click → Paste (Ctrl+V does not paste here);" >&2
    echo "  the password stays invisible while you type or paste. Check it with \"Test connection\" in the panel." >&2
    exit 1
fi

out="$(mktemp -d)"
trap 'rm -rf "$out"' EXIT

echo "● Publishing…"
dotnet publish src/Werkwoorden.Web/Werkwoorden.Web.csproj -c Release -o "$(native "$out/site")" --nologo -v quiet

echo "● Taking the site offline for the upload…"
cat > "$out/app_offline.htm" <<'HTML'
<!doctype html><html lang="nl"><meta charset="utf-8"><title>Werkwoorden</title>
<body style="font-family:system-ui,sans-serif;text-align:center;padding:3rem">
<h1>Even geduld…</h1><p>De site wordt bijgewerkt en is zo terug.</p></body></html>
HTML
ftp --ftp-create-dirs -T "$(native "$out/app_offline.htm")" "ftp://$FTP_HOST$FTP_ROOT/app_offline.htm"

echo "● Uploading…"
config="$out/upload.txt"
count=0
site="$(native "$out/site")"
( cd "$out/site" && find . -type f ! -name '*.pdb' | sort ) | while IFS= read -r file; do
    rel="${file#./}"
    printf 'upload-file = "%s"\nurl = "ftp://%s%s/%s"\n' "$site/$rel" "$FTP_HOST" "$FTP_ROOT" "$rel"
done > "$config"
count=$(grep -c '^upload-file' "$config")
ftp --ftp-create-dirs --retry 2 -K "$(native "$config")"
echo "  $count files"

echo "● Back online…"
ftp "ftp://$FTP_HOST/" -Q "DELE $FTP_ROOT/app_offline.htm" -o /dev/null

echo "✓ Done: http://werkwoorden.runasp.net"
