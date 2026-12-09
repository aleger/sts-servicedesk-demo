#!/usr/bin/env bash
# One-time (and safely re-runnable) GCP setup for the ServiceDesk demo: TWO environments
# (dev, prod) sharing ONE Cloud SQL for SQL Server Express instance.
#
# Creates: APIs, Artifact Registry (+cleanup policy), Cloud SQL instance, Workload Identity
# Federation for GitHub, a billing budget, and per environment: runtime + deployer service
# accounts and IAM, a database + SQL login, two Secret Manager secrets (DB connection string,
# JWT signing key), and a placeholder Cloud Run service + migration job.
#
# Usage:  ./infra/bootstrap.sh            (reads infra/config.env or the environment)
#   e.g.  PROJECT_NUMBER=750062577623 GITHUB_REPO=aleger/sts-servicedesk-demo BILLING_ACCOUNT=... ./infra/bootstrap.sh
#
# Security notes:
#  * No service-account keys are created. GitHub authenticates through WIF.
#  * DB passwords and JWT keys are generated here with openssl and piped (stdin) into Cloud SQL /
#    Secret Manager. They are never echoed, never written to disk, never on a command line.
set -euo pipefail

# shellcheck source=infra/lib.sh
. "$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/lib.sh"

require_cmd openssl "needed to generate secrets"
load_config
require_github_repo
[[ "$SKIP_BUDGET" == "true" || -n "${BILLING_ACCOUNT:-}" ]] ||
  die "BILLING_ACCOUNT is not set (or set SKIP_BUDGET=true). List yours with: gcloud billing accounts list"

TMP_FILES=""
cleanup() {
  # shellcheck disable=SC2086
  [[ -z "$TMP_FILES" ]] || rm -f $TMP_FILES
}
trap cleanup EXIT

info "Pre-flight checks"
check_gcloud_ready

# ------------------------------------------------------------------------------
info "Billing"
gcloud services enable cloudbilling.googleapis.com >/dev/null
billing_enabled="$(gcloud billing projects describe "$PROJECT_ID" --format='value(billingEnabled)' 2>/dev/null || true)"
if [[ "$billing_enabled" == "True" ]]; then
  ok "billing already linked"
else
  [[ -n "${BILLING_ACCOUNT:-}" ]] || die "Project has no billing account linked and BILLING_ACCOUNT is not set."
  gcloud billing projects link "$PROJECT_ID" --billing-account="$BILLING_ACCOUNT" >/dev/null
  ok "linked billing account $BILLING_ACCOUNT"
fi

# ------------------------------------------------------------------------------
info "Enabling APIs (idempotent)"
gcloud services enable \
  run.googleapis.com \
  sqladmin.googleapis.com \
  secretmanager.googleapis.com \
  artifactregistry.googleapis.com \
  iam.googleapis.com \
  iamcredentials.googleapis.com \
  sts.googleapis.com \
  cloudresourcemanager.googleapis.com \
  serviceusage.googleapis.com \
  billingbudgets.googleapis.com >/dev/null
ok "APIs enabled"

# ------------------------------------------------------------------------------
info "Artifact Registry repo '$AR_REPO' ($REGION)"
if gcloud artifacts repositories describe "$AR_REPO" --location="$REGION" >/dev/null 2>&1; then
  ok "repo exists"
else
  gcloud artifacts repositories create "$AR_REPO" \
    --repository-format=docker \
    --location="$REGION" \
    --description="ServiceDesk demo images (shared by dev and prod)" >/dev/null
  ok "repo created"
fi
# Keep the 3 newest versions of every image; delete everything else once it is a
# day old (this also sweeps untagged manifests). Keep rules win over delete rules.
POLICY_FILE="$(mktemp "${TMPDIR:-/tmp}/sd-ar-policy.XXXXXX")"
TMP_FILES="$TMP_FILES $POLICY_FILE"
cat >"$POLICY_FILE" <<'JSON'
[
  {
    "name": "keep-3-most-recent",
    "action": { "type": "Keep" },
    "mostRecentVersions": { "keepCount": 3 }
  },
  {
    "name": "delete-everything-else-after-1-day",
    "action": { "type": "Delete" },
    "condition": { "tagState": "any", "olderThan": "1d" }
  }
]
JSON
gcloud artifacts repositories set-cleanup-policies "$AR_REPO" \
  --location="$REGION" --policy="$POLICY_FILE" >/dev/null
