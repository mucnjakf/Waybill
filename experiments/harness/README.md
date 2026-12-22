# Measurement harness

Prepares and runs the stages for the measurements of [sections 5 and 6 of the preregistration](../../docs/preregistration.md). The final tags are not changed: whatever a trial needs on top of a tag comes from a second Compose file that the harness writes.

The campaign runs on the Mac Studio. The laptop only tries the harness out, and nothing measured on it is reported (§6.1). So nothing here depends on the machine: images are built on the machine that runs them, and the machine's resources come from a budgets file.

## Commands

From the repository root, with Docker, the pinned .NET SDK and the Aspire CLI:

```sh
dotnet run --project experiments/harness -- check --budgets experiments/harness/budgets.laptop.json
dotnet run --project experiments/harness -- build all
dotnet run --project experiments/harness -- build-times build-times --seed <seed>
dotnet run --project experiments/harness -- seed all --budgets experiments/harness/budgets.laptop.json
dotnet run --project experiments/harness -- up s2 --budgets experiments/harness/budgets.laptop.json --replicas 1
dotnet run --project experiments/harness -- load s2 --budgets experiments/harness/budgets.laptop.json --scenario steady --rate 120
dotnet run --project experiments/harness -- load s2 --budgets experiments/harness/budgets.laptop.json --scenario steady --rate 120 --fault fs3
dotnet run --project experiments/harness -- calibrate calibration --budgets experiments/harness/budgets.json --estimate <req/s>
dotnet run --project experiments/harness -- campaign final --budgets experiments/harness/budgets.json --lmax <L_max> --seed <seed>
dotnet run --project experiments/harness -- cut-over prepare --budgets experiments/harness/budgets.json
dotnet run --project experiments/harness -- cut-over run cut-overs --budgets experiments/harness/budgets.json --seed <seed>
dotnet run --project experiments/harness -- down s2
```

| Command | What it does |
|---|---|
| `check` | Shows how the budgets divide the Docker machine, and fails if they do not fit it |
| `build` | Checks the stage's tag out into a temporary worktree, builds its images with `aspire do prepare-compose` as the tag's `deploy/compose/README.md` says, and names them `waybill-harness/<image>:<stage>`, because every stage builds `<image>:latest` |
| `build-times` | Measures how long each stage's images take to build: five rounds with the stages in a random order, after one build of each that does not count. Into `results/<name>/build-times.csv` |
| `seed` | Starts only the database, fills it with the data generator of the stage's own tag, keeps the result in the volume `waybill-<stage>-seed`, and exports the pools |
| `pools` | Exports the pools of identifiers from the seed state again, and fails if they differ between the stages |
| `up` | Takes the other stages down, removes a load generator left running, copies the seed volume into the data volume, writes the second Compose file and starts the stage; returns once every service is healthy (§6.3, steps 1 and 2) |
| `load` | Runs one trial's load on the running stage with k6 (§6.3, steps 3 and 4), collects what the monitoring and the database recorded (step 5), and prints each phase, every container's CPU and memory and how the bookings ended. Refuses a stage that has not been started from its seed state since its last trial |
| `calibrate` | Searches L_max with S0 (§5.4) and derives L1 to L3 (see below) |
| `campaign` | Runs every trial of §5.3 in a seeded order, each through `up` and `load`, repeats the excluded ones, and continues after an interruption (see below) |
| `cut-over` | Replays the cut-over of every extraction and measures its downtime and data migration (§7.4, see below) |
| `down` | Stops the stage and removes its containers and the broker's volume |

Each stage runs as the Compose project `waybill-<stage>`. What the harness keeps of a stage is in `stages/<stage>/`, which Git ignores because of the generated passwords: the tag's Compose file, the env file with this stage's image names, the image digests with the commit and architecture they were built for (`images.json`), the data set's size and generator commit (`seed-data.json`), the pools with their sizes and digests (`pools/`, `pools.json`), and the second Compose file (`harness.json`).

## The second Compose file

