# Waybill

A parcel delivery system built three times: as a monolith, as a modular monolith, and as microservices.

Waybill is the reference application and experiment for the graduation thesis *Incremental migration and comparative evaluation of monolithic, modular monolithic and microservice architectures* (Algebra Bernays University). The system is migrated step by step, first from a monolith to a modular monolith and then to microservices, one module at a time behind a gateway. Every stage is measured as a running system, and every migration step is measured for its cost.

## Status

- **S0, the monolith:** complete, tagged `s0-final`.
- **S1, the modular monolith:** complete, tagged `s1-final`. Integration events go through a transactional outbox (Wolverine) instead of being dispatched synchronously. All six contexts (Pricing, Tracking, Notifications, Billing, Delivery and Shipments) are modules, each with its own schema; the API only wires them together. Booking is a saga: the request checks the pickup slot, obtains the quote and saves the shipment as pending, and the payment and the pickup are then reserved step by step through durable messages, with the payment voided if the slot is full. Architecture tests check what every project may reference and use, and every integration test fails if a module's SQL leaves its own schema.
- **S2, the microservices:** complete, tagged `s2-final`. Every module is a service with its own database, behind the gateway. Integration events go through RabbitMQ, with a queue per consuming context. Booking asks Delivery about the pickup slot and Pricing for the quote over HTTP, and the booking saga exchanges its messages with Billing and Delivery over RabbitMQ. A cancellation asks Delivery over RabbitMQ and waits for the answer, 3 s at most.
- **Measurements:** the control path, the feature changes, the regression replays and the static metrics are done. The tools for load, faults and cut-overs are built and tried; the campaign has not been run yet.

## Contents

| Path | Purpose |
|---|---|
| [`docs/preregistration.md`](docs/preregistration.md) | Research questions, hypotheses, thresholds and procedures, fixed before any code was written |
| [`docs/deviations.md`](docs/deviations.md) | Log of changes to the protocol after preregistration |
| [`src/`](src) | The application: the shared kernel, the building blocks every module uses, the modules (`src/Modules`), each with its service, the gateway and the Aspire host |
| [`tests/`](tests) | Unit, integration, service and architecture tests, and the acceptance suite shared by every stage |
| [`tools/`](tools) | The simulated external providers and the seed data generator |
| [`deploy/`](deploy) | The Docker Compose deployment used for measurement, and the script that cuts over to a version with one more service |
| [`experiments/harness/`](experiments/harness) | Builds, seeds and runs the stages under load and faults, and replays the cut-overs |
| [`experiments/analysis/`](experiments/analysis) | Static metrics, statistics, decision rules and figures; the results counted from the code are in `results/static/` |
| [`experiments/regression-replay/`](experiments/regression-replay) | The acceptance suite on every commit of the migration steps and the feature changes, with the results |
| [`experiments/planted-mistakes/`](experiments/planted-mistakes) | How many deliberate mistakes the acceptance suite finds, with the results |

## Development

Requires the .NET SDK pinned in `global.json`, the Aspire CLI and Docker.

- **Run the system:** `aspire run`, from the repository root.
- **Test:** `dotnet test --solution Waybill.slnx`. The acceptance suite starts the whole system under Aspire.
- **Check formatting:** `dotnet csharpier check .`
- **Add a migration** to a module's schema: `dotnet ef migrations add <Name> --project <the module's Infrastructure project> --output-dir Persistence/Migrations`. Each service migrates its schema on start. Shipments keeps the monolith's migrations, and the first migration of every other module takes its tables over from the monolith's schema, if they are there.
- **Regenerate the message handler code** after adding, removing or changing a message handler or the messaging configuration: `dotnet run --project src/Modules/<Module>/Waybill.<Module>.Service -- codegen write`, for every service except Pricing, which handles no messages. Every environment runs this pre-generated code (`Internal/Generated` in the service), and a service refuses to start if it is missing. The command needs two connection strings but neither a running database nor a broker, for example `ConnectionStrings__waybill="Host=localhost;Database=codegen;Username=codegen;Password=codegen"` and `ConnectionStrings__rabbitmq="amqp://localhost"`.

## Running a stage

Each stage is a tag on `main`: `s0-final` (the monolith), `s1-final` (the modular monolith) and `s2-final` (the microservices). Every commit on `main` runs and passes every test. The feature experiments are branches from these tags (`exp/F<n>-S<m>`). The control path extracts Pricing and Notifications directly from the monolith, to compare the cost. Each is a branch from `s0-final` that is never merged: `control/pricing` up to the tag `control-pricing-end`, and `control/notifications` up to `control-notifications-end`.

Check a stage out into a folder of its own with a worktree, so the main checkout stays as it is, and run it from there:

```sh
git worktree add ../waybill-s0 s0-final
cd ../waybill-s0
aspire run
```

A tag keeps its package versions. If NuGet reports a vulnerability in one of them that was published later, the build stops, because warnings are errors; set the environment variable `NuGetAudit=false` for it. The tools in `experiments/` do so themselves.

`aspire run` starts the database, the broker (from step 2 on), the mock providers, the application and the gateway, and opens the Aspire dashboard. To run a stage the way it is measured, start its Docker Compose deployment instead ([`deploy/compose/`](deploy/compose)).

Run one stage at a time: every stage uses the same Compose project name and the same host ports (gateway 5100, mock providers 5300). Remove the folder afterwards with `git worktree remove ../waybill-s0`.

## License

[MIT](LICENSE)
