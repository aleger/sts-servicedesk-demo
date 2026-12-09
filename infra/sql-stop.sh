#!/usr/bin/env bash
# Stop the Cloud SQL instance (activation policy NEVER). Compute billing stops;
# the 20 GB disk (~$3.40/month) and the idle public IPv4 address (~$0.01/hour) keep billing.
# Data is preserved. Safe to re-run.
set -euo pipefail

# shellcheck source=infra/lib.sh
. "$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/lib.sh"

load_config
check_gcloud_ready
sql_instance_exists || die "Cloud SQL instance '$SQL_INSTANCE' not found."

if [[ "$(sql_activation_policy)" == "NEVER" ]]; then
  ok "$SQL_INSTANCE is already stopped"
else
  info "Stopping $SQL_INSTANCE"
  gcloud sql instances patch "$SQL_INSTANCE" --activation-policy=NEVER >/dev/null
  ok "$SQL_INSTANCE stopped (activationPolicy=NEVER). Start with ./infra/sql-start.sh"
fi