| Setting | From |
|---|---|
| A CPU pool (cpuset) per tier: load generator, monitoring and mock services, data, gateway, application | `tiers` in the budgets file; consecutive CPUs from 0, in this order |
| A memory limit per container | the tier's memory divided evenly among its containers, so that every stage's tier has the same total. The data tier's memory is PostgreSQL's alone, the same in every stage; RabbitMQ, only in S2, has `brokerMemoryMiB` on top (`docs/deviations.md`, 21 Dec) |
| `Maximum Pool Size` in every application process's connection string | `poolSizes`; a process with messaging opens two pools of that size and one more connection, and every stage has the same total (PLAN decision 15) |
| PostgreSQL's `max_connections` and the data volume | `postgresMaxConnections`; the volume is the copy of the seed state |
| Replicas of the deployable hosting Tracking: the API in S0 and S1, the Tracking service in S2 | `--replicas`, at most `maxTrackingReplicas` (§5.3) |
| In the scalability scenario only: a CPU quota (`cpus`) for each replica, within the application tier's CPUs, so that a second replica adds as much CPU as the first has (§5.3). Without it the replicas share the tier's CPUs, and a second replica of S0's API, which has the whole tier already, could add nothing | `--tracking-cpus`; in a campaign `trackingReplicaCpus`, fixed at calibration (§5.4). `load` refuses a scalability trial on a stage without the quota, and any other trial on a stage with it |
| With two replicas: each of them as a destination of its own for the gateway, by its container's name in the gateway's service discovery. The tag gives the gateway only the service's name, and the pooled connections stayed with one replica (`docs/deviations.md`, 21 Dec) | `--replicas` |
| The monitoring, and in the gateway and every application process `OTEL_EXPORTER_OTLP_ENDPOINT`, `OTEL_SERVICE_NAME` and `OTEL_METRIC_EXPORT_INTERVAL` | see below |

## Budgets

`budgets.laptop.json` is for pilot runs only. The Mac's budgets go into `budgets.json` at calibration and are recorded in `docs/calibration.md`. `check` fails if the tiers take more CPUs or memory than Docker has, if the stages can open different numbers of connections, or if a stage with the most replicas can open more connections than PostgreSQL allows.

## The load

`load/waybill.js` is the workload of §5.2 and §5.3. k6 (`grafana/k6:2.4.0`) runs in a container of its own, on the stage's network and in the load generator's CPU pool and memory; the scripts (the requests themselves are in `load/operations.js`), the plan and the pools are copied into it and the results copied out, so no folder is shared with the container.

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

**Dropped iterations.** k6 drops an iteration when it has no free virtual user to start it with. While it is below its limit, that is the load generator failing, and more than 1 % of the planned iterations excludes the trial (§6.4). At its limit, every user is waiting for an answer, which happens only when the system leaves requests unanswered for seconds, as past capacity in a ramp or during a crash; those drops are the system's, and count as requests it did not serve, not against the trial (`docs/deviations.md`, 22 Dec). k6 records its active users every second, so `load` counts a drop as the system's when the samples just before or after it show the phase's limit.

## The faults

`--fault fs1|fs2|fs3` turns a steady trial into a fault scenario (§5.3). The stage must run with one replica. The fault takes the middle third of the measured window: with the protocol's 180 s, it starts 60 s into the window, and FS1 and FS2 last 60 s, as §5.3 registers them (`docs/deviations.md`, 21 Dec).

| Fault | Done by | How |
|---|---|---|
| FS1 payment outage | k6, in a scenario of its own | Reads the payment provider's behaviour at `/control/payments`, sets its failure rate to 1, and resets it after the fault's length |
| FS2 notification degradation | k6 | The same at `/control/notifications`: 2 s more latency and a failure rate of 0.5 |
| FS3 crash | the harness, when k6 prints that it is time | Kills the process of the deployable hosting Tracking from outside Docker (`docker run --pid=host … kill -9`), as the tags' `deploy/compose/README.md` describes, so that Docker restarts it; then waits until its health check passes again |

Every time is on the clock of the Docker machine, which k6 runs on: k6 records when it injected and removed FS1 and FS2, and FS3's times are Docker's, when the process exited, when the container started again, and when the first health check after that passed. The harness's own clock would place the kill late by the time the kill command takes. They are written to `faults.json`.

A fault trial starts k6 with all the virtual users it may need, one per request in flight at the 10 s timeout. When requests stall during a crash, k6 cannot start new users fast enough and drops iterations, although far from its limit (on the laptop, 97 of 3,500 in one FS3 trial, which would have excluded it). Each user takes about 1 MiB, so `load` refuses a trial whose users do not fit the load generator's memory.

After a fault trial `load` prints each operation's failed requests before, during and after the fault, and the rejected bookings by when they were made: O3 answers before the payment is decided, so FS1 shows in the bookings, not in the requests.

