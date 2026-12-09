#!/usr/bin/env bash
# Start the Cloud SQL instance (activation policy ALWAYS) and wait until it is RUNNABLE.
# Billing for compute resumes (~$0.07/hour for 1 vCPU / 3.75 GB). Safe to re-run.
set -euo pipefail

# shellcheck source=infra/lib.sh
. "$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/lib.sh"

load_config
check_gcloud_ready
sql_instance_exists || die "Cloud SQL instance '$SQL_INSTANCE' not found. Run infra/bootstrap.sh first."

policy="$(sql_activation_policy)"
if [[ "$policy" == "ALWAYS" && "$(sql_state)" == "RUNNABLE" ]]; then
  ok "$SQL_INSTANCE is already running"
else
  info "Starting $SQL_INSTANCE (this takes about 1-3 minutes)"
  gcloud sql instances patch "$SQL_INSTANCE" --activation-policy=ALWAYS >/dev/null
fi

# 'patch' waits for the operation, but double-check the instance really is serving.
tries=0
until [[ "$(sql_state)" == "RUNNABLE" && "$(sql_activation_policy)" == "ALWAYS" ]]; do
  tries=$((tries + 1))
  [[ "$tries" -le 40 ]] || die "Instance did not become RUNNABLE in time. Check the Cloud SQL console."
  sleep 15
done
ok "$SQL_INSTANCE is RUNNABLE (billing compute). Remember: ./infra/sql-stop.sh when you are done."
