#!/usr/bin/env bash
#
# Replaces the running version by one in which Notifications is a service, and copies its data into the
# service's own database. The public API is down while the script says so.
#
# Usage, from the root of a checkout of the new version, after `aspire do prepare-compose`:
#
#   deploy/cut-over.sh

set -euo pipefail

# Longer than any request takes, so that the old version answers those it has already accepted.
stop_timeout=60

compose() {
  docker compose --project-directory deploy/compose --env-file deploy/compose/.env.Production "$@"
}

# The server asks for the password on local connections too.
in_postgres() {
  compose exec -T --env PGPASSWORD="$POSTGRES_PASSWORD" postgres "$@"
}

psql="psql --username postgres --no-psqlrc --quiet --tuples-only --no-align --set ON_ERROR_STOP=1"

sql() {
  in_postgres $psql --dbname "$1" --command "$2"
}

# Copies the result of a query on the monolith's database into a table of the service, whose columns
# have the same names. Both must then hold the same number of rows.
copy() {
  local table=$1 columns=$2 query=$3 rows
  in_postgres bash -o pipefail -c "
    $psql --dbname waybill --command \"COPY ($query) TO STDOUT\" |
      $psql --dbname notifications --command \"COPY notifications.$table ($columns) FROM STDIN\""
  rows=$(sql waybill "SELECT count(*) FROM ($query) AS copied")
  [ "$rows" -eq "$(sql notifications "SELECT count(*) FROM notifications.$table")" ]
  say "Copied $rows rows into $table."
}

say() {
  echo "[${SECONDS} s] $*"
}

# Until the new version starts, the old containers are only stopped, and the old data is untouched.
# The new monolith drops its notifications when it starts.
roll_back() {
  trap - EXIT
  say "Failed. Starting the old version again."
  # Not through Compose: the new file describes the new version.
  docker start "$monolith" "$gateway"
  compose rm --stop --force --volumes notifications rabbitmq
  in_postgres dropdb --username postgres --if-exists notifications
  exit 1
}

# --- 1. Start the broker and the service, while the old version runs ------------------------------

# The database server keeps the password it was created with, not that of the new checkout.
POSTGRES_PASSWORD=$(compose exec -T postgres printenv POSTGRES_PASSWORD)
export POSTGRES_PASSWORD

monolith=$(compose ps --quiet api)
gateway=$(compose ps --quiet gateway)
if [ -z "$monolith" ] || [ -z "$gateway" ]; then
  echo "The old version does not run: no container of the API or of the gateway." >&2
  exit 1
fi

# The service creates its tables and its queue, which must exist before the first event is published.
compose up --detach --wait --no-recreate notifications
say "The broker and the Notifications service run."

# --- 2. Stop the requests and the monolith --------------------------------------------------------

# On EXIT, because a trap on ERR does not run for a command that fails inside a function.
trap roll_back EXIT
stopped_at=$SECONDS
docker stop --timeout "$stop_timeout" "$gateway"
say "The public API is down."
# The monolith sends its notifications within the request, so none is left when it has stopped.
docker stop --timeout "$stop_timeout" "$monolith"

# --- 3. Copy the data -----------------------------------------------------------------------------

columns="id, shipment_id, channel, recipient, template, status, created_at, provider_message_id, error"
copy notifications "$columns" "SELECT $columns FROM waybill.notifications"

# The service learns the contacts of a shipment from its confirmation, so it needs those of every
# shipment confirmed before.
columns="shipment_id, sender_email, recipient_email, recipient_phone"
copy shipment_contacts "$columns" "
  SELECT id AS shipment_id, sender_email, recipient_email, recipient_phone
  FROM waybill.shipments WHERE confirmed_at IS NOT NULL"
sql notifications "ANALYZE"

# --- 4. Start the new version; the gateway starts last --------------------------------------------

trap - EXIT
compose up --detach --wait
say "The public API is up again after $((SECONDS - stopped_at)) s."