ok "cleanup policy applied (keep 3 newest per image)"

# ------------------------------------------------------------------------------
info "Cloud SQL for SQL Server Express instance '$SQL_INSTANCE' (first creation takes ~10-20 min)"
if sql_instance_exists; then
  ok "instance exists"
else
  # The built-in 'sqlserver' admin login needs a password at creation. We generate a random
  # one, pass it over stdin, and DISCARD it: nothing needs it, and it can be reset any time with
  #   gcloud sql users set-password sqlserver --instance=... --prompt-for-password
  printf -- '--root-password: "%s"\n' "$(gen_password)" |
    gcloud sql instances create "$SQL_INSTANCE" \
      --flags-file=- \
      --database-version="$SQL_DATABASE_VERSION" \
      --edition=enterprise \
      --region="$REGION" \
      --cpu="$SQL_CPU" \
      --memory="$SQL_MEMORY" \
      --availability-type=zonal \
      --storage-type=SSD \
      --storage-size="$SQL_STORAGE_GB" \
      --no-storage-auto-increase \
      --no-backup >/dev/null
  ok "instance created (zonal, no backups, fixed ${SQL_STORAGE_GB}GB SSD, public IP with NO authorized networks)"
fi
if [[ "$(sql_activation_policy)" == "NEVER" ]]; then
  info "Instance is stopped; starting it so databases and users can be created"
  gcloud sql instances patch "$SQL_INSTANCE" --activation-policy=ALWAYS >/dev/null
fi

# ------------------------------------------------------------------------------
info "Workload Identity Federation (GitHub OIDC -> deployer SAs, keyless)"
pool_state="$(gcloud iam workload-identity-pools describe "$WIF_POOL" --location=global --format='value(state)' 2>/dev/null || true)"
case "$pool_state" in
  ACTIVE) ok "pool $WIF_POOL exists" ;;
  DELETED)
    gcloud iam workload-identity-pools undelete "$WIF_POOL" --location=global >/dev/null
    ok "pool $WIF_POOL was soft-deleted; restored"
    ;;
  *)
    gcloud iam workload-identity-pools create "$WIF_POOL" --location=global \
      --display-name="GitHub Actions" >/dev/null
    ok "pool $WIF_POOL created"
    ;;
esac

# Only tokens from THIS repo are accepted, and only these (branch, environment) pairs:
#   dev branch  + GitHub environment dev
#   main branch + GitHub environment production
ATTR_CONDITION="assertion.repository == '$GITHUB_REPO' && ((assertion.ref == 'refs/heads/$DEV_BRANCH' && assertion.environment == '$DEV_GITHUB_ENVIRONMENT') || (assertion.ref == 'refs/heads/$PROD_BRANCH' && assertion.environment == '$PROD_GITHUB_ENVIRONMENT'))"
if [[ -n "${GITHUB_REPO_ID:-}" ]]; then
  ATTR_CONDITION="$ATTR_CONDITION && assertion.repository_id == '$GITHUB_REPO_ID'"
fi
ATTR_MAPPING="google.subject=assertion.sub,attribute.repository=assertion.repository,attribute.repository_owner=assertion.repository_owner,attribute.ref=assertion.ref,attribute.environment=assertion.environment"
provider_state="$(gcloud iam workload-identity-pools providers describe "$WIF_PROVIDER_ID" \
  --workload-identity-pool="$WIF_POOL" --location=global --format='value(state)' 2>/dev/null || true)"
