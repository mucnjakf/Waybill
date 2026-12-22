#!/usr/bin/env bash
#
# The cut-over of Pricing directly from S0, whose tag control-pricing-end has no script for it. The same simple cut-over as
# deploy/cut-over.sh of the other extractions: the database is created while the old version runs, then the gateway and the monolith
# stop, and the new version starts with the gateway last. Nothing is copied, because the service creates its tariffs itself, and
# there are no stored messages to wait for in S0.
#
# Runs in the folder of the new version, like the script of the tags. A replay that fails is repeated from the seed state, so
# there is no way back here.

set -euo pipefail

# As in the cut-over of Notifications directly from S0: longer than any request takes.
stop_timeout=60

compose() {
  docker compose --project-directory deploy/compose --env-file deploy/compose/.env.Production "$@"
}

say() {
  echo "[${SECONDS} s] $*"
}

# The database server keeps the password it was created with, not that of the new checkout.
POSTGRES_PASSWORD=$(compose exec -T postgres printenv POSTGRES_PASSWORD)
export POSTGRES_PASSWORD
compose exec -T --env PGPASSWORD="$POSTGRES_PASSWORD" postgres createdb --username postgres pricing
say "The database 'pricing' exists."

monolith=$(compose ps --quiet api)
gateway=$(compose ps --quiet gateway)
stopped_at=$SECONDS
docker stop --timeout "$stop_timeout" "$gateway"
say "The public API is down."
docker stop --timeout "$stop_timeout" "$monolith"
say "The monolith is stopped."
say "Nothing to copy: the tariffs are reference data, which the service creates itself."

compose up --detach --wait
say "The public API is up again after $((SECONDS - stopped_at)) s."
