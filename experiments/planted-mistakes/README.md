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

## State

`results.csv` holds the unchanged stages and mistake P1 so far, a trial of the tool. The other 33 mistakes have not been run.
