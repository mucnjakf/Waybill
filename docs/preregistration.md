# Preregistration

**Incremental migration and comparative evaluation of monolithic, modular monolithic and microservice architectures**

Filip Mučnjak · Mentor: Danijel Kučak · Algebra Bernays University, Graduate study programme Applied Computer Engineering, Software Engineering

Version 1.0 · 28 November 2026

This document is committed and tagged `prereg-v1` before any application code is written. Any later change to the protocol is recorded in `docs/deviations.md`. Hypotheses, thresholds and decision rules do not change once data collection begins.

---

## 1. Objective

The study measures how the architectural style and the migration path affect the quality and cost of a business application. It also tests whether a modular monolith combines the strengths of the monolithic and microservice styles.

The application is built three times:

1. as a monolith (S0);
2. migrated to a modular monolith (S1);
3. migrated to microservices (S2), one module at a time, behind a gateway.

The domain model, use cases and public API stay the same in every stage, so the measured differences can be attributed to the architectural style.

## 2. Research questions and hypotheses

- **RQ1.** How do S0, S1 and S2 differ in performance, resource use and cost, scalability and resilience to faults?
- **RQ2.** How do they differ in maintainability, measured by inter-module coupling and the size of feature changes?
- **RQ3.** What does each migration step cost? Does the cost of extracting a module into a service depend on whether it is extracted from S1 or directly from S0?

**Central hypothesis H.** The modular monolith combines the strengths of the monolithic and microservice architectures. H is supported only if the precondition P and all three sub-hypotheses H1–H3 hold. The decision rules are in §9.2.

| | Statement |
|---|---|
| **P** (precondition) | Microservices have higher latency and higher cost than the monolith, but scale the hot path more efficiently and isolate faults better. |
| **H1** | The modular monolith's latency, throughput and cost are equivalent to the monolith's within the margins in §9.2. |
| **H2** | The modular monolith's maintainability is close to that of the microservices and substantially better than the monolith's. |
| **H3** | Most of the total migration effort is spent on modularisation (S0 → S1). Extracting a module from the modular monolith requires less effort than extracting it directly from the monolith. |

## 3. System under study

### 3.1 Domain

The reference application, **Waybill**, is a parcel delivery system with six bounded contexts.

| Context | Type | Responsibility |
|---|---|---|
| Shipments | core | Creating and cancelling shipments (sender, recipient, parcels, service level); owner of the booking saga |
| Pricing | supporting | Tariffs and quotes |
| Billing | supporting | Payment authorisation, capture and void through an external payment provider |
| Delivery | core | Pickup slots, courier assignment, pickup, delivery attempts, proof of delivery |
| Tracking | supporting | Public tracking timeline built from the events of other contexts |
| Notifications | generic | E-mail and SMS messages to senders and recipients through an external provider |

The external systems (the payment provider and the e-mail/SMS provider) are deterministic mock services with configurable latency and failure rate. They are identical in every stage and are not part of the system under test.

### 3.2 Public API

| # | Operation | Endpoint | Context |
|---|---|---|---|
| O1 | Get tracking timeline | `GET /api/tracking/{trackingNumber}` | Tracking |
| O2 | Get shipment | `GET /api/shipments/{id}` | Shipments |
| O3 | Book shipment | `POST /api/shipments` | Shipments (saga) |
| O4 | Cancel shipment | `POST /api/shipments/{id}/cancel` | Shipments (compensation) |
| O5 | Get quote | `POST /api/pricing/quotes` | Pricing |
| O6 | List tariffs | `GET /api/pricing/tariffs` | Pricing |
| O7 | Get payment | `GET /api/billing/payments/{shipmentId}` | Billing |
| O8 | List pickup slots | `GET /api/delivery/pickup-slots` | Delivery |
| O9 | Confirm pickup | `POST /api/delivery/shipments/{id}/pickup` | Delivery |
| O10 | Record delivery attempt | `POST /api/delivery/shipments/{id}/attempts` | Delivery |
| O11 | List notifications | `GET /api/notifications?shipmentId={id}` | Notifications |