case "$provider_state" in
  ACTIVE | DELETED)
    if [[ "$provider_state" == "DELETED" ]]; then
      gcloud iam workload-identity-pools providers undelete "$WIF_PROVIDER_ID" \
        --workload-identity-pool="$WIF_POOL" --location=global >/dev/null
    fi
    gcloud iam workload-identity-pools providers update-oidc "$WIF_PROVIDER_ID" \
      --workload-identity-pool="$WIF_POOL" --location=global \
      --issuer-uri="https://token.actions.githubusercontent.com" \
      --attribute-mapping="$ATTR_MAPPING" \
      --attribute-condition="$ATTR_CONDITION" >/dev/null
    ok "provider $WIF_PROVIDER_ID updated"
    ;;
  *)
    gcloud iam workload-identity-pools providers create-oidc "$WIF_PROVIDER_ID" \
      --workload-identity-pool="$WIF_POOL" --location=global \
      --display-name="GitHub OIDC" \
      --issuer-uri="https://token.actions.githubusercontent.com" \
      --attribute-mapping="$ATTR_MAPPING" \
      --attribute-condition="$ATTR_CONDITION" >/dev/null
    ok "provider $WIF_PROVIDER_ID created"
    ;;
esac
ok "condition: $ATTR_CONDITION"
WIF_PROVIDER="$(gcloud iam workload-identity-pools providers describe "$WIF_PROVIDER_ID" \
  --workload-identity-pool="$WIF_POOL" --location=global --format='value(name)')"

# ------------------------------------------------------------------------------
ensure_sa() { # ensure_sa ID DISPLAY_NAME
  if gcloud iam service-accounts describe "$1@$PROJECT_ID.iam.gserviceaccount.com" >/dev/null 2>&1; then
    ok "service account $1 exists"
  else
    gcloud iam service-accounts create "$1" --display-name="$2" >/dev/null
    ok "service account $1 created"
  fi
}

add_project_role() { # add_project_role SA_EMAIL ROLE
  retry 6 5 gcloud projects add-iam-policy-binding "$PROJECT_ID" \
    --member="serviceAccount:$1" --role="$2" --condition=None >/dev/null
  ok "project: $2 -> $1"
}

# Add the first version of a secret, with its value streamed from stdin by the caller.
ensure_secret_container() { # ensure_secret_container NAME
  if gcloud secrets describe "$1" >/dev/null 2>&1; then
    return 0
  fi
  gcloud secrets create "$1" --replication-policy=automatic >/dev/null
  ok "secret $1 created"
}

