#!/usr/bin/env bash
# Shared helpers for infra/*.sh. Source it; do not execute it.
# Compatible with macOS /bin/bash 3.2 and BSD userland (no GNU-only flags,
# no mapfile / associative arrays / ${var,,}). Conditionals use [[ ]], which
# bash 3.2 supports. This file is sourced, so the shebang is ignored and it
# does not set shell options; callers run `set -euo pipefail` before sourcing.

# --- logging -------------------------------------------------------------------
info() { printf '\033[1;34m==>\033[0m %s\n' "$*"; }
ok() { printf '    \033[32mok\033[0m  %s\n' "$*"; }
warn() { printf '\033[1;33mWARN\033[0m %s\n' "$*" >&2; }
die() {
  printf '\033[1;31mERROR\033[0m %s\n' "$*" >&2
  exit 1
}

# --- config --------------------------------------------------------------------
# Load KEY=value pairs from infra/config.env, but never override a variable that
# is already set in the environment. Parsed line by line (the file is NOT sourced
# as code), so a bad file cannot run commands.
load_config_file() {
  local file="$1" key value
  [[ -f "$file" ]] || return 0
  while IFS='=' read -r key value || [[ -n "$key" ]]; do
    case "$key" in
      '' | '#'*) continue ;;
    esac
    case "$key" in
      *[!A-Za-z0-9_]*) die "Invalid key '$key' in $file" ;;
    esac
    if [[ -z "${!key:-}" ]]; then
      export "$key=$value"
    fi
  done <"$file"
}

default_var() { # default_var NAME VALUE -> export NAME=VALUE unless already set/non-empty
  if [[ -z "${!1:-}" ]]; then
    export "$1=$2"
  fi
}

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

require_cmd() {
  command -v "$1" >/dev/null 2>&1 || die "Required command not found: $1 ($2)"
}

# Resolve PROJECT_ID from PROJECT_NUMBER (or validate a given pair). Never guesses.
resolve_project() {
  require_cmd gcloud "install the Google Cloud CLI: https://cloud.google.com/sdk/docs/install"
  local account
  account="$(gcloud auth list --filter=status:ACTIVE --format='value(account)' 2>/dev/null | head -n 1 || true)"
  [[ -n "$account" ]] || die "No active gcloud login. Run: gcloud auth login"
  export GCLOUD_ACCOUNT="$account"

  local ref="${PROJECT_ID:-${PROJECT_NUMBER:-}}"
  [[ -n "$ref" ]] || die "Set PROJECT_NUMBER (or PROJECT_ID) in the environment or infra/config.env."
  local resolved_id resolved_number
  resolved_id="$(CLOUDSDK_CORE_PROJECT='' gcloud projects describe "$ref" --format='value(projectId)' 2>/dev/null || true)"
  [[ -n "$resolved_id" ]] ||
    die "Cannot read project '$ref'. Wrong number/ID, or your account ($account) lacks access."
  resolved_number="$(CLOUDSDK_CORE_PROJECT='' gcloud projects describe "$ref" --format='value(projectNumber)' 2>/dev/null || true)"
  if [[ -n "${PROJECT_NUMBER:-}" && "$PROJECT_NUMBER" != "$resolved_number" ]]; then
    die "PROJECT_ID '$ref' is project number $resolved_number, but PROJECT_NUMBER is $PROJECT_NUMBER. Fix your config."
  fi
  export PROJECT_ID="$resolved_id"
  export PROJECT_NUMBER="$resolved_number"
}

load_config() {
  load_config_file "${CONFIG_FILE:-$SCRIPT_DIR/config.env}"

  default_var REGION us-central1
  default_var APP_NAME servicedesk
  default_var DEV_SERVICE "$APP_NAME-dev"
  default_var PROD_SERVICE "$APP_NAME"
  default_var SA_PREFIX sd
  default_var AR_REPO "$APP_NAME"
  default_var SQL_INSTANCE "$APP_NAME-sql"
  default_var DEV_DB servicedesk_dev
  default_var PROD_DB servicedesk
  default_var DEV_DB_USER sd_dev
  default_var PROD_DB_USER sd_prod
  default_var WIF_POOL github
  default_var WIF_PROVIDER_ID github-oidc
  default_var DEV_BRANCH dev
  default_var PROD_BRANCH main
  default_var DEV_GITHUB_ENVIRONMENT dev
  default_var PROD_GITHUB_ENVIRONMENT production
  default_var SQL_DATABASE_VERSION SQLSERVER_2022_EXPRESS
  default_var SQL_CPU 1
  default_var SQL_MEMORY 3840MiB
  default_var SQL_STORAGE_GB 20
  default_var BUDGET_AMOUNT 5
  default_var BUDGET_CURRENCY USD
  default_var SKIP_BUDGET false
  default_var PUBLIC_ACCESS true
  default_var RUN_IAM_SCOPE resource
  default_var ROTATE_DB_PASSWORD false
  default_var ROTATE_JWT_KEY false

  case "$RUN_IAM_SCOPE" in
    resource | project) ;;
    *) die "RUN_IAM_SCOPE must be 'resource' or 'project' (got '$RUN_IAM_SCOPE')." ;;
  esac

  resolve_project

  export INSTANCE_CONNECTION_NAME="$PROJECT_ID:$REGION:$SQL_INSTANCE"

  # Make every gcloud call target this project WITHOUT touching the user's
  # persistent gcloud configuration, and never block on interactive prompts
  # (scripts that need confirmation ask for it themselves).
  export CLOUDSDK_CORE_PROJECT="$PROJECT_ID"
  export CLOUDSDK_CORE_DISABLE_PROMPTS=1
}

