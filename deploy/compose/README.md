# Docker Compose deployment

The deployment used for measurement. `docker-compose.yaml` is generated from the AppHost (`src/Waybill.AppHost`); change the AppHost, not this file, and regenerate.

## Build and start

From the repository root:

```sh
aspire do prepare-compose -o deploy/compose
docker compose --project-directory deploy/compose --env-file deploy/compose/.env.Production up --detach --wait
```

The first command builds the service images (`api:latest`, `notifications:latest`, `gateway:latest`, `external-systems:latest`) and writes `docker-compose.yaml` and `.env.Production`. The second starts the stack and returns once every service is healthy. `.env.Production` holds the image names, the ports and the generated passwords of the database and the broker; Git ignores it.

Every service has a health check and restarts after a crash, and starts only after the services it depends on are healthy.

| Service | Host port | Purpose |
|---|---|---|
| gateway | 5100 | The public API |
| external-systems | 5300 | The mock providers and their fault-injection endpoints, `/control/{payments\|notifications}` |

## Run the acceptance suite against it

```sh
WAYBILL_GATEWAY_URL=http://localhost:5100 dotnet test --project tests/Waybill.AcceptanceTests
```

## Cut over from the version without the service

Moves Notifications out of the running monolith, with its data. The old version runs as a Compose stack; the checkout is the version in which Notifications is a service. From its repository root:

```sh
aspire do prepare-compose -o deploy/compose
deploy/cut-over.sh
```

1. The broker and the service are started. The service creates its tables and its queue. The old version still runs.
2. The gateway is stopped, so no request comes in, and then the monolith.
3. The notifications and the contacts of every confirmed shipment are copied into the service's database, and the rows are counted on both sides.
4. The new version starts, the gateway last.

The public API is down from step 2 to step 4; the script prints how long. If something fails before step 4, it starts the old version again and removes the broker, the service and its database. In step 4 the new monolith drops its old copy of the notifications, so from then on there is no way back. For the same reason, never start the new version on the old database without this script: the notifications would be dropped without having been copied.

## Crash a container (FS3)

Docker treats `docker kill` as a manual stop and does not apply the restart policy. To crash a service the way a fault would, kill its process from outside Docker:

```sh
docker run --rm --pid=host --privileged alpine:3 kill -9 "$(docker inspect --format '{{.State.Pid}}' waybill-api-1)"
```

## Stop

```sh
docker compose --project-directory deploy/compose --env-file deploy/compose/.env.Production down --volumes
```
