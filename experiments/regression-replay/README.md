# Regression replay

Counts the regressions of a migration step, as registered in [section 7.3 of the preregistration](../../docs/preregistration.md): the acceptance suite runs on the step's start tag and on every commit up to its end tag.

```sh
dotnet run experiments/regression-replay/replay.cs -- s0-final s1-final experiments/regression-replay/results/step1.csv
dotnet run experiments/regression-replay/replay.cs -- s0-final control-pricing-end experiments/regression-replay/results/control-pricing.csv
dotnet run experiments/regression-replay/replay.cs -- s0-final control-notifications-end experiments/regression-replay/results/control-notifications.csv
dotnet run experiments/regression-replay/replay.cs -- s2-notifications-start s2-notifications-end experiments/regression-replay/results/s2-notifications.csv
dotnet run experiments/regression-replay/replay.cs -- s2-tracking-start s2-tracking-end experiments/regression-replay/results/s2-tracking.csv
dotnet run experiments/regression-replay/replay.cs -- s2-pricing-start s2-pricing-end experiments/regression-replay/results/s2-pricing.csv
dotnet run experiments/regression-replay/replay.cs -- s2-billing-start s2-billing-end experiments/regression-replay/results/s2-billing.csv
dotnet run experiments/regression-replay/replay.cs -- s2-delivery-start s2-delivery-end experiments/regression-replay/results/s2-delivery.csv
dotnet run experiments/regression-replay/replay.cs -- s2-shipments-start s2-shipments-end experiments/regression-replay/results/s2-shipments.csv
```

The feature changes (section 8), each from the final tag of its stage to its branch, in the registered order:

```sh
dotnet run experiments/regression-replay/replay.cs -- s0-final exp/F1-S0 experiments/regression-replay/results/f1-s0.csv
dotnet run experiments/regression-replay/replay.cs -- s1-final exp/F2-S1 experiments/regression-replay/results/f2-s1.csv
dotnet run experiments/regression-replay/replay.cs -- s2-final exp/F3-S2 experiments/regression-replay/results/f3-s2.csv
dotnet run experiments/regression-replay/replay.cs -- s1-final exp/F1-S1 experiments/regression-replay/results/f1-s1.csv
dotnet run experiments/regression-replay/replay.cs -- s2-final exp/F2-S2 experiments/regression-replay/results/f2-s2.csv
dotnet run experiments/regression-replay/replay.cs -- s0-final exp/F3-S0 experiments/regression-replay/results/f3-s0.csv
dotnet run experiments/regression-replay/replay.cs -- s2-final exp/F1-S2 experiments/regression-replay/results/f1-s2.csv
dotnet run experiments/regression-replay/replay.cs -- s0-final exp/F2-S0 experiments/regression-replay/results/f2-s0.csv
dotnet run experiments/regression-replay/replay.cs -- s1-final exp/F3-S1 experiments/regression-replay/results/f3-s1.csv
```

Run it from the repository root. It needs Docker and the pinned .NET SDK, and nothing else should be running on the machine, because the suite waits a limited time for asynchronous results.

## Procedure

1. Every commit is checked out into a temporary worktree and built there with the package versions it was committed with. The main checkout stays as it is.
2. The suite of each commit runs against that commit's own system, started by its Aspire host, one commit at a time.
3. If a test fails, the suite runs four more times on that commit, to tell a regression from an unstable test.

## Counting

- **Regressed test:** it passes at the start tag and fails at a later commit in all five runs.
- **Regression event:** a regressed test starts to fail. While it keeps failing, it is the same event; if it passes again and fails later, that is a new one.
- **Unstable result:** the test failed in some of the runs of a commit, but not in all. It is listed and not counted as a regression.
- A test that is missing at a later commit counts as failing. A test added during the step is not counted. On the feature branches this concerns the acceptance tests of the feature: the first commit adds them, and all but two of them (one in F1, one in F3) fail there until the second commit implements the feature. These failures also cause the four further runs at that commit.

The result file has one line per commit, run and test.