# use_env dev|prod  -> exports E_* variables describing that environment.
# shellcheck disable=SC2153
use_env() {
  case "$1" in
    dev)
      export E_NAME=dev E_SERVICE="$DEV_SERVICE" E_DB="$DEV_DB" E_DB_USER="$DEV_DB_USER"
      export E_BRANCH="$DEV_BRANCH" E_GH_ENV="$DEV_GITHUB_ENVIRONMENT"
      ;;
    prod)
      export E_NAME=prod E_SERVICE="$PROD_SERVICE" E_DB="$PROD_DB" E_DB_USER="$PROD_DB_USER"
      export E_BRANCH="$PROD_BRANCH" E_GH_ENV="$PROD_GITHUB_ENVIRONMENT"
      ;;
    *) die "use_env: unknown environment '$1'" ;;
  esac
  export E_JOB="$E_SERVICE-migrate"
  export E_DB_SECRET="$E_SERVICE-db-connection"
  export E_JWT_SECRET="$E_SERVICE-jwt-signing-key"
  export E_RUNTIME_SA_ID="$SA_PREFIX-$E_NAME-runtime"
  export E_DEPLOYER_SA_ID="$SA_PREFIX-$E_NAME-deployer"
  export E_RUNTIME_SA="$E_RUNTIME_SA_ID@$PROJECT_ID.iam.gserviceaccount.com"
  export E_DEPLOYER_SA="$E_DEPLOYER_SA_ID@$PROJECT_ID.iam.gserviceaccount.com"
}

export ENV_NAMES="dev prod"

require_github_repo() {
  [[ -n "${GITHUB_REPO:-}" ]] || die "GITHUB_REPO is not set (expected owner/name, e.g. aleger/sts-servicedesk-demo)."
  case "$GITHUB_REPO" in
    */*/* | */ | /* | *[!A-Za-z0-9_./-]*) die "GITHUB_REPO must look like owner/name (got '$GITHUB_REPO')." ;;
    */*) ;;
    *) die "GITHUB_REPO must look like owner/name (got '$GITHUB_REPO')." ;;
  esac
}

# --- prerequisites -------------------------------------------------------------
check_gcloud_ready() {
  ok "gcloud logged in as $GCLOUD_ACCOUNT"
  ok "project $PROJECT_ID (number $PROJECT_NUMBER) reachable"
}

# --- helpers -------------------------------------------------------------------
# retry N SLEEP cmd...  -> retries a command (IAM eventual consistency etc.)
retry() {
  local tries="$1" delay="$2" n=1
  shift 2
  until "$@"; do
    if [[ "$n" -ge "$tries" ]]; then
      return 1
    fi
    n=$((n + 1))
    sleep "$delay"
  done
}

# Generates a 35-char alphanumeric password that satisfies SQL Server complexity
# (upper + lower + digit) and needs no escaping in YAML, shell or ADO connection
# strings. It is only ever held in a shell variable or a pipe.
gen_password() {
  local rnd
  rnd="$(openssl rand -base64 48 | tr -dc 'A-Za-z0-9' | cut -c1-32)"
  [[ "${#rnd}" -eq 32 ]] || die "Could not generate a random password (openssl failed?)"
  printf 'Aa1%s' "$rnd"
}

sql_instance_exists() {
  gcloud sql instances describe "$SQL_INSTANCE" --format='value(name)' >/dev/null 2>&1
}

sql_activation_policy() {
  gcloud sql instances describe "$SQL_INSTANCE" --format='value(settings.activationPolicy)' 2>/dev/null
}

sql_state() {
  gcloud sql instances describe "$SQL_INSTANCE" --format='value(state)' 2>/dev/null
}

# has_line "$multiline" "needle" -> exit 0 if needle is exactly one of the lines
has_line() {
  case "
$1
" in
    *"
$2
"*) return 0 ;;
    *) return 1 ;;
  esac
}

# secret_has_version NAME -> 0 if the secret exists and has at least one enabled version
secret_has_version() {
  local v
  v="$(gcloud secrets versions list "$1" --filter='state=ENABLED' --limit=1 --format='value(name)' 2>/dev/null || true)"
  [[ -n "$v" ]]
}