## The calibration

`calibrate <name> --estimate <req/s>` searches L_max (§5.4): the highest constant rate at which S0 meets the SLO (p95 at most 100 ms, errors at most 1 %, over all operations in the measured window, at the client) in three consecutive runs, in steps of 5 % of the estimate. Each run is a steady trial from the seed state with the protocol's phases; an excluded run (§6.4) is repeated and does not count. A step passes after three runs in a row that meet the SLO and fails at the first that does not; from the estimate the search goes up while steps pass, or down until one does. Iterations left unstarted with every virtual user waiting count as failed requests of unbounded latency. Every `load` also prints the SLO of its measured window.

In `results/<name>/`: `settings.json` (estimate, phases, budgets), every kept run in `runs.jsonl`, every exclusion in `exclusions.jsonl`, each run's results in its own folder, and at the end `calibration.json` with L_max, L1 to L3 and the ramp. The search depends only on the runs so far, so run again it continues. The values go into `docs/calibration.md` and `budgets.json` before the campaign.

## The campaign

`campaign <name>` runs the campaign into `results/<name>/`. Started with `--lmax` (from calibration, §5.4) and `--seed`, it draws the order of the trials and writes it to `campaign.json` with the budgets and the phase lengths; run again with the same name, it reads the order from there and continues, and refuses other budgets.

| Cell | Scenario | Rate | Trials per stage |
|---|---|---|---|
| `steady-l1`, `steady-l2`, `steady-l3` | steady | 0.30, 0.60, 0.85 × L_max | 5, 10, 5 |
| `capacity` | capacity | L_max | 10 |
| `scalability-1`, `scalability-2` | scalability, one and two replicas of the deployable hosting Tracking, each with the quota `trackingReplicaCpus` | L_max | 5 each |
| `fs1`, `fs2`, `fs3` | steady with the fault | 0.60 × L_max (L2) | 5 each |

That is 55 trials per stage, 165 in all. **The order** is randomised multiple interleaved trials (§6.3): round *r* holds every cell with at least *r* trials, the cells in a random order, and each cell runs once in every stage, the stages in a random order of their own. So every round holds every stage equally often, and each cell is spread over the whole campaign rather than run in one block.

**Every attempt** starts its stage from the seed state (`up`, with the cell's replicas), runs `load`, and checks the results. It is excluded and repeated when a container does not start, when k6 dropped more than 1 % of the planned iterations, when monitoring had a gap of more than 10 s, or when the harness failed otherwise, for example k6 stopping a trial or a fault that did not happen (§6.4). After three exclusions of one trial, or when a trial cannot run at all (the pools or the load generator's memory too small), the campaign stops for a person to look.

`log.jsonl` records every attempt as it starts and ends, with the reasons for each exclusion. An attempt started but not ended was interrupted; when the campaign continues it is logged as excluded and repeated. Each attempt's results are in a folder of their own, `<number>-<stage>-<cell>-<attempt>`; excluded attempts are kept, and the analysis reads only those the log keeps.

`--cells` and `--trials` run only some cells, with at most so many trials each, and `--warmup`, `--measure` and `--step` shorten the phases: only to try the harness out.

## The cut-overs

`cut-over` measures the downtime of the eight extractions (§7.4): the six of step 2, and Pricing and Notifications directly from S0 (§7.5).

`cut-over prepare` builds the ten versions that take part, seeds the seven an extraction starts from with the generator of their own tag, and takes each cut-over script from its end tag. It keeps what is there already. The probes use the pools of S0, so `seed s0` comes first.

`cut-over run <name> --seed <n>` replays each extraction five times into `results/<name>/`, every round holding each extraction once in a random order. Run again, it continues. One replay:

1. Starts the old version from its seed state, with the tiers' CPUs and memory. The settings are in a `docker-compose.override.yaml` beside the tag's Compose file, which Compose reads by itself, so that the tag's script runs unchanged.
2. Sends 20 probes per second to the operations of the extracted module, in turn (`load/cut-over.js`), from a k6 container on the system's network. Every probe opens its own connection: the restarted monolith can get the gateway's old address, and a connection kept open to it would go on answering 404. 15 s of warm-up are not judged; in the next 15 s every probe must succeed.
3. Runs `deploy/cut-over.sh <module>` of the end tag. `control-pricing-end` has no script, so the harness has one for it, `cut-over/pricing-from-s0.sh`, with the same steps. The mock providers keep running: they are not part of the system.
4. Goes on probing for 40 s, so that slow first requests of the new version count. In the last 10 s every probe must succeed.