bootstrap_env() {
  use_env "$1"
  info "=== Environment: $E_NAME  (service $E_SERVICE, db $E_DB, GitHub env '$E_GH_ENV', branch $E_BRANCH) ==="

  # ---- service accounts + IAM ----
  ensure_sa "$E_RUNTIME_SA_ID" "ServiceDesk $E_NAME Cloud Run runtime (DB client, reads its secrets)"
  ensure_sa "$E_DEPLOYER_SA_ID" "ServiceDesk $E_NAME GitHub Actions deployer (WIF, no keys)"

  # Runtime SA: connect to Cloud SQL via the Auth Proxy sidecar. Nothing else at project level.
  add_project_role "$E_RUNTIME_SA" roles/cloudsql.client
  # Deployer SA: read-only Cloud SQL metadata so the pipeline can fail fast if the DB is stopped.
  add_project_role "$E_DEPLOYER_SA" roles/cloudsql.viewer
  if [[ "$RUN_IAM_SCOPE" == "project" ]]; then
    add_project_role "$E_DEPLOYER_SA" roles/run.developer
  fi
  # Deployer may act-as ITS OWN runtime SA only (resource-level, not project-wide).
  retry 6 5 gcloud iam service-accounts add-iam-policy-binding "$E_RUNTIME_SA" \
    --member="serviceAccount:$E_DEPLOYER_SA" --role=roles/iam.serviceAccountUser >/dev/null
  ok "serviceAccountUser on $E_RUNTIME_SA only -> $E_DEPLOYER_SA"
  # Deployer pushes images to the one shared repo.
  retry 6 5 gcloud artifacts repositories add-iam-policy-binding "$AR_REPO" \
    --location="$REGION" --member="serviceAccount:$E_DEPLOYER_SA" \
    --role=roles/artifactregistry.writer >/dev/null
  ok "artifactregistry.writer on repo $AR_REPO -> $E_DEPLOYER_SA"

  # ---- WIF: the GitHub environment (dev | production) may impersonate THIS env's deployer ----
  retry 6 5 gcloud iam service-accounts add-iam-policy-binding "$E_DEPLOYER_SA" \
    --role=roles/iam.workloadIdentityUser \
    --member="principalSet://iam.googleapis.com/projects/$PROJECT_NUMBER/locations/global/workloadIdentityPools/$WIF_POOL/attribute.environment/$E_GH_ENV" >/dev/null
  ok "GitHub environment '$E_GH_ENV' (repo pinned by provider condition) may impersonate $E_DEPLOYER_SA"

  # ---- database + SQL login + secrets ----
  if gcloud sql databases describe "$E_DB" --instance="$SQL_INSTANCE" >/dev/null 2>&1; then
    ok "database $E_DB exists"
  else
    gcloud sql databases create "$E_DB" --instance="$SQL_INSTANCE" >/dev/null
    ok "database $E_DB created"
  fi

  local secret_ok=false user_exists=false db_password
  secret_has_version "$E_DB_SECRET" && secret_ok=true
  has_line "$(gcloud sql users list --instance="$SQL_INSTANCE" --format='value(name)')" "$E_DB_USER" && user_exists=true

  if [[ "$ROTATE_DB_PASSWORD" == "true" || "$secret_ok" == false || "$user_exists" == false ]]; then
    # Password lives only in this variable and in pipes. Never printed, never on argv
    # (printf is a shell builtin), never on disk.
    db_password="$(gen_password)"
    if [[ "$user_exists" == true ]]; then
      printf -- '--password: "%s"\n' "$db_password" |
        gcloud sql users set-password "$E_DB_USER" --instance="$SQL_INSTANCE" --flags-file=- >/dev/null
      ok "SQL login $E_DB_USER: password replaced"
    else
      printf -- '--password: "%s"\n' "$db_password" |
        gcloud sql users create "$E_DB_USER" --instance="$SQL_INSTANCE" --flags-file=- >/dev/null
      ok "SQL login $E_DB_USER created"
    fi
    ensure_secret_container "$E_DB_SECRET"
    # Reached through the Cloud SQL Auth Proxy sidecar on 127.0.0.1:1433. The proxy already
    # provides an IAM-authorised TLS 1.3 tunnel to the instance, so the local hop only needs
    # TrustServerCertificate (SQL Server's own cert is self-signed).
    printf 'Server=127.0.0.1,1433;Database=%s;User Id=%s;Password=%s;Encrypt=True;TrustServerCertificate=True;Connect Timeout=30' \
      "$E_DB" "$E_DB_USER" "$db_password" |
      gcloud secrets versions add "$E_DB_SECRET" --data-file=- >/dev/null
    db_password=""
    ok "secret $E_DB_SECRET: new version stored (value never displayed)"
  else
    ok "SQL login and $E_DB_SECRET already exist; password untouched (ROTATE_DB_PASSWORD=true to rotate)"
  fi

  if [[ "$ROTATE_JWT_KEY" == "true" ]] || ! secret_has_version "$E_JWT_SECRET"; then
    ensure_secret_container "$E_JWT_SECRET"
    # 64 random bytes, base64 on ONE line, streamed straight into Secret Manager. Never in a variable.
    openssl rand -base64 64 | tr -d '\n' |
      gcloud secrets versions add "$E_JWT_SECRET" --data-file=- >/dev/null
    ok "secret $E_JWT_SECRET: new signing key stored (value never displayed)"
  else
    ok "secret $E_JWT_SECRET already has a key (ROTATE_JWT_KEY=true to rotate; invalidates tokens)"
  fi

  local s
  for s in "$E_DB_SECRET" "$E_JWT_SECRET"; do
    retry 6 5 gcloud secrets add-iam-policy-binding "$s" \
      --member="serviceAccount:$E_RUNTIME_SA" --role=roles/secretmanager.secretAccessor >/dev/null
    ok "secretAccessor on secret $s only -> $E_RUNTIME_SA"
  done

  # ---- Cloud Run placeholders, so CI never needs project-wide permissions or setIamPolicy ----
  # The deployer SA deliberately cannot change IAM, so it could not make a service public. We
  # create the service + job ONCE here (as you, the owner), set the bindings, and CI only ever
  # creates new revisions / updates the job.
  if gcloud run services describe "$E_SERVICE" --region="$REGION" >/dev/null 2>&1; then
    ok "Cloud Run service $E_SERVICE exists; leaving it as is"
  else
    gcloud run deploy "$E_SERVICE" \
      --region="$REGION" \
      --service-account="$E_RUNTIME_SA" \
      --min-instances=0 --max-instances=1 \
      --ingress=all --no-allow-unauthenticated \
      --container=app \
      --image=us-docker.pkg.dev/cloudrun/container/hello \
      --port=8080 >/dev/null
    ok "placeholder service $E_SERVICE created (min 0, max 1)"
  fi
  if gcloud run jobs describe "$E_JOB" --region="$REGION" >/dev/null 2>&1; then
    ok "Cloud Run job $E_JOB exists; leaving it as is"
  else
    gcloud run jobs create "$E_JOB" \
      --region="$REGION" \
      --service-account="$E_RUNTIME_SA" \
      --tasks=1 --max-retries=0 \
      --container=migrate \
      --image=us-docker.pkg.dev/cloudrun/container/hello >/dev/null
    ok "placeholder migration job $E_JOB created (never executed until CI replaces it)"
  fi
  if [[ "$RUN_IAM_SCOPE" == "resource" ]]; then
    retry 6 5 gcloud run services add-iam-policy-binding "$E_SERVICE" --region="$REGION" \
      --member="serviceAccount:$E_DEPLOYER_SA" --role=roles/run.developer >/dev/null
    retry 6 5 gcloud run jobs add-iam-policy-binding "$E_JOB" --region="$REGION" \
      --member="serviceAccount:$E_DEPLOYER_SA" --role=roles/run.developer >/dev/null
    ok "run.developer on service $E_SERVICE and job $E_JOB only -> $E_DEPLOYER_SA"
  fi
  if [[ "$PUBLIC_ACCESS" == "true" ]]; then
    if gcloud run services add-iam-policy-binding "$E_SERVICE" --region="$REGION" \
      --member=allUsers --role=roles/run.invoker >/dev/null 2>&1; then
      ok "service $E_SERVICE is public (PUBLIC_ACCESS=true)"
    else
      warn "Could not make $E_SERVICE public (org policy 'Domain restricted sharing'?). It stays private."
    fi
  fi

  # Remember what to print at the end.
  SUMMARY_ENVS="$SUMMARY_ENVS $E_NAME"
}

