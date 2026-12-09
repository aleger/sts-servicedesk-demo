#!/bin/sh
# Creates .env on first use so docker compose has a SQL password that is not in git.
set -eu

root=$(CDPATH= cd -- "$(dirname "$0")/.." && pwd)
env_file="$root/.env"

if [ -f "$env_file" ]; then
  exit 0
fi

# base64 includes upper case, lower case, digits, and symbols, which SQL Server requires.
# Nothing in this file is a usable password; the value exists only in the gitignored .env.
sql_sa=$(openssl rand -base64 18 | tr -d '\n')
umask 077
printf 'MSSQL_SA_PASSWORD=%s\n' "$sql_sa" > "$env_file"

if command -v dotnet >/dev/null 2>&1; then
  dotnet user-secrets set "ConnectionStrings:Default" \
    "Server=localhost,1433;Database=StsServiceDesk;User Id=sa;Password=${sql_sa};TrustServerCertificate=True;Encrypt=True" \
    --project "$root/src/Api" >/dev/null
fi

echo "Wrote .env with a generated local SQL password."
