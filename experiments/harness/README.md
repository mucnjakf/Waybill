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
dotnet run --project experiments/harness -- load s2 --budgets experiments/harness/budgets.laptop.json --scenario steady --rate 120
dotnet run --project experiments/harness -- down s2
```

| Command | What it does |
|---|---|
| `check` | Shows how the budgets divide the Docker machine, and fails if they do not fit it |
| `build` | Checks the stage's tag out into a temporary worktree, builds its images with `aspire do prepare-compose` as the tag's `deploy/compose/README.md` says, and names them `waybill-harness/<image>:<stage>`, because every stage builds `<image>:latest` |
| `seed` | Starts only the database, fills it with the data generator of the stage's own tag, keeps the result in the volume `waybill-<stage>-seed`, and exports the pools |
| `pools` | Exports the pools of identifiers from the seed state again, and fails if they differ between the stages |
| `up` | Takes the other stages down, copies the seed volume into the data volume, writes the second Compose file and starts the stage; returns once every service is healthy (§6.3, steps 1 and 2) |
| `load` | Runs one trial's load on the running stage with k6 (§6.3, steps 3 and 4), and prints each phase. Refuses a stage that has not been started from its seed state since its last trial |
| `down` | Stops the stage and removes its containers and the broker's volume |

Each stage runs as the Compose project `waybill-<stage>`. What the harness keeps of a stage is in `stages/<stage>/`, which Git ignores because of the generated passwords: the tag's Compose file, the env file with this stage's image names, the image digests with the commit and architecture they were built for (`images.json`), the data set's size and generator commit (`seed-data.json`), the pools with their sizes and digests (`pools/`, `pools.json`), and the second Compose file (`harness.json`).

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

## The load

`load/waybill.js` is the workload of §5.2 and §5.3. k6 (`grafana/k6:2.4.0`) runs in a container of its own, on the stage's network and in the load generator's CPU pool and memory; the script, the plan and the pools are copied into it and the results copied out, so no folder is shared with the container.

| Scenario | `--rate` | Phases | Mix |
|---|---|---|---|
| `steady` | the constant rate: L1, L2 or L3; L2 for the fault scenarios | 60 s of warm-up, 180 s measured | §5.2: O1 65 %, O3 10 %, O5 8 %, O9 6 %, O2 5 %, O10 5 %, O4 1 % |
| `capacity` | L_max | 60 s of warm-up at 0.5 × L_max, then 10 steps of 60 s from 0.5 to 2.0 × L_max | §5.2 |
| `scalability` | L_max | as `capacity` | O1 90 %; the others keep their shares relative to each other in the other 10 %: O3 2.9 %, O5 2.3 %, O9 1.7 %, O2 1.4 %, O10 1.4 %, O4 0.3 % |

`--warmup`, `--measure` and `--step` shorten the phases, only to try the harness out; it says so when they are used.

**The same requests in every stage.** Every request has a position in one sequence. The operations are assigned in blocks of 1,000, each holding every operation exactly as often as its share, in an order shuffled once with the data set's seed. The position also gives the operation's own count, which picks the identifiers from the pools:

| Operation | Pool | Use |
|---|---|---|
| O1 get tracking timeline, O2 get shipment | all 100,000 tracking numbers and shipments | in turn, again from the start when used up |
| O9 confirm pickup | shipments awaiting pickup, with their assigned courier | once each, from the start |
| O4 cancel shipment | the same pool | once each, from the end, so never one that O9 takes |
| O10 record delivery attempt | shipments in transit | once each; 85 % delivered, 15 % a failed attempt |
| O3 book shipment, O5 get quote | bookable pickup slots by delivery area | a sender from the generator's 20 cities by size, a slot of the sender's area in turn; 8 % of recipients abroad |

The pools are exported from each stage's seed state, shuffled with the same seed, and must be identical in every stage: `pools` compares their SHA-256 digests. Before a trial, `load` checks that the pools suffice for every position it may use; each phase reserves one position more than its rate times its duration, because k6 can start one more iteration at the boundary. The script stops the trial if a phase ever runs past its positions.

A request still unanswered after 10 s counts as failed. That is far above the SLO's 100 ms, so it decides nothing, but it bounds the virtual users k6 needs when the system falls behind: each phase starts with enough for its rate at 500 ms per request and may grow to one per request in flight at the timeout.

**Results** go to `results/<stage>-<scenario>-<time>/`, which Git ignores: `requests.csv.gz` (every sample k6 records, with millisecond time stamps, tagged with the operation and the phase), `summary.json` (k6's summary, with every phase on its own), `plan.json` (the phases and the block) and `trial.json` (stage, scenario, rate, replicas, k6's image digest, the pools' digests). `load` reports a trial to exclude when k6 dropped more than 1 % of the planned iterations (§6.4).