SUMMARY_ENVS=""
for env_name in $ENV_NAMES; do
  bootstrap_env "$env_name"
done

# ------------------------------------------------------------------------------
if [[ "$SKIP_BUDGET" == "true" ]]; then
  warn "SKIP_BUDGET=true: no budget created"
else
  info "Budget alert (${BUDGET_AMOUNT} ${BUDGET_CURRENCY}/month; 50% / 90% / 100% + forecast)"
  BUDGET_NAME="$PROJECT_ID-monthly-budget"
  existing_budget="$(gcloud billing budgets list --billing-account="$BILLING_ACCOUNT" \
    --billing-project="$PROJECT_ID" --filter="displayName=$BUDGET_NAME" --format='value(name)' 2>/dev/null | head -n 1 || true)"
  if [[ -n "$existing_budget" ]]; then
    gcloud billing budgets update "$existing_budget" --billing-project="$PROJECT_ID" \
      --billing-account="$BILLING_ACCOUNT" \
      --budget-amount="${BUDGET_AMOUNT}${BUDGET_CURRENCY}" >/dev/null
    ok "budget exists; amount synced"
  else
    gcloud billing budgets create \
      --billing-account="$BILLING_ACCOUNT" \
      --billing-project="$PROJECT_ID" \
      --display-name="$BUDGET_NAME" \
      --filter-projects="projects/$PROJECT_NUMBER" \
      --budget-amount="${BUDGET_AMOUNT}${BUDGET_CURRENCY}" \
      --threshold-rule=percent=0.5 \
      --threshold-rule=percent=0.9 \
      --threshold-rule=percent=1.0 \
      --threshold-rule=percent=1.0,basis=forecasted-spend >/dev/null
    ok "budget created (emails go to billing-account admins; a budget ALERTS, it does not cap spend)"
  fi