Booking is asynchronous by contract in every stage. O3 returns `202 Accepted` with the current shipment status, and clients poll O2 until the status is `Confirmed` or `Rejected`. In S0 the status is already final when O3 returns, but the contract is the same.

### 3.3 Booking saga

1. Shipments creates the shipment, with a quote obtained from Pricing through a synchronous query. Status: `Pending`.
2. Billing authorises the payment.
3. Delivery reserves a pickup slot.
4. Shipments confirms the shipment (`Confirmed`). Tracking and Notifications react to the resulting events.

**Compensation:**
- A declined payment rejects the shipment.
- An unavailable pickup slot voids the authorisation and rejects the shipment.
- A cancellation (O4) before pickup releases the slot and voids or refunds the payment.

### 3.4 Stages

| | S0 Monolith | S1 Modular monolith | S2 Microservices |
|---|---|---|---|
| Deployables | One application | One application | Six services |
| Code structure | One project per layer; contexts are folders; boundaries are not enforced | One module per context; modules interact only through their public `Contracts` | One service per context; services reference only other services' `Contracts` |
| Data | One database, one schema; cross-context queries allowed | One database, one schema per module, one `DbContext` per module; no cross-schema access | One database per service |
| Integration | Direct in-process calls; booking in one ACID transaction; domain events dispatched synchronously after commit | In-process messaging with a transactional outbox; booking as a saga | HTTP for queries; RabbitMQ for commands and events; transactional outbox and inbox; booking as a saga |
| Boundary enforcement | None | Architecture tests | Process and network boundaries, plus architecture tests |

S0 uses the shortcuts the monolithic style permits (shared transaction, cross-context queries, synchronous event dispatch) wherever they are the simplest correct solution. It contains no deliberately poor design. No stage is weakened on purpose.

### 3.5 Invariants across stages

The following are the same in every stage:

- domain model, use cases, and the public API and its contract;
- seed data and workload;
- the gateway (YARP) in front of every stage;
- the runtime: .NET 11, Server GC, the same container base image;
- the database engine and its configuration;
- observability instrumentation;
- resource budgets (§6.2);
- the acceptance test suite.

### 3.6 Technology

Planned stack:

- .NET 11, ASP.NET Core Minimal APIs, EF Core 11 with Npgsql;
- PostgreSQL, RabbitMQ (S2), and a gateway built on YARP;
- Wolverine for messaging, outbox and sagas, with handler code generated ahead of time in measured builds;
- OpenTelemetry;
- Aspire for development orchestration, publishing to Docker Compose for measurement;
- k6 for load generation, Toxiproxy and container control for fault injection, Prometheus and cAdvisor for resource metrics.

Substituting a library is recorded as a deviation.

## 4. Variables

**Independent:**
- the architectural stage (S0, S1, S2);
- for RQ3, the starting point of an extraction (S0 or S1).

**Dependent:**

| Attribute | Metric | Definition | Unit |
|---|---|---|---|
| Latency | p50, p95, p99 | Client-side response time over all operations in the measurement window | ms |
| Throughput | Maximum sustainable throughput | Highest arrival-rate step at which the SLO (§5.4) holds | req/s |
| Booking completion | p95 completion time | Time from the O3 request to the final status, taken from database timestamps | ms |
| Resource use | CPU, memory | CPU core-seconds and mean memory per 1,000 requests, summed over all system-under-test containers | core-s, MiB |
| Cost | Monthly cost | Mean CPU and memory measured at L2, priced with a published container-consumption price list (snapshot dated at the campaign); VM-based pricing reported descriptively | EUR/month |
| Scalability | Scaling efficiency | Throughput gained per added monthly cost when the deployable hosting Tracking is scaled from one to two replicas (§5.3); the added cost is the measured CPU and memory of the added replica, priced as above | (req/s) per (EUR/month) |
| Fault isolation | Unaffected success rate | Share of successful unaffected operations during the fault window (§5.3) | % |
| Recovery | Recovery time | Time from removal of the fault until the affected operations' success rate returns to ≥ 99 % | s |
| Coupling | Cross-module dependencies | Distinct type-level dependencies from one module to another (§9.3) | count |
| Boundary violations | Internal dependencies | Cross-module dependencies on types outside the target module's `Contracts` | count |
| Change size | Churn, files, modules, deployables | Lines added plus lines deleted, files changed, modules touched, deployables to redeploy (§7.2) | count |
| Effort (secondary) | Logged time | Developer time recorded per task (§7.2) | h |
| Regressions | Regression events | As defined in §7.3 | count |
| Downtime | Cut-over downtime | As defined in §7.4 | s |
| Operational complexity | Deployables, infrastructure resources, deployment-descriptor size, image build time, cold-start time | | count, lines, s |