A probe fails with an error, without an answer, or after more than 1 s, and stands for the 50 ms until the next one: the downtime is the number of failed probes times 50 ms (`docs/deviations.md`, 22 Dec). The wait includes the name resolution and the connection. The data migration is timed from the script's output, from the stop of the monolith until the data is moved and checked. A replay is excluded and repeated, up to three times, if the script fails, if a probe fails before the cut-over or at the end, or if k6 did not send every probe.

| File | Holds |
|---|---|
| `cut-overs.json` | The order of the replays, its seed and the budgets |
| `<number>-<extraction>-<attempt>/replay.json` | Downtime, failed probes by kind, the script's phases, exclusions, both versions' commits and images, the data set, the machine |
| `…/cut-over.log` | Every line of the script, with the seconds since it started |
| `…/probes.csv.gz` | Every probe: when it was sent, how long it waited, its operation and status |

`--extractions` and `--replays` run only some of them, to try the harness out. The Compose project is `waybill`, as in the tags, because their scripts look for it: a stack started by hand under that name is removed.

## The monitoring

Every stage runs with three more containers in the monitoring tier, beside the mock providers, on the stage's network. Their configuration is inline in the second Compose file.

| Container | Image | Does |
|---|---|---|
| `cadvisor` | `ghcr.io/google/cadvisor:v0.61.1` | CPU and memory of every container, every second |
| `prometheus` | `prom/prometheus:v3.17.0` | Scrapes cAdvisor every second; receives the services' metrics through its OTLP receiver |
| `otel-collector` | `otel/opentelemetry-collector-contrib:0.167.0` | Receives the services' metrics, traces and logs over OTLP; passes the metrics to Prometheus and writes traces and logs to zstd files |

The images run as the tags build them. The tags already export telemetry when `OTEL_EXPORTER_OTLP_ENDPOINT` is set; the harness also names each service, because the generated Compose files do not, and has the services export their metrics every 5 s instead of every 60 s. What a stage exports is what its tag exports: HTTP requests, the HTTP client, the runtime, and in S1 and S2 Wolverine's metrics, but no spans of Wolverine's messages, whose source the tags do not register.

The collector names every process by its address on the stage's network (`service.instance.id`), so that the replicas of a scaled service keep their metrics apart. Compose cannot give replicas different settings, and starting the processes through a shell to set it would drop the variables whose names have a hyphen, among them the service discovery's, so the payment provider could not be found (tried on the laptop, 21 Dec: every booking was rejected). `containers.csv` maps the addresses to the containers.

## Results

A trial's results go to `results/<stage>-<scenario>-<time>/`, or in a campaign to `results/<campaign>/<number>-<stage>-<cell>-<attempt>/`, which Git ignores:

| File | Holds |
|---|---|
| `requests.csv.gz` | Every sample k6 records, with millisecond time stamps, tagged with the operation and the phase (k6's scenario) |
| `summary.json` | k6's summary, with every phase on its own |
| `plan.json` | The phases and the block of the mix |
| `cadvisor.json.gz` | Raw cAdvisor samples of the stage's containers and the load generator since the stage started, as Prometheus returns them |
| `service-metrics.json.gz` | Raw samples of the services' metrics since the stage started |
| `bookings.csv` | Every shipment booked since the stage started, with its status and the times it was created, confirmed or rejected: booking completion (§4) |
| `containers.csv` | Every container with its service and address |
| `faults.json` | Fault trials: when the fault was injected and removed, or when the killed process exited, restarted and was healthy again |
| `telemetry/` | `traces.jsonl.zst` and `logs.jsonl.zst`, as the collector wrote them |
| `trial.json` | Stage, scenario, rate, fault, replicas, start and end; the stage's tag, commit and image digests; the data set's size and generator commit; the digests of k6's and the monitoring's images and of the pools; Docker's machine (version, operating system, kernel, architecture, CPUs, memory), the host, and the harness's commit (§6.5) |

`load` reports a trial to exclude when k6 dropped more than 1 % of the planned iterations below its limit of virtual users, or when cAdvisor has a gap of more than 10 s for any container in the measured window (§6.4). It also prints how the bookings ended: O3 answers before the booking is decided, so a booking refused for a reason of the harness looks like a success to k6.
