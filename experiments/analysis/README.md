# Analysis

Turns what the experiments recorded into the results of [section 9 of the preregistration](../../docs/preregistration.md). From the repository root:

```sh
dotnet run --project experiments/analysis -- static
dotnet run --project experiments/analysis -- quality
dotnet run --project experiments/analysis -- campaign <name> --prices <file> [--build-times <name>]
dotnet test --project experiments/analysis-tests
```

## Static metrics

`static` needs no running system. It builds the application of the three final tags in temporary worktrees, reads the dependencies between modules from the assemblies, takes the size of the features F1 to F3 from the branches `exp/F<n>-S<m>`, and computes the maintainability composite with the decision on H2 (§9.3, §9.2). Results in `results/static/`:

| File | Holds |
|---|---|
| `dependencies.csv` | Every dependency: the stage, both modules and types, and whether it goes through the other module's `Contracts`; if not, it is a boundary violation |
| `features.csv` | Churn, files and modules of every feature in every stage |
| `maintainability.csv` | The four measures and the composite, as registered and in two sensitivity checks |
| `reach.csv` | Added after H2 was known, decides nothing: the types of all modules, those another module could use without a change to a project file (open), those it uses, and the mean number of other modules that use a type |

**How dependencies are counted.** Fixed on 22 Dec 2026, before any was counted (`docs/deviations.md`):

1. The assemblies of `src/`, built in Release from the final tags.
2. The module of a type: in S0 the bounded context that is a segment of its namespace, in S1 and S2 the one in the name of its assembly. Types of no context (common code, building blocks, hosts) are not counted, on either side.
3. A dependency is a distinct pair of a type and a type of another module, from base types, interfaces, members, signatures, generic arguments and constraints, attributes, local variables and the instructions of the methods.
4. Lambdas, iterators and async methods count as the type that declares them, generic types as their definition, arrays as their element.
5. Generated code is left out: Wolverine's handlers and EF Core's migrations.
6. Dependencies on another module's `Contracts` count.

**Sensitivity checks,** which decide nothing: the types S0 keeps in common folders (repositories, table mappings) given to the module in which S1 has a type of the same name; and the churn without the acceptance tests.

## Statistics

The methods of §9.1, tested on examples that can be worked out by hand, and used by `campaign`.

- `RatioInterval`: the ratio of two stages' medians with its 90 % percentile bootstrap interval, 10,000 resamples. The trials of each stage are drawn independently, with a fixed seed.
- `Superiority`: the one-sided Mann–Whitney U test with an exact p-value, also with ties, and the effect size Â12.
- `Holm`: the correction within a family.

## Code quality

`quality` builds the final tags and writes `results/static/code-quality.csv`: cognitive complexity, counted by rule S3776 of SonarAnalyzer.CSharp for the projects of the hosts, and repeated code in `src`, found by jscpd (needs Node.js). Both run locally, generated code is left out, and the figures decide nothing.

## Campaign

`campaign` reads the kept trials of a campaign in `experiments/harness/results/<name>` and writes to `results/<name>/`:

- `trials.csv`: the registered measures of every trial (§4). How they are read is in `docs/deviations.md`.
- `decisions.csv`: the parts of P and H1 (§9.2) with their figures.
- `operations.csv`: latency and errors of every operation in every trial, reported beside the registered p95 over all operations.
- `summary.csv`: the median, least and greatest value of every measure per cell and stage.
- `figures/`: the figures, PNG at 300 dpi, 16 cm wide. Every trial is a dot, the line is the median; values without a bound are left out.

It stops if a trial is missing, and says so if the campaign did not follow the registered run protocol. The price list is a JSON file with `source`, `date`, `eurPerVcpuSecond` and `eurPerGibSecond`.

With `--build-times <name>`, the name given to the harness's `build-times`, it also writes the weighted comparison (§9.4): `operational-complexity.csv`, `scores.csv` and `ranking.csv`, with the share of the ±20 % variations of the weights that keep the ranking. It needs `results/static/maintainability.csv` from `static`. The five measures of operational complexity and how they become one score are in `docs/deviations.md`.
