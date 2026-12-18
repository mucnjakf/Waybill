# Waybill

A parcel delivery system built three times: as a monolith, as a modular monolith, and as microservices.

Waybill is the reference application and experiment for the graduation thesis *Incremental migration and comparative evaluation of monolithic, modular monolithic and microservice architectures* (Algebra Bernays University). The system is migrated step by step, first from a monolith to a modular monolith and then to microservices, one module at a time behind a gateway. Every stage is measured as a running system, and every migration step is measured for its cost.

## Status

- **S0, the monolith:** complete, tagged `s0-final`.
- **Step 1, S0 to the modular monolith S1:** in progress. Domain events now go through a transactional outbox (Wolverine) instead of being dispatched synchronously. Pricing is the first module extracted, with its own schema; the other contexts follow one at a time.

## Contents

| Path | Purpose |
|---|---|
| [`docs/preregistration.md`](docs/preregistration.md) | Research questions, hypotheses, thresholds and procedures, fixed before any code was written |
| [`docs/deviations.md`](docs/deviations.md) | Log of changes to the protocol after preregistration |
| [`src/`](src) | The application: the shared kernel, the building blocks every module uses, the modules (`src/Modules`), the contexts not yet extracted (domain, application layer, infrastructure, API), the gateway and the Aspire host |
| [`tests/`](tests) | Unit, integration, API and architecture tests, and the acceptance suite shared by every stage |
| [`tools/`](tools) | The simulated external providers and the seed data generator |
| [`deploy/compose/`](deploy/compose) | The Docker Compose deployment used for measurement |

## Development

Requires the .NET SDK pinned in `global.json`, the Aspire CLI and Docker.

- **Run the system:** `aspire run`, from the repository root.
- **Test:** `dotnet test --solution Waybill.slnx`. The acceptance suite starts the whole system under Aspire.
- **Check formatting:** `dotnet csharpier check .`
- **Add a migration** to a module's schema: `dotnet ef migrations add <Name> --project <the module's Infrastructure project> --output-dir Persistence/Migrations`. The API migrates the schemas on start, the contexts not yet extracted first, because a module's first migration takes its tables over from their schema.
- **Regenerate the message handler code** after adding, removing or changing a message handler or the messaging configuration: `dotnet run --project src/Waybill.Api -- codegen write`. Every environment runs this pre-generated code (`src/Waybill.Api/Internal/Generated`), and the API refuses to start if it is missing. The command needs a connection string but no running database, for example `ConnectionStrings__waybill="Host=localhost;Database=codegen;Username=codegen;Password=codegen"`.

## License

[MIT](LICENSE)
