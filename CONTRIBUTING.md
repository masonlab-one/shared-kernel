# Contributing

Thanks for helping. Open an issue before a large change, so we can agree on it first.

1. **Small and stable.** This package holds base types that many packages build on, so every change ripples. New types
   belong here only when more than one package needs them. No dependencies.
2. **One type per file**, named after it, with the namespace following the folder. A test checks it.
3. **Tests first.** Every change comes with a test, run on every target framework.
4. **Public API.** The public surface is tracked in `src/MasonLab.SharedKernel/PublicAPI.Shipped.txt` and
   `PublicAPI.Unshipped.txt`; the build fails if they disagree.
5. **Changelog.** Add a line under `[Unreleased]` in `CHANGELOG.md`.
6. **Link the issue.** Write `For #16` on its own line in the pull request, not `Fixes #16`: an issue closes when the
   release with its fix is published, not at merge.

## Reporting security issues

See [SECURITY.md](https://github.com/masonlab-one/shared-kernel/blob/main/SECURITY.md). Please don't open a public issue.

## Build and test

You need the .NET 11 SDK (it builds the .NET 10 target too).

```sh
dotnet test
```

The build treats warnings as errors, and `dotnet format --verify-no-changes` must be clean.

## Releasing (maintainers)

The full release flow, with the checks each step runs, is in [RELEASING.md](https://github.com/masonlab-one/shared-kernel/blob/main/RELEASING.md).
