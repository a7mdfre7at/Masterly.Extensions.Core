# Roadmap

Ideas for Masterly.Extensions.Core after 2.0, with a status for each so that nothing is proposed twice.

Status values: **Planned** (accepted, waiting for implementation), **Declined** (considered and rejected, with the
reason, so it is not re-proposed without new arguments), **Blocked** (the language or runtime cannot do it today).

Ground rules for anything on this list: no third-party dependencies, extension methods in the namespace of the
type they extend, nothing reads the clock, invariant formatting, argument validation at call time, trim/AOT
annotations where reflection is involved, exact-output tests, and a README row per public member.

## 1. Functional core — Planned, first pass

### 1.1 Resilience as function combinators

Decorate the delegate itself instead of configuring a policy object. Every combinator returns the same delegate
type, so they stack in any order and compose with the existing `SingleFlight`, `Latest`, `Memoize` and
`MemoizeAsync`.

```csharp
Func<Task<Config>> safeLoad = load
    .WithRetry(3, 200.Milliseconds())      // exponential backoff; reuse Retry.ExecuteAsync
    .WithTimeout(5.Seconds())              // reuse AsyncExtensions.WithTimeout
    .WithFallback(Config.Default)          // reuse WithFallback
    .SingleFlight();
```

Also: `WithCircuitBreaker(failures, cooldown)` (needs a clock parameter or a `Stopwatch`-based window),
`RateLimited(count, per)` (token bucket), `Measured(Action<TimeSpan>)`.
Receivers: `Func<Task>`, `Func<Task<T>>`, `Func<TArg, Task<T>>`, `Func<CancellationToken, Task<T>>`.

### 1.2 Deep `with` for records

`with` only copies one level. `With(path, value)` clones along a member path (records via `<Clone>$`,
init-only and plain setters via reflection) and shares everything else.

```csharp
Order updated = order.With(o => o.Customer.Address.City, "Amman");
Order updated = order.Update(o => o.Lines, lines => lines.Append(line));
```

Expression-tree based, so the path is checked at compile time. Marked `[RequiresUnreferencedCode]`.

### 1.3 `Option<T>` and `Result<T>` that bridge the BCL "Try" patterns

Lightweight readonly structs (no allocation for `Some`/`Ok`), implicit conversion from `T`, `Map`, `Bind`,
`Match`, `Or`, `OrElse`, `ToNullable`, `Select`/`SelectMany`/`Where` for query syntax, `Sequence` and
`Traverse` over sequences, and async bridges (`Task<Option<T>>.Bind`, `Task<Result<T>>.Then`).

```csharp
Option<int> port = settings.Get("port").Bind(Parse<int>);    // IDictionary.Get → Option, Parse<T> → Option
Option<User> admin = users.FirstOrNone(u => u.IsAdmin);       // FirstOrNone, SingleOrNone, LastOrNone, ElementAtOrNone
Result<Invoice> invoice = Try(() => BuildInvoice(order));     // exceptions become Failure
string text = invoice.Match(ok => ok.Number, error => error.Message);

var total = from p in Parse<int>(a)
            from q in Parse<int>(b)
            select p + q;                                      // None short-circuits
```

Decision to make before implementing: `Result<T>` with `Exception` as the error type (simplest, matches `Try`)
versus `Result<T, TError>`. Start with `Result<T>` and add the generic error form only if asked.

### 1.4 Scope functions (Kotlin style)

```csharp
string? trimmed = input.TakeIf(s => s.Length > 3)?.Trim();   // null when the predicate fails; TakeUnless
order.Also(o => log.Info(o.Id)).Let(o => o.Total * 1.16m);    // Also = Tap, Let = Pipe, kept as aliases people search for
value.Unless(x => x.IsEmpty, x => x.Fill());                   // run only when the predicate is false; If exists already
```

## 2. Functional core — Planned, second pass

### 2.1 Function algebra

`Curry`, `Uncurry`, `Partial(arg)`, `Flip`, `Repeat(times)` (`f(f(x))`), predicate algebra `And`, `Or`, `Not`
(`Negate` exists), `Identity<T>()`, `Constant(value)`.

### 2.2 Generators and folds

