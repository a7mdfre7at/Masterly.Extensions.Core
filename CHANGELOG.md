# Changelog

All notable changes to this project are documented here.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the project uses [Semantic Versioning](https://semver.org/).

## [2.0.0] - Unreleased

A major release: every known bug fixed, no third-party dependencies, nullable annotations everywhere, and a set of new extensions. It contains breaking changes — read **Upgrading from 1.x** below.

### Added

- **Await a tuple of tasks**: `var (user, orders) = await (GetUserAsync(), GetOrdersAsync());` runs them concurrently (2–5 tasks, with or without results).
- **Await more things**: a sequence of tasks (`string[] pages = await urls.Select(FetchAsync);`), a `TimeSpan` (`await 2.Seconds();`) and a `CancellationToken` (`await stoppingToken;`).
- **Async lock**: `using (await semaphore.LockAsync()) { ... }` (and a blocking `Lock()`).
- **Bounded parallelism**: `await items.SelectAsync(ProcessAsync, maxConcurrency: 4)` keeps input order and stops starting work after the first failure.
- **Retry with backoff**: `await Retry.ExecuteAsync(() => api.GetAsync(), maxAttempts: 3, initialDelay: 200.Milliseconds())`, with an optional `shouldRetry` filter and cancellation.
- **`Timed()`**: `var (result, elapsed) = await QueryAsync().Timed();`.
- **`foreach` over ranges**: `foreach (int i in 0..10)`, plus `Step` (including counting down), `AsEnumerable`, and LINQ query syntax: `from i in 0..10 where i % 2 == 0 select i * i`.
- **Deconstruction of lists and arrays**: `var (name, domain) = email.Split('@');` (2–5 items).
- **Date ranges**: `foreach (DateTime day in start.To(end))`, or `start.To(end, 30.Minutes())`.
- **Functions**: `Memoize` (1 or 2 arguments, thread-safe), `Debounce`, `Pipe`, `Tap`.
- **Object auditing and copying**: `CompareProperties` lists changed properties with dotted paths for nested objects (`Address.City: "Amman" -> "Irbid"`); `DeepClone` copies through System.Text.Json.
- **Templates**: `"Hi {Name}, you owe {Balance:C}".FormatWith(user)`.
- **More sequence helpers**: `Scan`, `Window`, `DistinctUntilChanged`, `CartesianProduct`, and `ToCsv` (RFC 4180, with protection against CSV formula injection).
- **APIs**: `ToPage(pageNumber, pageSize)` returning `Page<T>` (also on `IQueryable`; huge page numbers return an empty page), `SortBy("name desc, -age")` with an optional allow-list of sortable properties (only comparable properties, null-safe nested paths, no property listing in error messages), and `Uri.Append(...)` / `WithQuery(...)` with full encoding (null, empty and dot segments are rejected, as are values without a meaningful text form; collections expand into segments; IDs such as numbers, Guids, `Version` or types with their own `ToString()` are accepted; `WithQuery` accepts objects, dictionaries and key/value pairs, and replaces same-name parameters).
- **Mapping**: `MapTo<T>()` (conversion, nested objects, lists, arrays, sets, structs, records with `init` properties, graphs with cycles or back-references; nested copies share no collections with the source; private setters are never written) and `UpdateFrom(source)` with PATCH semantics (nulls skipped, nested objects of the same kind updated in place, `init` and private setters on existing objects never written).
- **Security**: `ToHmacSha256` / `VerifyHmacSha256` (constant-time), `ToHex` / `FromHex`, `ToBase64Url` / `FromBase64Url` (strict alphabet), and `IsValidEmail`, `IsValidUrl` (rejects white space, control characters and invisible formatting characters anywhere — including bidi overrides and hidden tag-character payloads — while still accepting international domain names, emoji ZWJ sequences and subdivision flags), `IsValidIban` (ASCII only, mod-97), `IsValidJson`.
- **Parsing and ranges**: `"42".TryParse<int>()` returns `null` instead of throwing (invariant culture, no thousands separators or hex, defined enum members only, results independent of the server time zone); `(start, end).Overlaps(...)` and `Includes(...)` on half-open tuple ranges.
- **Text**: `DiffLines` (line diff that shows trailing-space changes), `PrettyJson` / `MinifyJson` (HTML-sensitive characters stay escaped), `TruncateWords`, HTML-safe `Highlight`, and `ExtractWith` now uses a linear-time matcher instead of a regular expression.
- **Async**: `await waitHandle` (a `Mutex` is rejected), `WhenAllSettled()` with `TaskOutcome<T>`, `MemoizeAsync(timeToLive)` (time-to-live counted from completion, expired entries swept), `Stream.ReadAllTextAsync()` / `ToByteArrayAsync()` (cancellation honored on every target).
- **Odds and ends**: `Type.GetFriendlyName()` (long tuples, jagged arrays, `ref` and pointer types), `Iterate`, `RoundTo(step)` for `decimal`, `double`, `int` and `long`. `DateOnly` and `TimeOnly` are written in ISO 8601 in query strings and CSV.
- **Await a process**: `int exitCode = await Process.Start("git", "pull");`, plus `WaitForExitCodeAsync(cancellationToken)`.
- **Read text line by line with `foreach` / `await foreach`** over any `TextReader` (files, streams, strings), lazily.
- **Temporary culture**: `using (CultureInfo.GetCultureInfo("ar-JO").Use()) { ... }`.
- **See your data**: `ToTable()` (box-drawn console table), `ToMarkdownTable()`, `ToTreeString()` (prints a tree like the `tree` command).
- **Parse what people type**: `"1d 2h 30m".ToTimeSpan()` and `TimeSpan.ToHumanString()`, `"10 MB".ToByteCount()`, `ExtractWith(template)` (the reverse of `FormatWith`), `ExtractEmails()`, `ExtractUrls()`, `ClosestMatch()` for "did you mean". All regular expressions use a timeout.
- **Statistics**: `Median`, `Percentile` (Excel PERCENTILE.INC) and `StandardDeviation` for `double`, `int`, `long` and `decimal` sequences; `ToCompactString()` ("1.3M"); `GroupAdjacent`.
- **Dictionaries**: `Merge` (with an optional conflict resolver) and `Invert`.
- **Safe logging**: `ToSafeJson()` masks passwords, tokens, API keys, card numbers and similar properties at any depth.
- **Resilience**: `FirstSuccessful()` for hedged requests, `WithFallback(value, timeout, onFallback)`, and `Throttle` for actions.
- **Dates and text**: `Quarter`, `WeekOfYear` (ISO 8601), `Next` / `Previous` weekday, `Wrap`, `ReverseText` (keeps emoji intact), `WordCount`, `ReadingTime`, `Compress` / `Decompress` (GZip + Base64, with a decompression size limit).
- **Text and numbers**: `Pluralize`, `ToQuantity` ("3 items"), `ToWords` ("one hundred twenty-three"), `ToRoman` / `FromRoman`, `IsValidCreditCard` (Luhn), `Guid.ToShortId` / `FromShortId` (22-character URL-safe ids). `ToFileSize` now also works on `int`, for example `bytes.Length.ToFileSize()`.
- **Fluent time**: `5.Minutes()`, `1.5.Hours()`, `2.Weeks()`, `3.Days().Before(now)`, `30.Minutes().After(now)`.
- **Dates**: `StartOfDay`, `EndOfDay`, `StartOfWeek`, `EndOfWeek`, `StartOfMonth`, `EndOfMonth`, `StartOfYear`, `EndOfYear`, `IsWeekend`, `AddBusinessDays`, `Age`, `ToRelativeTime` ("3 hours ago", "in 2 days"). None of them read the system clock.
- **Collection diffing**: `oldItems.DiffWith(newItems, x => x.Id)` returns `Added`, `Removed`, `Changed` and `Unchanged`.
- **Topological sort**: `items.TopologicalSort(x => x.Dependencies)` with a `CyclicDependencyException` that names the cycle. Uses an explicit stack, so long chains cannot overflow.
- **Sequences**: `WhereIf` (for `IEnumerable` and `IQueryable`, so EF Core still translates it), `Partition`, `Pairwise`. Comparer overloads for `MatchAny`, `MatchAll`, `AllIn`, `ContainsAll`.
- **Strings**: `SplitWords`, `ToConstantCase`, `ToTrainCase`, `ToTitleCase`, `ToSlug` (keeps non-Latin letters), `RemoveDiacritics`, `Mask`, `MaskEmail`, `Between`, `LevenshteinDistance`, `Similarity`, `ToSha256`, `FromJson<T>`, `ContainsAny`.
- **Enums**: `GetDescription()` (reads `[Description]`, handles combined flags), `GetFlags()`.
- **Exceptions**: `GetAllMessages()`, `FindInnerException<T>()` (both walk `AggregateException` branches).
- **Tasks**: `WithTimeout(...)`, `Forget(onError)`.
- **Numbers**: `ToOrdinal()` ("21st"), `ToFileSize()` ("1.5 MB"), generic `Clamp`.
- **Reflection**: `GetPropertyValue<T>`.
- `DictionaryExtensions.TryGetValue<T>` is now public (it was documented but internal).

### Fixed

- `RecursiveJoin` crashed when a root's parent key was `null`. It also passed the depth instead of the sibling index to `(item, index, children)` selectors.
- `Split(size)` looped forever when `size` was 0. It now throws `ArgumentOutOfRangeException` immediately.
- `ToKebabCase` broke acronyms (`"HTMLParser"` → `"h-tMLParser"`). It now returns `"html-parser"`.
- `MatchAll` returned `true` for `[1, 1]` vs `[1, 2]`. It now compares item counts. A `null` target is now rejected with `ArgumentNullException` (it used to throw `NullReferenceException`).
- `MatchAny` and `AllIn` threw `NullReferenceException` when the target contained `null`.
- `IList.InsertRange` threw on an empty list and could not append at the end.
- `IList.GetOrAdd` never added value types (a missing `int` came back as `0` and the list was unchanged).
- `MoveItem` threw an unclear exception when nothing matched. It now returns `false`.
- `ReplaceOne(item, replaceWith)` used `Comparer<T>`, which fails for types that are not comparable. It now uses equality.
- `ToHtmlTable` did not HTML-encode values (cross-site scripting risk).
- `Dictionary.ToQueryString` did not URL-encode, and formatted numbers in the current culture (`1,5` in German).
- `GetOrAdd` validated `key` twice and never `factory`. `ToObject`, `GetPropertyValue`, `SetPropertyValue` and `TruncateWithPostfix` threw `NullReferenceException` instead of a clear error.
- `To<T>` could not convert to enums (`"1".To<DayOfWeek>()` threw `InvalidCastException`).
- String predicates swallowed every exception and returned `false`.
- `ToSentenceCase` documentation promised output it did not produce.
- `SplitToLines` only split on the current OS's line ending.

### Changed — Upgrading from 1.x

Most code keeps compiling. These are the changes that can affect you:

| Area | 1.x | 2.0 |
|------|-----|-----|
| Target frameworks | netstandard2.1, netcoreapp3.0, net5.0 | netstandard2.1, net10.0 (every .NET Core 3+ app uses the netstandard2.1 build) |
| Dependencies | Ardalis.GuardClauses, JetBrains.Annotations, Newtonsoft.Json | none (System.Text.Json on netstandard2.1 only) |
| `ToJsonString` | Newtonsoft.Json | System.Text.Json. Output can differ: HTML-sensitive and non-ASCII characters are escaped, fields are not serialized, reference cycles throw. Pass `JsonSerializerOptions` to customize. |
| `ToPascalCase` / `ToCamelCase` | changed only the first character | normalize every word: `"HTTPResponse"` → `"HttpResponse"` / `"httpResponse"`, `"my_var"` → `"MyVar"` |
| `ToSentenceCase` | kept the first character's case | capitalizes the first word |
| `ToCamelCase(bool, bool)` | `handleAbbreviations` flag | obsolete — acronyms are always handled |
| `ContainsIgnoreCase(StringComparison, ...)` | — | obsolete — use `ContainsAny(comparison, ...)` |
| String predicates (`Contains`, `StartsWith`, ...) | returned `false` on any error | a `null` value to look for throws `ArgumentNullException`; a `null` string still returns `false`. All comparisons are ordinal. |
| `EqualsIgnoreCase(null, null)` | `false` | `true` |
| `Left` | `ArgumentException` when too long | `ArgumentOutOfRangeException` |
| `FirstCharToUpper("")` | threw | returns `""` |
| `ReplaceFirst` with empty search | inserted at position 0 | throws `ArgumentException` |
| `ToEnum<T>` | `where T : struct` | `where T : struct, Enum` |
| List `AddFirst`/`AddLast`/`InsertBefore`/`InsertAfter`/`Replace*` | rejected `null` items | accept `null` items |
| `MoveItem` | `void`, on `List<T>` | returns `bool`, on `IList<T>` |
| `ToObject<T>` | `IDictionary<string, object>`; empty threw; unknown key → crash | `IDictionary<string, object?>`; empty allowed; unknown keys ignored; values converted to the property type |
| `Dictionary.ToQueryString` | empty threw; no encoding; current culture; `DateTime` as `MM/dd/yyyy HH:mm:ss` | empty → `""`; percent-encoded; invariant culture; ISO 8601 dates |
| `NameValueCollection.ToQueryString` | spaces as `+` | spaces as `%20`; the pairs overload accepts any `IEnumerable<KeyValuePair<string, string?>>` |
| `object.ToQueryString` | `separator` joined arrays into one escaped value | `collectionSeparator`: `null` repeats the key (`Ids=1&Ids=2`), otherwise joins; nested objects use `Parent.Child`; lists of objects use `Items[0].Name` |
| `Is(obj, type)` | exact type match | also true for derived types (same rule as `Is<T>`) |
| `IsNumber(null)` | threw | `false` |
| `IsIn` / `If` | rejected a `null` receiver | accept it |
| `GetPropertyValue` / `SetPropertyValue` | `NullReferenceException` for unknown names | `ArgumentException` (also for read-only properties) |
| `IsComplex` | `DateTimeOffset`, `TimeSpan`, `Uri` were complex | they are simple values, as are `DateOnly` / `TimeOnly` |
| Invalid arguments | mix of exception types | consistently `ArgumentNullException` / `ArgumentOutOfRangeException` with the right parameter name |

### Project

- Source reorganized into topic folders (`Strings`, `Collections`, `Objects`, `Types`, `Numbers`, `Time`, `Tasks`, `Exceptions`). Public class names did not change, including the historically misspelled `StringExtentions` and `EnumerableExtenstions`.
- Nullable reference types, XML docs on every public member, SourceLink, deterministic builds and symbol packages (`.snupkg`).
- Strict build: warnings are errors and code style is enforced (`.editorconfig`).
- Central package management (`Directory.Packages.props`) and a repository `nuget.config` pinned to nuget.org.
- Test suite covering every public method, run on .NET 8 (netstandard2.1 build) and .NET 10.
- CI on Ubuntu and Windows. Publishing creates the git tag and GitHub release with notes from this file, and is skipped when the version already has a tag. CodeQL actions updated to v3.

## [1.0.0]

- Initial release.
