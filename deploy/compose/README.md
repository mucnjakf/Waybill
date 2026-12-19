# Docker Compose deployment

The deployment used for measurement. `docker-compose.yaml` is generated from the AppHost (`src/Waybill.AppHost`); change the AppHost, not this file, and regenerate.

## Build and start

From the repository root:

```sh
aspire do prepare-compose -o deploy/compose
docker compose --project-directory deploy/compose --env-file deploy/compose/.env.Production up --detach --wait
```

The first command builds the service images (`shipments:latest`, `notifications:latest`, `tracking:latest`, `pricing:latest`, `billing:latest`, `delivery:latest`, `gateway:latest`, `external-systems:latest`) and writes `docker-compose.yaml` and `.env.Production`. The second starts the stack and returns once every service is healthy. `.env.Production` holds the image names, the ports and the generated passwords of the database and the broker; Git ignores it.

Every service has a health check and restarts after a crash, and starts only after the services it depends on are healthy.

| Service | Host port | Purpose |
|---|---|---|
| gateway | 5100 | The public API |
| external-systems | 5300 | The mock providers and their fault-injection endpoints, `/control/{payments\|notifications}` |

## Run the acceptance suite against it

```sh
WAYBILL_GATEWAY_URL=http://localhost:5100 dotnet test --project tests/Waybill.AcceptanceTests
```

## Cut over from an older version

Moves a module out of the running monolith into its own service, with its data. The older version runs as a Compose stack; the checkout is the version in which the module is a service. From its repository root:

```sh
aspire do prepare-compose -o deploy/compose
deploy/cut-over.sh notifications
```

1. The broker is started, if there is none yet, and the service's database is created. The old version still runs.
2. The gateway is stopped, so no request comes in. Once the monolith has handled every message it had stored, it is stopped too.
3. The module's schema is copied into the new database with `pg_dump`, migration history included, and the rows of every table are counted on both sides. Pricing copies nothing: its tariffs are reference data, which the service creates itself.
4. The new version starts, the gateway last.

The public API is down from step 2 to step 4; the script prints how long. If something fails before step 4, it starts the old version again and removes the new database. In step 4 the new monolith drops its old copy of the data, so from then on there is no way back. For the same reason, never start the new version on the old database without this script: the data would be dropped without having been copied.

Shipments comes last and differs: `deploy/cut-over.sh shipments` creates no database and copies nothing. Its service replaces what is left of the monolith and takes over its database, which the script renames from `waybill` to `shipments` while the monolith is stopped. Started without the script, the new version would create an empty database `shipments` and leave the old data in `waybill`.

## Crash a container (FS3)

Docker treats `docker kill` as a manual stop and does not apply the restart policy. To crash a service the way a fault would, kill its process from outside Docker:

```sh
docker run --rm --pid=host --privileged alpine:3 kill -9 "$(docker inspect --format '{{.State.Pid}}' waybill-shipments-1)"
```

## Stop

```sh
docker compose --project-directory deploy/compose --env-file deploy/compose/.env.Production down --volumes
```
