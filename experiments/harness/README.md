# Measurement harness

Prepares and runs the stages for the measurements of [sections 5 and 6 of the preregistration](../../docs/preregistration.md). The final tags are not changed: whatever a trial needs on top of a tag comes from a second Compose file that the harness writes.

The campaign runs on the Mac Studio. The laptop only tries the harness out, and nothing measured on it is reported (§6.1). So nothing here depends on the machine: images are built on the machine that runs them, and the machine's resources come from a budgets file.

## Commands

From the repository root, with Docker, the pinned .NET SDK and the Aspire CLI:

```sh
dotnet run --project experiments/harness -- check --budgets experiments/harness/budgets.laptop.json
dotnet run --project experiments/harness -- build all
dotnet run --project experiments/harness -- seed all --budgets experiments/harness/budgets.laptop.json
dotnet run --project experiments/harness -- up s2 --budgets experiments/harness/budgets.laptop.json --replicas 1
dotnet run --project experiments/harness -- down s2
```

| Command | What it does |
|---|---|
| `check` | Shows how the budgets divide the Docker machine, and fails if they do not fit it |
| `build` | Checks the stage's tag out into a temporary worktree, builds its images with `aspire do prepare-compose` as the tag's `deploy/compose/README.md` says, and names them `waybill-harness/<image>:<stage>`, because every stage builds `<image>:latest` |
| `seed` | Starts only the database, fills it with the data generator of the stage's own tag, and keeps the result in the volume `waybill-<stage>-seed` |
| `up` | Copies the seed volume into the data volume, writes the second Compose file and starts the stage; returns once every service is healthy (§6.3, steps 1 and 2) |
| `down` | Stops the stage and removes its containers and the broker's volume |

Each stage runs as the Compose project `waybill-<stage>`. What the harness keeps of a stage is in `stages/<stage>/`, which Git ignores because of the generated passwords: the tag's Compose file, the env file with this stage's image names, the image digests with the commit and architecture they were built for (`images.json`), the data set's size and generator commit (`seed-data.json`), and the second Compose file (`harness.json`).

## The second Compose file

| Setting | From |
|---|---|
| A CPU pool (cpuset) per tier: load generator, monitoring and mock services, data, gateway, application | `tiers` in the budgets file; consecutive CPUs from 0, in this order |
| A memory limit per container | the tier's memory divided evenly among its containers, so that every stage's tier has the same total. The data tier's memory is PostgreSQL's alone, the same in every stage; RabbitMQ, only in S2, has `brokerMemoryMiB` on top (Filip, 21 Dec) |
| `Maximum Pool Size` in every application process's connection string | `poolSizes`; a process with messaging opens two pools of that size and one more connection, and every stage has the same total (PLAN decision 15) |
| PostgreSQL's `max_connections` and the data volume | `postgresMaxConnections`; the volume is the copy of the seed state |
| Replicas of the deployable hosting Tracking: the API in S0 and S1, the Tracking service in S2 | `--replicas`, at most `maxTrackingReplicas` (§5.3) |

## Budgets

`budgets.laptop.json` is for pilot runs only. The Mac's budgets go into `budgets.json` at calibration and are recorded in `docs/calibration.md`. `check` fails if the tiers take more CPUs or memory than Docker has, if the stages can open different numbers of connections, or if a stage with the most replicas can open more connections than PostgreSQL allows.