`Unfold(seed, step)` (F# `unfold`; the sibling of batch 4's `Iterate`), `Cycle()`, `FoldWhile(seed, folder,
continueWhile)`, `Unzip(selector)`, `Memoized()` for `IEnumerable<T>` (enumerate once, replay to every consumer),
`Intersperse(separator)`, `SplitAt(index)`.

### 2.3 Lazy and async as functors

`Lazy<T>.Map`, `Lazy.Zip`, `TraverseAsync(selector, maxConcurrency)` returning `Task<Result<T[]>>` (a
`SelectAsync` that collects failures instead of stopping at the first).

## 3. Language-level hooks — Declined on 2026-11-04

The library already uses the compiler's duck-typed patterns (`GetAwaiter`, `GetEnumerator`,
`GetAsyncEnumerator`, `Deconstruct`, `Add` in collection initializers, `Select`/`SelectMany` for query syntax,
C# 14 extension properties, static members and operators). The following extensions of that idea were proposed
and declined: they are clever rather than useful, and each one is another surprise for a reader of the calling
code. Kept here so the discussion does not restart from zero.

| Proposal | Example | Why declined |
|----------|---------|--------------|
| `foreach` over an `int` | `foreach (int i in 5)` | `0..5` already reads better |
| `foreach` over `DirectoryInfo` | `foreach (FileInfo f in dir)` | hides `EnumerateFiles` options |
| `await foreach` over a `Process` | `await foreach (string line in process)` | ambiguous (stdout? stderr?) |
| `await foreach` over `Task<IEnumerable<T>>` | `await foreach (Order o in GetOrdersAsync())` | hides a missing `await`, two awaits in one keyword |
| `foreach` typed `Match` over `MatchCollection` | | only matters on netstandard2.1 |
| `Deconstruct` on `Version`, `Uri`, `IPEndPoint`, `Range`, `DateTimeOffset`, `Match` | `var (scheme, host, path) = uri;` | positional meaning is not obvious at the call site |
| `await (delay, token)` | | `await Task.Delay(delay, token)` is clear enough |
| `await thread` | | threads are rare in new code |
| `await processes` | | `await processes.Select(p => p.WaitForExitCodeAsync())` works today |
| Dictionary spread / group-add initializers | `new Dictionary<string,int> { defaults, ("x", 1) }` | `defaults + overrides` already exists |
| More extension operators on sequences | `seq & other`, `seq \| other`, `seq ^ other`, `dict - keys` | set semantics (deduplication) hidden behind an operator |
| More extension properties | `list.LastIndex`, `exception.RootCause`, `type.FriendlyName` | duplicates of existing methods |
| Static extension members | `Encoding.Utf8NoBom`, `Task.Never` | small; revisit if a functional pass needs them |
| LINQ query syntax over `Task<T>` and `Nullable<T>` | `from u in GetUserAsync() from o in GetOrdersAsync(u) select (u, o)` | `task.Select(...)` would compile where today a forgotten `await` is a compile error; `Option<T>` (1.3) covers the monad use case explicitly |
| `params ReadOnlySpan<T>` overloads on the hot predicates | `ContainsAny(comparison, "a", "b")` without an array | not a feature, an optimization; do it when a benchmark shows the allocation matters |

## 4. Blocked by the language or runtime

- `using (x)` / `await using (x)` through an extension `Dispose`: the pattern only applies to ref structs.
- Extension indexers (`list[^1]` on `IEnumerable`, `{ ["a"] = 1 }` initializers on new types) and range slicing
  (`list[1..3]`): C# 14 has no extension indexers; slicing needs instance `Slice` and `Length`.
- Collection expressions (`[1, 2, 3]`) for BCL types: need `[CollectionBuilder]` on the type itself.
- Extension implicit/explicit conversions and the `..` operator: not overloadable by extension members.
- Extension properties inside property patterns (`text is { IsBlank: false }`): unverified; probably not bound.
- `GetDisplayName()` reading `[Display(Name = ...)]`: `System.ComponentModel.DataAnnotations` is not in the
  netstandard2.1 reference pack, and the library takes no package dependencies.

## 5. Housekeeping candidates

- Replace the remaining `params T[]` with `params ReadOnlySpan<T>` where benchmarks show allocations (see 3).
- A trimmed-publish smoke test in CI (`PublishTrimmed` of a tiny console app that roots the library), so the
  guarantee verified by hand on 2026-11-04 cannot regress silently.
- `AnalysisLevel=latest-recommended` with the resulting CA warnings fixed.
- Move the `PublicAPI.Unshipped.txt` entries to `PublicAPI.Shipped.txt` when 2.0.0 is tagged.

## 6. Known issues found by documentation verification

Found on 2026-11-04 while compiling and running every example of the documentation site against the library. Each
documentation page describes the current behavior truthfully (with a warning where it matters), so fixing an item
below also means updating the page named in brackets.

### Behavior bugs

- **`object.ToQueryString()` crashes on an EF Core `IQueryable`** [paging-and-sorting]. Without
  `using Microsoft.EntityFrameworkCore`, `query.ToQueryString()` binds to this library's extension, which walks the
  query's properties into `System.Type` members and throws `TargetInvocationException`. Stop recursing into
  `System.Type` / reflection objects, and consider the name clash with EF Core's `ToQueryString()`.
- **`GetFlags()` and `GetDescription()` repeat enum aliases** [enums]. With `One = 1, Uno = 1`, `(One | Two).GetFlags()`
  returns `[Uno, Uno, Two]`. De-duplicate by value.
- **`HasAttribute<T>()` disagrees with `GetAttribute<T>()` on overridden properties and events** [types-and-reflection].
  `MemberInfo.IsDefined(inherit: true)` ignores inheritance for properties and events; use
  `Attribute.IsDefined(member, typeof(T), inherit: true)`.
- **`GetDefaultValue()` runs a struct's explicit parameterless constructor** [types-and-reflection], so the result is
  not `default(T)` as documented. Use `RuntimeHelpers.GetUninitializedObject`.
- **`ToTable`, `ToMarkdownTable`, `ToHtmlTable`, `ToCsv` throw `TargetException` on a `null` item** [console-output].
  Skip the item or throw `ArgumentNullException` naming the sequence.
- **`Retry.ExecuteAsync` accepts an `initialDelay` above `Task.Delay`'s limit** [tasks] (about 49.7 days); the first
  wait then throws `ArgumentOutOfRangeException` for `delay` after the first failure. Cap it like the later waits, or
  reject it at the call with the parameter name `initialDelay`.
- **`await cancellationToken` leaks a registration per await** [await-anything]. `WhenCancelled` discards the
  `CancellationTokenRegistration`, so awaiting a long-lived token in a loop accumulates callbacks until it cancels.

### Inconsistencies to decide

- **`ToTable` / `ToMarkdownTable` / `ToHtmlTable` format with the current culture** [console-output], while the charts
  and `ToCsv` are invariant, and the library rule is "formatting is invariant". A test pins the current behavior
  (`ToTable_WhenCultureIsGerman`), so changing it is a deliberate breaking change.
- **`ToEnum<T>` accepts undefined numbers and ORs names on non-[Flags] enums** [string-parsing] (`"99"`,
  `"Monday, Tuesday"`), while `TryParse<T>` rejects both.
- **Midpoint rounding differs**: `ToByteCount` rounds halves to even, `FromCompactString` away from zero
  [string-parsing].
- **`ApplyTo` throws `FormatException`** where its XML docs say `InvalidCastException` and where `MapTo` /
  `UpdateFrom` wrap the same failure as `InvalidCastException` naming the property [compare-clone-map].
- **`System.Collections.Generic.CollectionExtensions` has the same full name as a BCL type** [conventions]. Extension
  calls work, but a static call such as `CollectionExtensions.GetValueOrDefault(dict, 1)` fails with CS0433.
  Renaming the class is a breaking change.
- **`ParseKeyValuePairs` has no quoting** [string-parsing]: `"Password=p=ss;word"` gives `Password = "p=ss"` and a key
  `word`. Probably a documented limitation rather than a bug.

### Documentation defects in the source

- XML doc of `Every(TimeSpan, CancellationToken)` says ticks do not drift "on .NET 6+"; only the net10.0 build uses
  `PeriodicTimer`, so .NET 6 to 9 consumers get the drifting netstandard2.1 path.
- XML doc of `WithProgress` says only non-collections are buffered; the code buffers anything that is not an
  `IReadOnlyList<T>`.
- XML doc of `GetFlags<T>` says "declaration order"; the order is numeric.
- README's `RecursiveJoin` example does not compile (CS0411: the result-selector lambda needs explicit parameter
  types).