**Controlled:**
- hardware, virtual-machine configuration and resource budgets;
- software versions (pinned, recorded with image digests);
- seed data, workload and run protocol.

## 5. Workload

### 5.1 Data set

Generated deterministically with seed `20261128`:

- 100,000 shipments: 10 % awaiting pickup, 30 % in transit, 55 % delivered, 5 % cancelled;
- about 600,000 tracking events;
- 40 couriers and 20 delivery areas;
- a tariff table of 3 service levels × 5 weight bands × 4 zones.

Every trial starts from this state (§6.3).

### 5.2 Operation mix (steady state)

O1 65 % · O2 5 % · O3 10 % · O5 8 % · O9 6 % · O10 5 % · O4 1 %

Identifiers are drawn from pre-generated pools, so every request is valid for the state it targets.

### 5.3 Scenarios

| Scenario | Description | Load | Trials per stage |
|---|---|---|---|
| Steady L1, L2, L3 | Operation mix at a constant arrival rate | 30 %, 60 %, 85 % of L_max | 10 (L2), 5 (L1, L3) |
| Capacity | Arrival rate raised in 10 steps of 60 s, from 0.5 to 2.0 × L_max | ramp | 10 |
| Scalability | Mix with O1 at 90 %; the deployable hosting Tracking at one and at two replicas, each replica with the same CPU quota | capacity ramp | 5 per configuration |
| FS1 Payment outage | The payment provider returns errors for 60 s | L2 | 5 |
| FS2 Notification degradation | The notification provider adds 2 s of latency and 50 % errors for 60 s | L2 | 5 |
| FS3 Crash | The container hosting Tracking is killed and restarted by the container runtime | L2 | 5 |

**Unaffected operations:**
- FS1: O1, O5, O9, O10.
- FS2: O1, O3, O5, O9, O10.
- FS3: O3, O5, O9, O10.

In S0 and S1 the killed container hosts every operation; that is the architectural difference under test.

### 5.4 SLO and calibration

**SLO:** p95 latency ≤ 100 ms and error rate ≤ 1 % over all operations, measured at the client.

**L_max** is the highest constant arrival rate at which S0 meets the SLO in three consecutive pilot runs on the measurement machine, searched in steps of 5 % of the first estimate.

L1–L3 and the per-replica CPU quota for the scalability scenario are derived from L_max. All of them are recorded in `docs/calibration.md` before the final campaign starts. Calibration uses S0 only.

## 6. Measurement procedure

### 6.1 Environment

**Final campaign:**
- Machine: Apple Mac Studio (M5 Ultra), running macOS.
- Docker Engine in a Linux arm64 virtual machine, with a fixed vCPU and memory allocation and no more vCPUs than the host's performance cores.
- The load generator (k6) runs on the same host, in its own CPU pool.

**Development and pilot runs:** a laptop (Intel Core i7-9750H, Windows 11, Docker Desktop on WSL2). Pilot results are not reported as findings.

**Optional replication:** GitHub-hosted runners.

Exact versions, image digests and host settings are recorded with every trial.

### 6.2 Resource budgets

Each tier has a fixed CPU pool (cpuset) and memory limit, identical for every stage:

- the gateway;
- the application tier, where all of a stage's application containers share the pool;
- the data tier: databases and broker;
- the load generator;
- monitoring and mock services.

Sizes are fixed during calibration and recorded in `docs/calibration.md`.