fi

# ------------------------------------------------------------------------------
print_env_block() { # print_env_block dev|prod
  use_env "$1"
  cat <<EOF

 Environment "$E_GH_ENV"  (deploys from branch $E_BRANCH -> Cloud Run service $E_SERVICE)
   gh api -X PUT repos/$GITHUB_REPO/environments/$E_GH_ENV
   gh variable set CLOUD_RUN_SERVICE       --repo $GITHUB_REPO --env $E_GH_ENV --body '$E_SERVICE'
   gh variable set CLOUD_RUN_MIGRATE_JOB   --repo $GITHUB_REPO --env $E_GH_ENV --body '$E_JOB'
   gh variable set DB_SECRET_NAME          --repo $GITHUB_REPO --env $E_GH_ENV --body '$E_DB_SECRET'
   gh variable set JWT_SECRET_NAME         --repo $GITHUB_REPO --env $E_GH_ENV --body '$E_JWT_SECRET'
   gh variable set RUNTIME_SA              --repo $GITHUB_REPO --env $E_GH_ENV --body '$E_RUNTIME_SA'
   gh variable set DEPLOYER_SA             --repo $GITHUB_REPO --env $E_GH_ENV --body '$E_DEPLOYER_SA'
EOF
}

cat <<EOF

================================================================================
 Bootstrap complete.  Nothing below is a secret (identifiers only).

 Project: $PROJECT_ID (number $PROJECT_NUMBER, resolved from gcloud, not assumed)

 1) REPOSITORY-level Variables  (GitHub -> $GITHUB_REPO -> Settings -> Secrets and variables -> Actions -> Variables)

   gh variable set GCP_PROJECT_ID     --repo $GITHUB_REPO --body '$PROJECT_ID'
   gh variable set GCP_REGION         --repo $GITHUB_REPO --body '$REGION'
   gh variable set WIF_PROVIDER       --repo $GITHUB_REPO --body '$WIF_PROVIDER'
   gh variable set AR_REPOSITORY      --repo $GITHUB_REPO --body '$AR_REPO'
   gh variable set CLOUDSQL_INSTANCE  --repo $GITHUB_REPO --body '$INSTANCE_CONNECTION_NAME'
   gh variable set SONAR_ORGANIZATION --repo $GITHUB_REPO --body '<your SonarQube Cloud org key>'   # optional
   gh variable set SONAR_PROJECT_KEY  --repo $GITHUB_REPO --body '<your SonarQube Cloud project key>' # optional

 2) ENVIRONMENT-level Variables (one block per GitHub Environment)
EOF
for env_name in $SUMMARY_ENVS; do
  print_env_block "$env_name"
done
cat <<EOF

 3) Secrets: only SONAR_TOKEN (optional; the Sonar step skips cleanly without it).
 4) Protection: on environment "$PROD_GITHUB_ENVIRONMENT" add yourself as a required reviewer and restrict
    deployment branches to "$PROD_BRANCH" (required reviewers on PRIVATE repos need a paid GitHub plan; see docs).

 The SQL instance is RUNNING now and billing ~\$0.07/hour. When you are done for
 the day:   ./infra/sql-stop.sh      Before a demo/deploy:   ./infra/sql-start.sh
================================================================================
EOF
