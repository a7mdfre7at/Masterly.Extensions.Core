# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Overview

`Masterly.Extensions.Core` is a single, dependency-free NuGet library of C# extension methods (strings, collections, dictionaries, enumerables, lists, objects, reflection, types, enums, dates, numbers, ranges, tasks, exceptions). One library project plus one xUnit test project, tied together by `Masterly.Extensions.Core.sln`.

## Commands

```bash
dotnet restore
dotnet build --configuration Release --no-restore   # same as CI
dotnet test --no-restore                            # runs on net8.0 and net10.0

# Run one test class or one test
dotnet test --no-restore --filter "FullyQualifiedName~TypeExtensionsTests"
dotnet test --no-restore --filter "FullyQualifiedName~StringCasingTests.ToKebabCase"

dotnet pack src/Masterly.Extensions.Core -c Release -o artifacts
```

- The library targets `netstandard2.1;net10.0`. The test project targets `net8.0` (which exercises the netstandard2.1 build) and `net10.0`, so running tests needs both runtimes.
- `nuget.config` pins restore to nuget.org. Without it, a machine-level private feed can make restore hang for minutes.
- The build is strict (`Directory.Build.props`): `TreatWarningsAsErrors`, nullable enabled, and `.editorconfig` code style enforced at build time — no `var`, file-scoped namespaces, braces on every `if`, explicit access modifiers, no unused usings, XML docs on every public member (CS1591 is an error in the library).
- Package versions are central in `Directory.Packages.props`.

## Architecture and conventions

