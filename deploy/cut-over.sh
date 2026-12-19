#!/usr/bin/env bash
#
# Replaces the running version by one in which a module has become a service, and moves the module's
# data into the service's own database. The public API is down while the script says so.
#
# Usage, from the root of a checkout of the new version, after `aspire do prepare-compose`:
#
#   deploy/cut-over.sh notifications
#
# The module's schema, its new database and its service all have this name. Shipments comes last and
# has nothing to move: its service replaces what is left of the monolith and takes over its database,
# which is renamed.

set -euo pipefail

module=${1:?"usage: deploy/cut-over.sh <module>"}
monolith_database=waybill
drain_timeout=300

compose() {
  docker compose --project-directory deploy/compose --env-file deploy/compose/.env.Production "$@"
}

# The running container of a service of the old version, which the new Compose file may not know.
old_container() {
  docker ps --quiet --filter label=com.docker.compose.project=waybill \
    --filter "label=com.docker.compose.service=$1"
}

takes_the_monoliths_database() {
  [ "$module" = shipments ]
}

# The server asks for the password on local connections too.
in_postgres() {
  compose exec -T --env PGPASSWORD="$POSTGRES_PASSWORD" postgres "$@"
}

sql() {
  in_postgres psql --username postgres --dbname "$1" --no-psqlrc --quiet --tuples-only --no-align \
    --set ON_ERROR_STOP=1 --command "$2"
}

say() {
  echo "[${SECONDS} s] $*"
}

# Messages stored in the monolith's database and not handled yet. Those still in a queue of the broker
# are not counted: they stay there for the service.
stored_messages() {
  sql "$monolith_database" "
    SELECT (SELECT count(*) FROM wolverine.wolverine_incoming_envelopes WHERE status <> 'Handled')
         + (SELECT count(*) FROM wolverine.wolverine_outgoing_envelopes)"
}

# One line per table of the module: its name and its number of rows.
row_counts() {
  sql "$1" "
    SELECT tablename, (xpath('//n/text()', query_to_xml(
             format('SELECT count(*) AS n FROM %I.%I', schemaname, tablename), true, false, '')))[1]
    FROM pg_tables WHERE schemaname = '$module' ORDER BY tablename"
}

# Until the new version starts, the old containers are only stopped, and the old data is untouched.
# The new monolith drops that data when it starts.
roll_back() {
  trap - EXIT
  say "Failed. Starting the old version again."
  # Not through Compose: the new file makes the gateway depend on a service that does not exist yet.
  docker start "$monolith" "$gateway"
  takes_the_monoliths_database || in_postgres dropdb --username postgres --if-exists "$module"
  exit 1
}

# --- 1. Prepare, while the old version runs -------------------------------------------------------

# The data tier keeps the passwords it was created with, not those of the new checkout.
POSTGRES_PASSWORD=$(compose exec -T postgres printenv POSTGRES_PASSWORD)
export POSTGRES_PASSWORD
if [ -n "$(compose ps --quiet rabbitmq)" ]; then
  RABBITMQ_PASSWORD=$(compose exec -T rabbitmq printenv RABBITMQ_DEFAULT_PASS)
  export RABBITMQ_PASSWORD
fi

failed=$(sql "$monolith_database" "SELECT count(*) FROM wolverine.wolverine_dead_letters")
if [ "$failed" -ne 0 ]; then
  echo "The error queue holds $failed messages. Replay or delete them first: the new service will not see them." >&2
  exit 1
fi

compose up --detach --wait --no-recreate postgres rabbitmq
if takes_the_monoliths_database; then
  say "The broker runs."
else
  in_postgres createdb --username postgres "$module"
  say "The broker runs and the database '$module' exists."
fi

# --- 2. Stop the requests and let the monolith finish ---------------------------------------------

monolith=$(old_container api)
gateway=$(old_container gateway)
if [ -z "$monolith" ] || [ -z "$gateway" ]; then
  echo "The old version does not run: no container of the API or of the gateway." >&2
  exit 1
fi
# On EXIT, because a trap on ERR does not run for a command that fails inside a function.
trap roll_back EXIT
stopped_at=$SECONDS
docker stop "$gateway"
say "The public API is down."

until [ "$(stored_messages)" -eq 0 ]; do
  [ $((SECONDS - stopped_at)) -lt "$drain_timeout" ]
  sleep 0.5
done
docker stop "$monolith"
[ "$(stored_messages)" -eq 0 ]
say "Every stored message is handled and the monolith is stopped."

# --- 3. Move the data -----------------------------------------------------------------------------

if takes_the_monoliths_database; then
  sql postgres "ALTER DATABASE $monolith_database RENAME TO $module"
  say "Nothing to copy: the monolith's database is now called '$module'."
elif [ "$module" = pricing ]; then
  say "Nothing to copy: the tariffs are reference data, which the service creates itself."
else
  in_postgres bash -o pipefail -c "
    pg_dump --username postgres --schema '$module' '$monolith_database' |
      psql --username postgres --dbname '$module' --no-psqlrc --quiet --set ON_ERROR_STOP=1 --output /dev/null"
  sql "$module" "ANALYZE"

  # Compared before the new version starts, because it drops the old copy.
  old_rows=$(row_counts "$monolith_database")
  [ -n "$old_rows" ]
  [ "$old_rows" = "$(row_counts "$module")" ]
  say "Copied, with the same number of rows in both databases:"
  echo "$old_rows"
fi

# --- 4. Start the new version; the gateway starts last --------------------------------------------

# With Shipments, the monolith's container is no longer part of the deployment.
trap - EXIT
compose up --detach --wait --remove-orphans
say "The public API is up again after $((SECONDS - stopped_at)) s."