### 6.3 Run protocol

Each trial runs these steps:

1. Reset all databases to the seed state.
2. Start the stack and wait for its health checks.
3. Warm up for 60 s at the scenario load. This period is discarded.
4. Measure: 180 s for steady and fault scenarios, the full ramp for capacity.
5. Collect the results and tear down.

Trials run as **randomised multiple interleaved trials**: in each round every stage runs once, in an order drawn from a seeded random permutation.

### 6.4 Exclusion criteria

A trial is excluded and repeated if the harness fails rather than the system under test:

- more than 1 % of planned iterations are dropped by the load generator;
- a container fails to start;
- there is a monitoring gap longer than 10 s.

Every exclusion is logged with its reason.

### 6.5 Recorded data

- per-request load-generator results;
- per-container CPU and memory time series;
- application metrics and traces;
- database timestamps for booking completion;
- trial metadata: git SHA, image digests, environment, scenario parameters.

## 7. Migration procedure and effort measurement

### 7.1 Steps

**Step 1 (S0 → S1)** is the sequence of commits from `s0-final` to `s1-final`.

**Step 2 (S1 → S2)** extracts modules one at a time, in this order: Notifications, Tracking, Pricing, Billing, Delivery, Shipments. Each extraction is delimited by the tags `s2-<module>-start` and `s2-<module>-end`. After every extraction, the acceptance suite passes and the system is fully functional behind the gateway.

### 7.2 Effort

- **Primary measure: change size.**
  - Churn: lines added plus lines deleted in `src/`, `tests/` and `deploy/`.
  - Excluded as generated files: EF Core migration designer and snapshot files, lock files, generated deployment descriptors.
  - Files changed, modules touched and deployables affected are reported alongside churn.
- **Secondary measure: logged time.**
  - Developer time is recorded per task, tagged by step, module and feature.
  - Commits carry a `Task:` trailer that links them to the log.
  - Logged time depends strongly on individual experience and tooling, so it is reported but decides no hypothesis.
- **Layer attribution.** Changed lines are classified by project into Domain, Application, Infrastructure, API, Contracts, Tests and Deployment.

### 7.3 Regressions

A regression is an acceptance test that passes at the start tag of a step (or of an extraction) and fails at any commit within it. Regressions are counted by replaying the acceptance suite on every commit of the step. Two numbers are reported: distinct regressed tests and regression events.

### 7.4 Cut-over downtime and data migration

**Downtime.** Each extraction is replayed on the measurement machine, from its start tag to its end tag, under a probe load of 20 req/s on the affected operations. Downtime is the total duration of failed probe requests, meaning errors or responses slower than 1 s. Each extraction is replayed five times.

**Data migration effort** is reported as two numbers: the churn of the migration scripts, and the wall-clock duration of the data migration on the seed data set.

### 7.5 Control path

Pricing and Notifications are also extracted directly from `s0-final`, each into a service equivalent to its S2 counterpart. To balance learning effects:

- Pricing is extracted directly from S0 **before** step 2 begins.
- Notifications is extracted directly from S0 **after** step 2 ends.

## 8. Feature-change experiment

### 8.1 Features

Acceptance tests for each feature are written once, before any implementation, and are identical for all stages. An implementation is complete when its tests and the existing suite pass.

| | Feature | Expected scope |
|---|---|---|
| F1 | **Oversized-parcel surcharge.** Parcels whose longest side exceeds 100 cm get a 25 % surcharge, shown as a separate quote line and charged by Billing | Pricing (≈ 1 context) |
| F2 | **Redirect before delivery.** The recipient can change the delivery address until the parcel is out for delivery. Delivery re-assigns the area and Tracking shows a `Redirected` event | Shipments, Delivery, Tracking (≈ 3) |
| F3 | **Parcel-locker delivery.** A new delivery option with a locker identifier. Pricing applies a 10 % discount, Delivery delivers to the locker with a pickup code, Tracking shows locker events and Notifications sends the code | Shipments, Pricing, Delivery, Tracking, Notifications (≈ 5) |

