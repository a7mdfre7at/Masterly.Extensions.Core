---
id: quick-start
title: "Quick Start"
description: "A five-minute tour of Masterly.Extensions.Core: seven small, runnable snippets covering strings, parsing, collections, tasks, objects, dates and console output."
sidebar_label: "Quick Start"
---

This page is a five-minute tour. Each step is a small snippet from a different area of the library, followed by the output it produces. Run them one by one, then follow the link at the end of each step to the full guide.

## At a glance {#at-a-glance}

| Method | What it does |
| --- | --- |
| [`ToKebabCase`](#step-1-strings) | Converts `"getHTTPResponse"` to `"get-http-response"`. |
| [`ToSlug`](#step-1-strings) | Builds a URL slug: lower-case, accents removed, words joined by `-`. |
| [`Mask`](#step-1-strings) | Hides the middle of a card number or token. |
| [`ToQuantity`](#step-1-strings) | Writes a count with the right word form: `"3 invoices"`, `"0 people"`. |
| [`TryParse<T>`](#step-2-parsing) | Parses text to a value type, or returns `null` instead of throwing. |
| [`ToTimeSpan`](#step-2-parsing) | Parses a human duration such as `"1d 2h 30m"`. |
| [`ToByteCount`](#step-2-parsing) | Parses a human size such as `"10 MB"` into bytes. |
| [`Scan`](#step-3-collections) | Returns every intermediate result of an accumulation, such as running totals. |
| [`Window`](#step-3-collections) | Slides a fixed-size window over a sequence, for moving averages. |
| [`ToPage`](#step-3-collections) | Takes one page of items and returns it with its totals as a `Page<T>`. |
| [`await (task1, task2)`](#step-4-tasks) | Awaits a tuple of tasks concurrently and returns a tuple of results. |
| [`Milliseconds` / `Seconds`](#step-4-tasks) | Creates a `TimeSpan` from a number. A `TimeSpan` can be awaited as a delay. |
| [`Timed`](#step-4-tasks) | Awaits a task and also reports how long it took. |
| [`WithFallback`](#step-4-tasks) | Returns a fallback value when a task fails or is too slow. |
| [`DeepClone`](#step-5-objects) | Makes a deep copy of an object graph. |
| [`CompareProperties`](#step-5-objects) | Lists the properties that differ between two objects, with dotted paths. |
| [`ToRelativeTime`](#step-6-time) | Describes a date relative to "now": `"5 minutes ago"`, `"yesterday"`. |
| [`StartOfWeek`](#step-6-time) | Gets midnight on the first day of the week (Monday by default). |
| [`AddBusinessDays`](#step-6-time) | Adds working days, skipping weekends. |
| [`Days` / `Hours` / `Minutes`](#step-6-time) | Creates a `TimeSpan` from a number. |
| [`ToHumanString`](#step-6-time) | Describes a duration in words: `"1 day, 2 hours, 30 minutes"`. |
| [`ToTable`](#step-7-console-output) | Renders a list of objects as a box-drawn text table. |
| [`ToSparkline`](#step-7-console-output) | Draws numbers as a one-line chart of block characters. |
| [`ToBarChart`](#step-7-console-output) | Draws a horizontal bar chart, one line per item. |

## Before you start {#before-you-start}

Create a console app and add the package:

```bash
dotnet new console -n QuickTour
cd QuickTour
dotnet add package Masterly.Extensions.Core
```

Paste each snippet into `Program.cs` and run `dotnet run`. You do not need a `using` directive for the library. Each extension class lives in the namespace of the type it extends (`System`, `System.Linq`, `System.Collections.Generic`, `System.Threading.Tasks`), and the default console template already imports those namespaces. See [Installation](./installation.md) for supported frameworks and [Conventions](./conventions.md) for the rules every method follows.

:::note
The snippets use top-level statements. When a snippet declares classes or local functions, keep them at the bottom of `Program.cs`, after the statements.
:::

## Step 1: Strings {#step-1-strings}

Turn identifiers, titles and sensitive values into text you can put in a URL, a log or a UI.

```csharp title="Program.cs"
string route = "getHTTPResponse".ToKebabCase();       // → "get-http-response"
string slug = "Héllo, Wörld! 2024".ToSlug();          // → "hello-world-2024"
string card = "4111111111111111".Mask();              // → "************1111"
string invoices = "invoice".ToQuantity(3);            // → "3 invoices"
string people = "person".ToQuantity(0);               // → "0 people"
```

`ToKebabCase` keeps an acronym such as `HTTP` together as one word. `Mask` keeps the last 4 characters by default and returns a string of the same length. The `keepStart`, `keepEnd` and `maskChar` parameters change that. `ToQuantity` uses the singular for 1 and -1 and the English plural for every other count, and writes the count without culture-specific digit grouping.

:::note
`ToKebabCase` returns `null` for a `null` receiver. `ToSlug`, `Mask` and `ToQuantity` throw `ArgumentNullException` for `null`. `ToSlug` removes accents only when globalization is not in invariant mode: with `InvariantGlobalization` (or `DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=true`, common in Docker images) it returns `"héllo-wörld-2024"`.
:::

Learn more: [String casing](./string-casing.md), [String manipulation](./string-manipulation.md), [Text and humanize](./text-and-humanize.md).

## Step 2: Parsing {#step-2-parsing}

Read values that people type, or that arrive in a query string, without a `try`/`catch`.

```csharp title="Program.cs"
int? pageSize = "  42  ".TryParse<int>();             // → 42
int? invalid = "abc".TryParse<int>();                 // → null
int size = "".TryParse<int>() ?? 20;                  // → 20

TimeSpan cacheFor = "1d 2h 30m".ToTimeSpan();         // → 1.02:30:00
long uploadLimit = "10 MB".ToByteCount();             // → 10485760
```

`TryParse<T>` works for numbers, `bool`, `Guid`, `DateTime`, `DateTimeOffset`, `TimeSpan`, `char`, enums and any value type with a `TypeConverter`. It returns `null` for `null`, empty, white-space or invalid text. Parsing uses the invariant culture, so `"1.5"` means one and a half on every machine. `ToByteCount` uses 1024-based units.

:::warning
`ToTimeSpan` and `ToByteCount` throw `FormatException` when the text is not a duration or a size. Use them on trusted input such as configuration, or catch the exception at the boundary.
:::

Learn more: [String parsing](./string-parsing.md).

## Step 3: Collections {#step-3-collections}

Compute running totals and moving averages, and page a result for an API.

```csharp title="Program.cs"
int[] dailySales = { 100, 200, 300, 400, 500 };

List<int> runningTotals = dailySales.Scan((total, sale) => total + sale).ToList();
// → [100, 300, 600, 1000, 1500]

List<double> movingAverage = dailySales.Window(3).Select(window => window.Average()).ToList();
// → [200, 300, 400]

IEnumerable<int> orderIds = Enumerable.Range(1, 45);
Page<int> page = orderIds.ToPage(pageNumber: 2, pageSize: 20);

int first = page.Items[0];                            // → 21
int count = page.Items.Count;                         // → 20
int totalPages = page.TotalPages;                     // → 3
bool hasNext = page.HasNext;                          // → true
```

`Window(3)` returns only full windows, so five items give three windows. `ToPage` takes a 1-based page number. A page past the end comes back with no items and the real `TotalCount`. There is also a `ToPage` overload for `IQueryable<T>`, so with Entity Framework the paging runs in the database.

:::note
`Window` throws `ArgumentOutOfRangeException` when the size is below 1. `ToPage` throws it when `pageNumber` or `pageSize` is below 1.
:::

Learn more: [Transforming sequences](./transforming-sequences.md), [Paging and sorting](./paging-and-sorting.md).

## Step 4: Tasks {#step-4-tasks}

Run two calls at the same time, time a call, and keep a page fast when a service is slow.

```csharp title="Program.cs"
(string userName, int orderCount) = await (GetUserNameAsync(7), CountOrdersAsync(7));
// userName   → "Ahmad"
// orderCount → 3

(string report, TimeSpan elapsed) = await BuildReportAsync().Timed();
// report  → "Q2 report"
// elapsed → about 250 ms (it varies from run to run)

decimal price = await GetPriceAsync().WithFallback(0m, 200.Milliseconds());
// → 0 (the price service takes 5 seconds, so the fallback is used)

static async Task<string> GetUserNameAsync(int userId)
{
    await 100.Milliseconds();
    return "Ahmad";
}

static async Task<int> CountOrdersAsync(int userId)
{
    await 150.Milliseconds();
    return 3;
}

static async Task<string> BuildReportAsync()
{
    await 250.Milliseconds();
    return "Q2 report";
}

static async Task<decimal> GetPriceAsync()
{
    await 5.Seconds();
    return 9.99m;
}
```

Awaiting a tuple of tasks is `Task.WhenAll` with typed results. Both calls run concurrently, so the first line takes about 150 ms, not 250 ms. If one task fails, the `await` throws that task's exception. `await 100.Milliseconds()` works because the library makes a `TimeSpan` awaitable as a delay.

:::tip
`Timed` measures from the moment you call it, so call it directly on the task as it starts, as shown.
:::

Learn more: [Await anything](./await-anything.md), [Tasks](./tasks.md).

## Step 5: Objects {#step-5-objects}

Copy an object, change the copy, and list what changed, for example to write an audit log entry.

```csharp title="Program.cs"
Customer before = new Customer
{
    Name = "Ahmad",
    Email = "a@x.com",
    Address = new Address { City = "Amman" },
};

Customer after = before.DeepClone();
after.Email = "b@x.com";
after.Address.City = "Irbid";

foreach (PropertyChange change in before.CompareProperties(after))
{
    Console.WriteLine(change);
}

string originalCity = before.Address.City;            // → "Amman" (the copy shares nothing)

public sealed class Customer
{
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public Address Address { get; set; } = new Address();
}

public sealed class Address
{
    public string City { get; set; } = "";
}
```

```text title="Output"
Email: "a@x.com" -> "b@x.com"
Address.City: "Amman" -> "Irbid"
```

`DeepClone` copies through System.Text.Json, so nested objects and collections are copied too. `CompareProperties` compares nested objects property by property, reports them with a dotted path, and keeps declaration order. Each `PropertyChange` also exposes `PropertyName`, `OldValue` and `NewValue`.

:::warning
`DeepClone` throws `JsonException` when the object graph has a cycle. Both methods use reflection, so they produce a trim warning in a trimmed or Native AOT app. See [Trimming and AOT](./trimming-and-aot.md).
:::

Learn more: [Compare, clone and map](./compare-clone-map.md).

## Step 6: Time {#step-6-time}

Describe dates for people and do calendar arithmetic. No method reads the system clock: you pass "now" in, so the code stays testable.

```csharp title="Program.cs"
DateTime now = new DateTime(2024, 5, 15, 12, 0, 0, DateTimeKind.Utc);   // a Wednesday

string posted = now.AddMinutes(-5).ToRelativeTime(now);                 // → "5 minutes ago"
string updated = now.AddDays(-1).ToRelativeTime(now);                   // → "yesterday"

DateTime weekStart = now.StartOfWeek();                                 // → 2024-05-13 00:00 (Monday)

DateTime invoiceDate = new DateTime(2024, 5, 17, 9, 30, 0);             // a Friday
DateTime dueDate = invoiceDate.AddBusinessDays(1);                      // → 2024-05-20 09:30 (Monday)

TimeSpan duration = 1.Days() + 2.Hours() + 30.Minutes();
string full = duration.ToHumanString();                                 // → "1 day, 2 hours, 30 minutes"
string brief = duration.ToHumanString(2);                               // → "1 day, 2 hours"
```

`StartOfWeek` uses Monday (ISO 8601) unless you pass another `DayOfWeek`. `AddBusinessDays` skips Saturdays and Sundays and keeps the time of day. It does not know public holidays. `ToHumanString(2)` keeps the two largest units and drops the rest without rounding. `"1 day, 2 hours, 30 minutes".ToTimeSpan()` reads the text back.

:::note
Give `ToRelativeTime` a reference date with the same `DateTimeKind` as the value. Mixing UTC and local times shifts the result by your time zone offset.
:::

Learn more: [Dates](./dates.md), [Durations](./durations.md).

## Step 7: Console output {#step-7-console-output}

Print data as a table or a small chart in a console app, a log or a test report. Printing is the point here, so this snippet calls `Console.WriteLine`.

```csharp title="Program.cs"
OrderRow[] orders =
{
    new OrderRow("Ahmad", 3, 249.90m),
    new OrderRow("Lina", 12, 1200m),
};

Console.WriteLine(orders.ToTable());

int[] latenciesMs = { 120, 340, 90, 410, 260 };
Console.WriteLine(latenciesMs.ToSparkline());

(string, double)[] requests = { ("GET", 1240), ("POST", 410) };
Console.WriteLine(requests.ToBarChart(20));

public sealed record OrderRow(string Customer, int Items, decimal Total);
```

```text title="Output"
┌──────────┬───────┬────────┐
│ Customer │ Items │ Total  │
├──────────┼───────┼────────┤
│ Ahmad    │     3 │ 249.90 │
│ Lina     │    12 │   1200 │
└──────────┴───────┴────────┘
▂▆▁█▅
GET   ████████████████████  1,240
POST  ██████▋               410
```

`ToTable` makes one column per public property and right-aligns numbers. `ToSparkline` draws one block per value, scaled between the smallest and the largest value. `ToBarChart` scales every bar to the largest value. Its number argument is the width of the longest bar in characters, and it is 40 when you leave it out.

:::info
`ToTable` formats numbers with the current culture, so on a `de-DE` machine `249.90` prints as `249,90`. If the box characters print as `?` on Windows, set `Console.OutputEncoding = System.Text.Encoding.UTF8;` before you print.
:::

Learn more: [Console output](./console-output.md).

## Next steps {#next-steps}

- Read [Conventions](./conventions.md) for the null, culture and exception rules that every method follows.
- Browse [Examples](./examples.md) for longer, real-world scenarios.
- Use the [API reference](./api-reference.md) to find any method by name.

## See also {#see-also}

- [Overview](./overview.mdx)
- [Installation](./installation.md)
- [Await anything](./await-anything.md)
- [Upgrading from 1.x](./upgrading-from-1x.md)
