# Docker Compose deployment

The deployment used for measurement. `docker-compose.yaml` is generated from the AppHost (`src/Waybill.AppHost`); change the AppHost, not this file, and regenerate.

## Build and start

From the repository root:

```sh
aspire do prepare-compose -o deploy/compose
docker compose --project-directory deploy/compose --env-file deploy/compose/.env.Production up --detach --wait
```

The first command builds the service images (`api:latest`, `pricing:latest`, `gateway:latest`, `external-systems:latest`) and writes `docker-compose.yaml` and `.env.Production`. The second starts the stack and returns once every service is healthy. `.env.Production` holds the image names, the ports and a generated database password; Git ignores it.

Every service has a health check and restarts after a crash, and starts only after the services it depends on are healthy.

| Service | Host port | Purpose |
|---|---|---|
| gateway | 5100 | The public API |
| external-systems | 5300 | The mock providers and their fault-injection endpoints, `/control/{payments\|notifications}` |

## Run the acceptance suite against it

```sh
WAYBILL_GATEWAY_URL=http://localhost:5100 dotnet test --project tests/Waybill.AcceptanceTests
```

## Crash a container (FS3)

Docker treats `docker kill` as a manual stop and does not apply the restart policy. To crash a service the way a fault would, kill its process from outside Docker:

```sh
docker run --rm --pid=host --privileged alpine:3 kill -9 "$(docker inspect --format '{{.State.Pid}}' waybill-api-1)"
```

## Stop

```sh
docker compose --project-directory deploy/compose --env-file deploy/compose/.env.Production down --volumes
```