### 8.2 Order (Latin square)

- Round 1: F1-S0, F2-S1, F3-S2
- Round 2: F1-S1, F2-S2, F3-S0
- Round 3: F1-S2, F2-S0, F3-S1

Each implementation starts from the stage's final tag, on its own branch (`exp/F<n>-S<m>`).

### 8.3 Metrics

Each implementation is measured by change size (§7.2), logged time, and regression events during the implementation (§7.3).

## 9. Analysis plan

### 9.1 Statistics

- **Unit of analysis:** one trial (for example, a trial's p95 latency).
- **Ratios between stages:** computed on medians of trial values, with 90 % percentile bootstrap confidence intervals over 10,000 resamples. This is equivalent to two one-sided tests at α = 0.05.
- **Superiority:** a one-sided Mann–Whitney U test (α = 0.05, Holm correction within each family), plus the Vargha–Delaney Â12 effect size, where Â12 ≥ 0.71 counts as large.
- **Scaling efficiency** is computed per round from the paired one-replica and two-replica trials, giving five values per stage.
- **Effort and maintainability measures** are single observations per stage, step or module. They are compared with the thresholds directly, without inferential statistics.

### 9.2 Decision rules

| | Holds if |
|---|---|
| **P** | (a) p95 latency ratio S2/S0 at L2: CI lower bound > 1.00;<br>(b) cost ratio S2/S0 at L2: CI lower bound > 1.00;<br>(c) scaling efficiency S2 > S0: significant, with Â12 ≥ 0.71;<br>(d) unaffected success rate in FS3, S2 > S0: significant, with Â12 ≥ 0.71 |
| **H1** | (a) p95 latency ratio S1/S0 at L2: CI upper bound ≤ 1.10;<br>(b) maximum sustainable throughput ratio S1/S0: CI lower bound ≥ 0.90;<br>(c) cost ratio S1/S0 at L2: CI upper bound ≤ 1.10 |
| **H2** | Maintainability composite C (§9.3): C(S1) ≤ 1.15 × C(S2) and C(S1) ≤ 0.75 × C(S0) |
| **H3** | (a) churn(S0 → S1) / [churn(S0 → S1) + churn(S1 → S2)] ≥ 0.60;<br>(b) for both Pricing and Notifications: churn of the extraction from S1 ≤ 0.70 × churn of the extraction from S0 |

H is supported if P, H1, H2 and H3 all hold. Every component is reported separately, whatever the outcome.

### 9.3 Maintainability composite

There are four measures. Each is expressed as a ratio to S0, and lower is better:

1. cross-module dependencies, from static analysis of the compiled assemblies. A module is a bounded context: a folder in S0, a set of projects in S1 and S2;
2. mean churn of F1–F3;
3. mean files changed in F1–F3;
4. mean modules touched in F1–F3.

C is the geometric mean of the four ratios, so C(S0) = 1.

Reported descriptively: boundary violations, deployables affected per change, and cognitive complexity and duplication (static analysis).

### 9.4 Weighted comparison

Each stage is scored per attribute on a 0–1 scale, normalised by the best value. The attributes are performance, cost, scalability, resilience, maintainability and operational complexity. Scores are combined with a weighted sum under three predefined weight profiles:

| Attribute | W1: small team, steady load | W2: growing product, uneven load | W3: high availability, high load |
|---|---|---|---|
| Performance | 0.15 | 0.15 | 0.15 |
| Cost | 0.30 | 0.10 | 0.05 |
| Scalability | 0.05 | 0.25 | 0.30 |
| Resilience | 0.05 | 0.20 | 0.30 |
| Maintainability | 0.20 | 0.20 | 0.15 |
| Operational complexity | 0.25 | 0.10 | 0.05 |

**Sensitivity:** each weight is varied by ±20 % (then renormalised), and the stability of the rankings is reported.

The guidelines for choosing a target architecture are derived from these rankings together with the migration costs from §7.

## 10. Deviations

Any change to this protocol after tagging is recorded in `docs/deviations.md` with its date, a description, the reason and the expected effect on the results.
