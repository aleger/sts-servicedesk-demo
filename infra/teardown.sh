#!/usr/bin/env bash
# Deletes EVERYTHING infra/bootstrap.sh created (and the Cloud Run services/jobs CI created):
#   per env (dev, prod): Cloud Run service + migrate job, both secrets, both service accounts
#   and their project role bindings; shared: Cloud SQL instance (and ALL its data), Artifact
#   Registry repo (and images), WIF provider + pool, and the billing budget.
# It does NOT disable APIs, unlink billing, or delete the project itself.
#
# Usage: ./infra/teardown.sh             (asks you to type the project ID)
#        FORCE=true ./infra/teardown.sh  (no prompt; for automation)
#
# Note: Cloud SQL instance names cannot be reused for up to a week after deletion, and
# WIF pools/providers are soft-deleted for 30 days (bootstrap.sh restores them automatically).
set -euo pipefail

# shellcheck source=infra/lib.sh
. "$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/lib.sh"

load_config
check_gcloud_ready

echo
echo "About to PERMANENTLY DELETE from project '$PROJECT_ID' (number $PROJECT_NUMBER, region $REGION):"
for env_name in $ENV_NAMES; do
  use_env "$env_name"
  echo "  [$E_NAME] Cloud Run service '$E_SERVICE' and job '$E_JOB'; secrets '$E_DB_SECRET', '$E_JWT_SECRET';"
  echo "         service accounts '$E_RUNTIME_SA_ID', '$E_DEPLOYER_SA_ID' and their project role bindings"
done
echo "  [shared] Cloud SQL instance '$SQL_INSTANCE' including databases '$DEV_DB', '$PROD_DB' and ALL data"
echo "  [shared] Artifact Registry repo '$AR_REPO' and every image in it"
echo "  [shared] Workload Identity pool '$WIF_POOL' (and provider '$WIF_PROVIDER_ID')"
echo "  [shared] Budget '$PROJECT_ID-monthly-budget' (if BILLING_ACCOUNT is set)"
echo

if [[ "${FORCE:-false}" != "true" ]]; then
  printf "Type the project ID (%s) to confirm: " "$PROJECT_ID"
  read -r answer
  [[ "$answer" == "$PROJECT_ID" ]] || die "Confirmation did not match. Nothing was deleted."
fi

delete_if_exists() { # delete_if_exists LABEL DESCRIBE_CMD... -- DELETE_CMD...
  local label="$1"
  shift
  local describe=() del=() seen_sep=false a
  for a in "$@"; do
    if [[ "$a" == "--" && "$seen_sep" == false ]]; then
      seen_sep=true
    elif [[ "$seen_sep" == true ]]; then
      del+=("$a")
    else
      describe+=("$a")
    fi
  done
  if "${describe[@]}" >/dev/null 2>&1; then
    "${del[@]}" >/dev/null
    ok "$label deleted"
  else
    ok "$label not present"
  fi
}

remove_project_role() { # remove_project_role SA_EMAIL ROLE
  gcloud projects remove-iam-policy-binding "$PROJECT_ID" \
    --member="serviceAccount:$1" --role="$2" --condition=None >/dev/null 2>&1 || true
}

for env_name in $ENV_NAMES; do
  use_env "$env_name"
  info "Environment $E_NAME"
  delete_if_exists "Cloud Run service $E_SERVICE" \
    gcloud run services describe "$E_SERVICE" --region="$REGION" -- \
    gcloud run services delete "$E_SERVICE" --region="$REGION" --quiet
  delete_if_exists "Cloud Run job $E_JOB" \
    gcloud run jobs describe "$E_JOB" --region="$REGION" -- \
    gcloud run jobs delete "$E_JOB" --region="$REGION" --quiet
  delete_if_exists "secret $E_DB_SECRET" \
    gcloud secrets describe "$E_DB_SECRET" -- gcloud secrets delete "$E_DB_SECRET" --quiet
  delete_if_exists "secret $E_JWT_SECRET" \
    gcloud secrets describe "$E_JWT_SECRET" -- gcloud secrets delete "$E_JWT_SECRET" --quiet
  remove_project_role "$E_RUNTIME_SA" roles/cloudsql.client
  remove_project_role "$E_DEPLOYER_SA" roles/cloudsql.viewer
  remove_project_role "$E_DEPLOYER_SA" roles/run.developer
  delete_if_exists "service account $E_RUNTIME_SA" \
    gcloud iam service-accounts describe "$E_RUNTIME_SA" -- gcloud iam service-accounts delete "$E_RUNTIME_SA" --quiet
  delete_if_exists "service account $E_DEPLOYER_SA" \
    gcloud iam service-accounts describe "$E_DEPLOYER_SA" -- gcloud iam service-accounts delete "$E_DEPLOYER_SA" --quiet
done

info "Cloud SQL"
if sql_instance_exists; then
  gcloud sql instances delete "$SQL_INSTANCE" --quiet >/dev/null
  ok "instance $SQL_INSTANCE deleted (name unavailable for reuse for up to ~1 week)"
else
  ok "instance $SQL_INSTANCE not present"
fi

info "Artifact Registry"
delete_if_exists "repo $AR_REPO" \
  gcloud artifacts repositories describe "$AR_REPO" --location="$REGION" -- \
  gcloud artifacts repositories delete "$AR_REPO" --location="$REGION" --quiet

info "Workload Identity Federation"
pool_state="$(gcloud iam workload-identity-pools describe "$WIF_POOL" --location=global --format='value(state)' 2>/dev/null || true)"
if [[ "$pool_state" == "ACTIVE" ]]; then
  # Deleting the pool also deletes its providers (soft delete, 30-day undelete window).
  gcloud iam workload-identity-pools delete "$WIF_POOL" --location=global --quiet >/dev/null
  ok "pool $WIF_POOL deleted"
else
  ok "pool $WIF_POOL not active"
fi

info "Budget"
if [[ -n "${BILLING_ACCOUNT:-}" ]]; then
  budget="$(gcloud billing budgets list --billing-account="$BILLING_ACCOUNT" --billing-project="$PROJECT_ID" \
    --filter="displayName=$PROJECT_ID-monthly-budget" --format='value(name)' 2>/dev/null | head -n 1 || true)"
  if [[ -n "$budget" ]]; then
    gcloud billing budgets delete "$budget" --billing-account="$BILLING_ACCOUNT" --billing-project="$PROJECT_ID" >/dev/null
    ok "budget deleted"
  else
    ok "budget not present"
  fi
else
  warn "BILLING_ACCOUNT not set: budget not touched"
fi

info "Teardown complete. The project itself, enabled APIs and billing link remain."
info "To remove everything: gcloud projects delete $PROJECT_ID"
