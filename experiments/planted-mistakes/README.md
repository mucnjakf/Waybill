# Planted mistakes

The regression counts of [section 7.3 of the preregistration](../../docs/preregistration.md) say something only if the acceptance suite notices mistakes. This check plants 34 mistakes, one at a time, in the final version of every stage and runs the suite on each. It is an addition to the preregistered study and decides no hypothesis.

```sh
dotnet run experiments/planted-mistakes/plant.cs -- check
dotnet run experiments/planted-mistakes/plant.cs -- run experiments/planted-mistakes/results.csv
```

`check` needs no Docker: every mistake must apply to every stage, and the code must compile with them. `run` needs Docker and an otherwise idle machine. It goes on where it stopped if it is started again with the same file; mistakes named after the file are the only ones run.

## The list

`mistakes.json` has one small change per business rule, in the six modules, in files that all three stages have, so that every stage gets the same mistakes. The rules come from the business code, not from the tests: some of them no acceptance test is known to cover. The list was fixed before the first run, and nothing is removed from it afterwards.

It does not cover mistakes that only one stage can have, such as a lost message or a missing gateway route.

## Counting

- The suite must pass completely on the unchanged stage first.
- A mistake is found if at least one acceptance test fails.
- A mistake that no test notices is reported as missed, with its rule. The acceptance tests are not changed because of it: they are frozen, and the same for all stages.
- The result per stage is the number of mistakes found, out of 34.

## Result

Run on 22 December 2026, raw data in `results.csv`. The unchanged stages pass all 21 tests.

| Module | Mistakes | Found in S0 | Found in S1 | Found in S2 |
|---|---|---|---|---|
| Pricing | 6 | 4 | 4 | 4 |
| Shipments | 7 | 5 | 6 | 6 |
| Delivery | 9 | 5 | 5 | 5 |
| Billing | 5 | 5 | 5 | 5 |
| Notifications | 4 | 3 | 3 | 3 |
| Tracking | 3 | 2 | 2 | 2 |
| **Total** | **34** | **24** | **25** | **25** |

Missed in every stage, because no acceptance test looks at the rule:

- P2: postal regions up to two apart are regional
- P4: Economy costs 0.85 times the base price
- S6: a side of a parcel is at most 200 cm
- D1: only a parcel awaiting pickup can be picked up
- D3: the third failed attempt ends the delivery
- D6: a pickup slot must serve the sender's postal code
- D7: a full pickup slot takes no more bookings
- N4: a message the provider did not take is recorded as failed
- T2: a cancellation is described as one

S1 (only a confirmed shipment can be cancelled) is missed in S0 only. There the delivery job refuses a second cancellation as well, so the tested answer is still 409. In S1 and S2, Delivery accepts a repeated cancellation, because the two saves are no longer one transaction, and the check in `Shipment` is the only one left.

Every other mistake is found by the same tests in all three stages.

So zero regressions means that no behaviour the acceptance tests look at was broken. It does not show that the nine rules above still hold.