- **Extensions live in BCL namespaces, not the project namespace.** Each file under `src/Masterly.Extensions.Core/Extensions/<Area>/` declares the namespace of the type it extends (`System`, `System.Collections.Generic`, `System.Collections.Specialized`, `System.Linq`, `System.Reflection`, `System.Threading.Tasks`), so consumers get the methods without a `using`. New extension classes follow the same rule. Avoid class names that already exist in those BCL namespaces (that is why the task class is `AsyncExtensions`, not `TaskExtensions`), and avoid method names that clash with LINQ on .NET 8/10 (`Chunk`, `DistinctBy`, `Shuffle`, `Index`, `CountBy`, `LeftJoin`, ...).
- **Folders by topic:** `Strings`, `Collections`, `Objects`, `Types` (also `MemberInfoExtensions` in namespace `System.Reflection`), `Numbers` (also `RandomExtensions`), `Time`, `Tasks`, `Functions`, `Exceptions`, `Disposables`, `IO`, `Globalization`. Large classes are `partial` and split by concern (e.g. `StringExtensions.Casing.cs`, `EnumerableExtensions.Shaping.cs`).
- **Compiler patterns:** several features work because C# binds keywords to extension methods by name — `GetAwaiter` (`AwaitableExtensions`, `TaskTupleExtensions`, `ProcessExtensions`), `GetEnumerator` / `GetAsyncEnumerator` on `TextReader` (`TextReaderExtensions`), `GetEnumerator` / `Select` / `Where` / `SelectMany` on `Range` (`RangeExtensions`), `Deconstruct` on `IList<T>` (`ListExtensions`), on `IGrouping<,>` (`GroupingExtensions`, namespace `System.Linq`) and on `DateTime` / `TimeSpan` (the 3-value `DateTime` form is hidden by the BCL's own instance `Deconstruct` on .NET 8+, so it only serves netstandard2.1 consumers), `GetAwaiter` on `Lazy<Task<T>>` and `GetAsyncEnumerator` on `TimeSpan` (`AwaitableExtensions.Timers.cs`: `await foreach (long tick in 5.Seconds())`), and `Add` extensions that make collection initializers work on `Stack<T>`, `Queue<T>`, `LinkedList<T>`, the concurrent queue/stack, tuple entries for dictionaries and a spread for `ICollection<T>` (`CollectionInitializerExtensions`; the initializer binds to extension `Add` only when no instance `Add` applies). An instance member always hides an extension of the same name (`TimeSpan.Ticks`, `DateTime.Deconstruct`), so check the receiver type before choosing a name. C# cannot call a method on a lambda or method group, which is why `Retry` is a static class and `Memoize` / `Debounce` need a delegate variable.
- **Receivers are not widened:** an extension on `long` is not callable on an `int`, so number helpers have explicit `int` and `long` overloads.
- **Trimming / AOT:** the net10.0 build sets `IsAotCompatible`, so the trim and AOT analyzers run with warnings as errors. Reflection over a runtime type (`obj.GetType()`) or reflection-based System.Text.Json must be marked `[RequiresUnreferencedCode(TrimWarnings.Reflection|Json)]` (plus `[RequiresDynamicCode]` for JSON), including every private helper on the call path. Reflection over `typeof(T)` annotates the generic parameter with `[DynamicallyAccessedMembers(...)]` instead, so trimmed apps keep working. `Internal/TrimmingPolyfills.cs` makes those attributes compile on netstandard2.1. Avoid `Lazy<T>` in generic code (its `T` carries a trimming annotation that leaks into the API) and `Enum.GetValues(Type)` (needs runtime code generation; use `GetValuesAsUnderlyingType` under `#if NET7_0_OR_GREATER`).
- **Internal helpers** (namespace `Masterly.Extensions.Core.Internal`): `Check` (argument validation using `[CallerArgumentExpression]`, polyfilled for netstandard2.1), `ValueConverter` (invariant conversion incl. enums and TypeConverters), `QueryStringFormatter` (invariant value formatting shared by `ToQueryString` and `ToCsv`), `NullSafeKey` (lets `null` be a dictionary key), `TopologicalSorter`, `TemplateFormatter` (`FormatWith`), `EnglishPluralizer`, `RomanNumerals`, `NewerBclTypes` (recognizes DateOnly/Half/Int128 by name so the netstandard2.1 build handles them on .NET 6+), `TableRenderer`, `TreeRenderer`, `DurationText`, `TextPatterns` (every regex has a timeout), `SensitiveDataMasker`, `Throttler`, `MemoCell` (run-once value holder behind `Memoize` / `Once`), `TickRounding` (shared tick math for `RoundTo` / `FloorTo` / `CeilingTo`), `TrimWarnings` (message constants for the trimming attributes).
- **Public API baseline:** `PublicAPI.Shipped.txt` / `PublicAPI.Unshipped.txt` (Microsoft.CodeAnalysis.PublicApiAnalyzers). Adding or changing a public member fails the build until it is recorded; regenerate with `dotnet format analyzers src/Masterly.Extensions.Core --diagnostics RS0016 RS0017 --severity info`. Move entries to Shipped when a version is released. Avoid two overloads of one method that both have optional parameters (RS0026).
- **Two classes are both named `ObjectExtensions`:** `Objects/ObjectExtensions.System.cs` (namespace `System`) and `Objects/ObjectExtensions.Reflection.cs` (namespace `System.Reflection`: `GetPropertyValue`, `SetPropertyValue`). Put a new object extension in the file whose namespace fits it.
- **The 1.x class names `StringExtentions` and `EnumerableExtenstions` were misspelled.** 2.0 renamed them to `StringExtensions` and `EnumerableExtensions`; the old names are gone (callers who invoked the methods statically must update). Do not reintroduce the old spellings.
- **Behavior rules:** invalid arguments throw `ArgumentNullException` / `ArgumentOutOfRangeException` with the parameter name; string predicates return `false` for a `null` receiver; comparisons are ordinal and formatting invariant; nothing reads the system clock (callers pass "now"). Use `#if NET5_0_OR_GREATER` etc. for faster modern APIs, keeping the netstandard2.1 path.
- Tests use xUnit and FluentAssertions, live in `tests/Masterly.Extensions.Core.UnitTests/<Area>/`, are named `Method_WhenScenario_ShouldExpectation`, and use `// Arrange / Act / Assert` blocks.
- `benchmarks/Masterly.Extensions.Core.Benchmarks` is a BenchmarkDotNet console app (net10.0 only, not packed, not run by `dotnet test`): `dotnet run -c Release --project benchmarks/Masterly.Extensions.Core.Benchmarks -- --filter *StringBenchmarks*`.
- `README.md` lists every public method with an example, grouped by area. Update it when you add or remove a public method. `README.nuget.md` is the short readme that ships inside the package. Record user-visible changes in `CHANGELOG.md`.

## Release / CI

- `.github/workflows/build.yml` runs on push or PR to `master` on Ubuntu and Windows: restore, build (Release), test with coverage, pack.
- `.github/workflows/publish.yml` runs after a successful Build on `master`. It reads `<Version>` from the library `.csproj`; if the tag `Masterly.Extensions.Core-v<version>` does not exist yet it packs, pushes to NuGet (`NUGET_API_KEY` secret), and creates the tag and a GitHub release whose notes come from that version's `CHANGELOG.md` section. **Bump `<Version>` in the csproj (and add a CHANGELOG section) to ship a release.**
