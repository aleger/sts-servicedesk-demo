#!/bin/sh
# Creates .env on first use so docker compose has a SQL password that is not in git.
set -eu

root=$(CDPATH= cd -- "$(dirname "$0")/.." && pwd)
env_file="$root/.env"

if [ -f "$env_file" ]; then
  exit 0
fi

# SQL Server wants mixed case, a digit, and a symbol. Hex covers the rest.
password="Aa1$(openssl rand -hex 18)!"
umask 077
printf 'MSSQL_SA_PASSWORD=%s\n' "$password" > "$env_file"

if command -v dotnet >/dev/null 2>&1; then
  dotnet user-secrets set "ConnectionStrings:Default" \
    "Server=localhost,1433;Database=StsServiceDesk;User Id=sa;Password=${password};TrustServerCertificate=True;Encrypt=True" \
    --project "$root/src/Api" >/dev/null
fi

echo "Wrote .env with a generated local SQL password."
