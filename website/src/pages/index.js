import React from 'react';
import clsx from 'clsx';
import Link from '@docusaurus/Link';
import useBaseUrl from '@docusaurus/useBaseUrl';
import useDocusaurusContext from '@docusaurus/useDocusaurusContext';
import Layout from '@theme/Layout';
import Heading from '@theme/Heading';
import CodeBlock from '@theme/CodeBlock';
import Tabs from '@theme/Tabs';
import TabItem from '@theme/TabItem';
import Icon from '@site/src/components/home/Icon';
import CopyCommand from '@site/src/components/home/CopyCommand';
import ConsoleDemo from '@site/src/components/home/ConsoleDemo';
import styles from './index.module.css';

// Every sample and every result on this page was compiled and run against the package (net10.0, C# latest).
// Keep it that way: change a result only after running the changed code.

// Counted in src/Masterly.Extensions.Core/PublicAPI.Unshipped.txt, overloads included: 548 classic `this`
// extension methods plus 10 C# 14 extension members (properties, static members and operators).
const publicExtensionCount = 558;

const heroCalls = [
  {call: '"getHTTPResponse".ToKebabCase()', result: '"get-http-response"', position: 'chipTopLeft'},
  {call: '"box".ToQuantity(2)', result: '"2 boxes"', position: 'chipTopRight'},
  {call: '"1d 2h 30m".ToTimeSpan()', result: '1.02:30:00', position: 'chipBottomLeft'},
  {call: '2024.ToRoman()', result: '"MMXXIV"', position: 'chipBottomRight'},
];

const stats = [
  {value: '0', label: 'third-party dependencies. Only System.Text.Json, and only on netstandard2.1.'},
  {value: 'netstandard2.1 + net10.0', label: 'Any .NET Core 3.0+ or .NET 5+ app, with a tuned .NET 10 build.'},
  {value: 'Trim + AOT', label: 'Annotated: warnings appear only where reflection is used.'},
  {value: String(publicExtensionCount), label: 'public extension methods and members, overloads counted.'},
];

const languageSamples = [
  {
    value: 'await',
    label: 'Await anything',
    caption:
      'C# awaits any value that has a GetAwaiter method, and an extension method counts. The package adds one to task tuples, task lists, TimeSpan, SemaphoreSlim, Process and CancellationToken.',
    to: '/docs/await-anything',
    code: `(User user, Order[] orders) = await (GetUserAsync(id), GetOrdersAsync(id)); // both at once
string[] pages = await urls.Select(FetchAsync);    // a whole list of tasks
await 2.Seconds();                                 // a delay
using (await _lock) { /* one caller at a time */ } // a SemaphoreSlim
int exitCode = await Process.Start("git", "pull"); // a process, to its exit code
await stoppingToken;                               // until shutdown is requested`,
  },
  {
    value: 'foreach',
    label: 'foreach and deconstruction',
    caption:
      'foreach needs only a GetEnumerator method, and deconstruction only a Deconstruct method. Extensions supply both for ranges, lists, time spans, dates and readers.',
    to: '/docs/foreach-and-deconstruction',
    code: `foreach (int i in 0..5) { }                                     // 0, 1, 2, 3, 4
foreach (int i in (0..100).Step(25)) { }                        // 0, 25, 50, 75
IEnumerable<int> squares = from i in 0..10 where i % 2 == 0 select i * i; // 0, 4, 16, 36, 64
(string name, string domain) = "ahmad@example.com".Split('@');  // "ahmad", "example.com"
(int hours, int minutes, int seconds) = TimeSpan.FromMinutes(150); // 2, 30, 0
foreach (DateTime day in start.To(end)) { }                     // every day, both ends included
foreach ((string item, int index) in items.WithIndex()) { }     // each item with its position
foreach (string line in reader) { }                             // a TextReader, line by line`,
  },
  {
    value: 'members',
    label: 'C# 14 extension members',
    caption:
      'Extension properties, static members and operators, where they read best. The syntax needs the .NET 10 SDK; older compilers still get every classic method.',
    to: '/docs/extension-members',
    code: `if (name.IsBlank) { }                                        // a property on string
string rule = "-" * 40;                                      // an operator on string
Dictionary<string, string> settings = defaults + overrides;  // merge, the right side wins
string id = Guid.NewShortId();                               // a static member on Guid
TimeSpan fortnight = TimeSpan.FromWeeks(2);                  // 14.00:00:00
DateTime moment = DateTime.FromUnixTimeSeconds(1715774400);  // 2024-05-15 12:00:00 UTC`,
  },
  {
    value: 'strings',
    label: 'Strings for people',
    caption:
      'Recase, slug, mask, pluralize, spell out and suggest. Formatting is invariant and comparisons are ordinal, so results do not change with the server culture.',
    to: '/docs/text-and-humanize',
    code: `"getHTTPResponse".ToKebabCase();           // "get-http-response"
"Hello, World! 2024".ToSlug();             // "hello-world-2024"
"4111111111111111".Mask();                 // "************1111"
"box".ToQuantity(2);                       // "2 boxes"
123.ToWords();                             // "one hundred twenty-three"
"1d 2h 30m".ToTimeSpan().ToHumanString();  // "1 day, 2 hours, 30 minutes"
commands.ClosestMatch("statsu");           // "status"
now.AddMinutes(-5).ToRelativeTime(now);    // "5 minutes ago"`,
  },
  {
    value: 'pipelines',
    label: 'Pipelines and resilience',
    caption:
      'Bounded concurrency, retries with backoff, timing, fallbacks, single-flight loads and promise-style chaining, as extensions on sequences, Task and Func, plus the static Retry class.',
    to: '/docs/tasks',
    code: `string[] bodies = await urls.SelectAsync(FetchAsync, maxConcurrency: 4); // bounded, in order
Order order = await Retry.ExecuteAsync(() => api.GetOrderAsync(id), 3, 200.Milliseconds());
(Report report, TimeSpan elapsed) = await BuildReportAsync().Timed();   // result + duration
byte[] file = await mirrors.Select(DownloadAsync).FirstSuccessful();    // fastest healthy mirror
decimal price = await GetPriceAsync().WithFallback(0m, 2.Seconds());    // never hang the page
Func<Task<Config>> sharedLoad = load.SingleFlight();                    // many callers, one load
Config config = await LoadAsync().Then(Parse).Catch<ParseException, Config>(ex => Config.Default);`,
  },
];

// Order matters: with three columns, the two wide cards land at the start of row 1 and the end of row 3.
const features = [
  {
    icon: 'text',
    title: 'Text for people',
    text: 'Plurals, numbers in words, durations and relative times, all in invariant English, so a label reads the same on every server.',
    to: '/docs/text-and-humanize',
    wide: true,
    visual: 'humanize',
  },
  {
    icon: 'braces',
    title: 'Read what people type',
    text: '`"10 MB"`, `"1d 2h 30m"` and `"/users/{id}"` templates become numbers, durations and values. `TryParse<int>()` returns null instead of throwing.',
    to: '/docs/string-parsing',
  },
  {
    icon: 'chart',
    title: 'Statistics in one call',
    text: '`Percentile`, `Median` and `StandardDeviation` for int, long, double and decimal, plus `WithoutOutliers` before you report.',
    to: '/docs/statistics',
  },
  {
    icon: 'tree',
    title: 'Diffs and build order',
    text: '`DiffWith` splits two lists into added, removed, changed and unchanged by key. `TopologicalSort` orders dependencies and names the cycle.',
    to: '/docs/diff-and-dependencies',
  },
  {
    icon: 'list',
    title: 'Paging and safe sorting',
    text: '`ToPage` returns a `Page<T>` with totals. `SortBy` reads a `?sort=` string and, given an allow-list, sorts only by the properties you name. Both run in SQL on `IQueryable`.',
    to: '/docs/paging-and-sorting',
  },
  {
    icon: 'sparkles',
    title: 'Did you mean?',
    text: '`ClosestMatch` suggests `"status"` for `"statsu"`, `ToClosestEnum` forgives typos, and `OrderByNatural` puts file2 before file10.',
    to: '/docs/fuzzy-and-natural',
  },
  {
    icon: 'shield',
    title: 'Logs that keep secrets',
    text: '`ToSafeJson` replaces passwords, tokens, API keys and card numbers with `"***"` at any depth, so a request or an entity can go straight into a log.',
    to: '/docs/json-and-safe-logging',
    wide: true,
    visual: 'safeJson',
  },
  {
    icon: 'layers',
    title: 'Compare, clone and map',
    text: '`CompareProperties` for audit trails, `DeepClone`, `MapTo` for DTOs and `UpdateFrom` for PATCH, without a mapping library.',
    to: '/docs/compare-clone-map',
  },
  {
    icon: 'zap',
    title: 'Functions with manners',
    text: '`Memoize`, `Debounce`, `Throttle` and `SingleFlight` wrap a delegate and return one you call as before.',
    to: '/docs/functions',
  },
  {
    icon: 'box',
    title: 'Trim and AOT aware',
    text: 'The .NET 10 build is marked trim- and AOT-compatible. Reflection-based members say so with a warning at the call site.',
    to: '/docs/trimming-and-aot',
  },
];

// Feature text marks code with backticks; each `span` renders as an unbreakable <code> chip.
function InlineCode({text}) {
  return text.split('`').map((piece, index) =>
    index % 2 === 1 ? (
      <code key={index} className={styles.inlineCode}>
        {piece}
      </code>
    ) : (
      <React.Fragment key={index}>{piece}</React.Fragment>
    ),
  );
}

// Results printed by the verification program.
const humanizeRows = [
  {call: '"box".ToQuantity(2)', result: '2 boxes'},
  {call: '123.ToWords()', result: 'one hundred twenty-three'},
  {call: '21.ToOrdinal()', result: '21st'},
  {call: '90.Minutes().ToHumanString()', result: '1 hour, 30 minutes'},
  {call: 'now.AddHours(-3).ToRelativeTime(now)', result: '3 hours ago'},
];

const safeJsonCall = 'account.ToSafeJson()';
const safeJsonOutput = '{"Name":"Ahmad","Email":"ahmad@example.com","Password":"***","ApiToken":"***"}';

const areas = [
  {
    icon: 'text',
    title: 'Strings',
    text: 'Predicates, casing, reshaping, parsing, humanizing, encoding and fuzzy matching.',
    to: '/docs/string-predicates',
    methods: [
      {name: 'ContainsIgnoreCase', to: '/docs/string-predicates'},
      {name: 'ToKebabCase', to: '/docs/string-casing'},
      {name: 'Truncate', to: '/docs/string-manipulation'},
      {name: 'ExtractWith', to: '/docs/string-parsing'},
      {name: 'ToQuantity', to: '/docs/text-and-humanize'},
    ],
  },
  {
    icon: 'layers',
    title: 'Collections',
    text: 'Query, transform, measure, diff, page and sort sequences, dictionaries and lists.',
    to: '/docs/querying-sequences',
    methods: [
      {name: 'WithIndex', to: '/docs/querying-sequences'},
      {name: 'Window', to: '/docs/transforming-sequences'},
      {name: 'Percentile', to: '/docs/statistics'},
      {name: 'DiffWith', to: '/docs/diff-and-dependencies'},
      {name: 'ToPage', to: '/docs/paging-and-sorting'},
    ],
  },
  {
    icon: 'box',
    title: 'Objects',
    text: 'Convert, compare, clone and map objects, and turn them into JSON that is safe to log.',
    to: '/docs/objects',
    methods: [
      {name: 'To<T>', to: '/docs/objects'},
      {name: 'DeepClone', to: '/docs/compare-clone-map'},
      {name: 'CompareProperties', to: '/docs/compare-clone-map'},
      {name: 'MapTo', to: '/docs/compare-clone-map'},
      {name: 'ToSafeJson', to: '/docs/json-and-safe-logging'},
    ],
  },
  {
    icon: 'activity',
    title: 'Async',
    text: 'Run tasks with limits, retries and timeouts, and wrap functions to memoize or debounce them.',
    to: '/docs/tasks',
    methods: [
      {name: 'SelectAsync', to: '/docs/tasks'},
      {name: 'Timed', to: '/docs/tasks'},
      {name: 'WithFallback', to: '/docs/tasks'},
      {name: 'Memoize', to: '/docs/functions'},
      {name: 'Debounce', to: '/docs/functions'},
    ],
  },
  {
    icon: 'clock',
    title: 'Time and numbers',
    text: 'Dates and durations, number formatting and conversion, and repeatable random values.',
    to: '/docs/dates',
    methods: [
      {name: 'ToRelativeTime', to: '/docs/dates'},
      {name: 'StartOfWeek', to: '/docs/dates'},
      {name: 'ToHumanString', to: '/docs/durations'},
      {name: 'ToWords', to: '/docs/numbers'},
      {name: 'ToFileSize', to: '/docs/numbers'},
    ],
  },
  {
    icon: 'terminal',
    title: 'Types and system',
    text: 'Types, enums, exceptions, disposables, streams, processes, culture and URLs.',
    to: '/docs/types-and-reflection',
    methods: [
      {name: 'GetFriendlyName', to: '/docs/types-and-reflection'},
      {name: 'GetFlags', to: '/docs/enums'},
      {name: 'ToClosestEnum', to: '/docs/enums'},
      {name: 'GetAllMessages', to: '/docs/exceptions-and-disposables'},
      {name: 'WithQuery', to: '/docs/io-and-system'},
    ],
  },
];

function Hero() {
  const {siteConfig} = useDocusaurusContext();
  const version = siteConfig.customFields.packageVersion;
  return (
    <header className={styles.hero}>
      <div className={styles.heroBackdrop} aria-hidden="true" />
      <div className={clsx('container', styles.heroGrid)}>
        <div className={styles.heroCopy}>
          <Link className={styles.eyebrow} to="/docs/upgrading-from-1x">
            <span className={styles.eyebrowVersion}>v{version}</span>
            <span>is out: upgrading from 1.x</span>
            <Icon name="arrow-right" size={14} />
          </Link>
          <Heading as="h1" className={styles.heroTitle}>
            Extension methods that <span className={styles.heroAccent}>feel built in.</span>
          </Heading>
          <p className={styles.heroLead}>
            A dependency-free library of {publicExtensionCount} extension methods for .NET that live in the BCL
            namespaces, so they appear on your strings, lists and tasks without a single <code>using</code>.
          </p>
          <div className={styles.heroActions}>
            <Link className={clsx('button button--lg', styles.primaryButton)} to="/docs/quick-start">
              Get started
              <Icon name="arrow-right" size={18} />
            </Link>
            <Link className={clsx('button button--lg', styles.secondaryButton)} to="/docs/overview">
              Browse the docs
            </Link>
          </div>
        </div>
        <div className={styles.heroVisual}>
          <div className={styles.heroGlow} aria-hidden="true" />
          <img
            className={styles.heroMark}
            src={useBaseUrl('/img/logo.svg')}
            alt="Masterly.Extensions.Core logo: a value, a member-access dot and a pair of parentheses"
            width="256"
            height="256"
          />
          <ul className={styles.chips} aria-label="Example calls and their results">
            {heroCalls.map((item) => (
              <li key={item.call} className={clsx(styles.chip, styles[item.position])}>
                <code className={styles.chipCall}>{item.call}</code>
                <span className={styles.chipResult}>
                  <span className={styles.chipArrow} aria-hidden="true">
                    →
                  </span>
                  <span className={styles.srOnly}>returns </span>
                  {item.result}
                </span>
              </li>
            ))}
          </ul>
        </div>
      </div>
    </header>
  );
}

function Install() {
  return (
    <section className={styles.install} aria-labelledby="install-title">
      <div className={clsx('container', styles.installInner)}>
        <Heading as="h2" id="install-title" className={styles.installTitle}>
          Install from NuGet
        </Heading>
        <CopyCommand command="dotnet add package Masterly.Extensions.Core" className={styles.installCommand} />
        <Link to="/docs/installation" className={styles.inlineLink}>
          Installation guide
          <Icon name="arrow-right" size={14} />
        </Link>
      </div>
    </section>
  );
}

function SectionHeader({id, eyebrow, title, children}) {
  return (
    <div className={styles.sectionHeader}>
      <div className={styles.sectionEyebrow}>{eyebrow}</div>
      <Heading as="h2" id={id} className={styles.sectionTitle}>
        {title}
      </Heading>
      {children && <p className={styles.sectionLead}>{children}</p>}
    </div>
  );
}

function Demo() {
  return (
    <section className={styles.section} aria-labelledby="demo-title">
      <div className="container">
        <SectionHeader id="demo-title" eyebrow="See it run" title="A latency report, straight to the console">
          One outlier turns a 114 ms p95 into 1,104 ms. WithoutOutliers, Percentile, ToSparkline, ToBarChart and
          ToTable show it in the console, with no charting or table package.
        </SectionHeader>
        <ConsoleDemo />
        <p className={styles.demoNote}>
          This is the real output of the program, run on .NET 10.{' '}
          <Link to="/docs/console-output" className={styles.inlineLink}>
            Console output guide
            <Icon name="arrow-right" size={14} />
          </Link>
        </p>
        <ul className={styles.statsGrid} aria-label="At a glance">
          {stats.map((stat) => (
            <li key={stat.value} className={styles.stat}>
              <span className={styles.statValue}>{stat.value}</span>
              <span className={styles.statLabel}>{stat.label}</span>
            </li>
          ))}
        </ul>
      </div>
    </section>
  );
}

function Language() {
  return (
    <section className={clsx(styles.section, styles.sectionAlt)} aria-labelledby="language-title">
      <div className="container">
        <SectionHeader id="language-title" eyebrow="Language" title="C# that reads like the framework">
          C# binds await, foreach, deconstruction and query syntax to methods by name, so an extension method can
          switch them on. The package does that for the types you already use.
        </SectionHeader>
        <div className={styles.tabsCard}>
          <Tabs className={styles.tabs}>
            {languageSamples.map((sample) => (
              <TabItem key={sample.value} value={sample.value} label={sample.label}>
                <p className={styles.tabCaption}>
                  {sample.caption}{' '}
                  <Link to={sample.to} className={styles.inlineLink}>
                    Learn more
                    <Icon name="arrow-right" size={14} />
                  </Link>
                </p>
                <CodeBlock language="csharp">{sample.code}</CodeBlock>
              </TabItem>
            ))}
          </Tabs>
        </div>
      </div>
    </section>
  );
}

// A narrow card may wrap a call only before a member-access dot, never inside a name.
function BreakBeforeDots({text}) {
  return text.split('.').map((piece, index) => (
    <React.Fragment key={index}>
      {index > 0 && (
        <>
          <wbr />.
        </>
      )}
      {piece}
    </React.Fragment>
  ));
}

function HumanizeVisual() {
  return (
    <dl className={styles.pairs}>
      {humanizeRows.map((row) => (
        <div key={row.call} className={styles.pair}>
          <dt>
            <code>
              <BreakBeforeDots text={row.call} />
            </code>
          </dt>
          <dd>{row.result}</dd>
        </div>
      ))}
    </dl>
  );
}

// The JSON may wrap only after a comma or a colon, never inside a name or a value.
function SafeJsonVisual() {
  const tokens = safeJsonOutput.split(/("\*\*\*"|[,:])/).filter(Boolean);
  return (
    <div className={styles.json}>
      <code className={styles.jsonCall}>{safeJsonCall}</code>
      <code className={styles.jsonOutput}>
        {tokens.map((token, index) => {
          if (token === '"***"') {
            return (
              <mark key={index} className={styles.masked}>
                {token}
              </mark>
            );
          }
          if (token === ',' || token === ':') {
            return (
              <React.Fragment key={index}>
                {token}
                <wbr />
              </React.Fragment>
            );
          }
          return <React.Fragment key={index}>{token}</React.Fragment>;
        })}
      </code>
    </div>
  );
}

function Features() {
  return (
    <section className={styles.section} aria-labelledby="features-title">
      <div className="container">
        <SectionHeader id="features-title" eyebrow="Capabilities" title="The helpers you keep rewriting, written once">
          Every method validates its arguments, carries nullable annotations and is covered by tests, so you can
          delete the copy in your utilities folder.
        </SectionHeader>
        <div className={styles.bento}>
          {features.map((feature) => (
            <Link
              key={feature.title}
              to={feature.to}
              className={clsx(styles.featureCard, feature.wide && styles.featureWide)}>
              <div className={styles.featureBody}>
                <span className={styles.featureIcon}>
                  <Icon name={feature.icon} size={20} />
                </span>
                <Heading as="h3" className={styles.featureTitle}>
                  {feature.title}
                </Heading>
                <p className={styles.featureText}>
                  <InlineCode text={feature.text} />
                </p>
                <span className={styles.featureMore}>
                  Read the guide
                  <Icon name="arrow-right" size={14} />
                </span>
              </div>
              {feature.visual === 'humanize' && <HumanizeVisual />}
              {feature.visual === 'safeJson' && <SafeJsonVisual />}
            </Link>
          ))}
        </div>
      </div>
    </section>
  );
}

function Areas() {
  return (
    <section className={clsx(styles.section, styles.sectionAlt)} aria-labelledby="areas-title">
      <div className="container">
        <SectionHeader id="areas-title" eyebrow="Areas" title="Six areas, one package">
          Start from the area you need. Each method name opens the guide that explains it.
        </SectionHeader>
        <div className={styles.areas}>
          {areas.map((area) => (
            <article key={area.title} className={styles.areaCard}>
              <div className={styles.areaTop}>
                <span className={styles.areaIcon}>
                  <Icon name={area.icon} size={18} />
                </span>
                <Heading as="h3" className={styles.areaTitle}>
                  <Link to={area.to} className={styles.areaLink}>
                    {area.title}
                  </Link>
                </Heading>
              </div>
              <p className={styles.areaText}>{area.text}</p>
              <ul className={styles.methods} aria-label={`${area.title} methods`}>
                {area.methods.map((method) => (
                  <li key={method.name}>
                    <Link to={method.to} className={styles.method}>
                      {method.name}
                    </Link>
                  </li>
                ))}
              </ul>
            </article>
          ))}
        </div>
      </div>
    </section>
  );
}

function CallToAction() {
  return (
    <section className={styles.cta} aria-labelledby="cta-title">
      <div className={clsx('container', styles.ctaInner)}>
        <img className={styles.ctaMark} src={useBaseUrl('/img/logo.svg')} alt="" width="72" height="72" />
        <Heading as="h2" id="cta-title" className={styles.ctaTitle}>
          Write less glue code today.
        </Heading>
        <p className={styles.ctaText}>
          The Quick Start takes one console app through strings, parsing, collections, tasks, objects, time and
          console output in seven short steps.
        </p>
        <div className={styles.heroActions}>
          <Link className={clsx('button button--lg', styles.primaryButton)} to="/docs/quick-start">
            Open the Quick Start
            <Icon name="arrow-right" size={18} />
          </Link>
          <Link className={clsx('button button--lg', styles.secondaryButton)} to="/docs/examples">
            See real-world examples
          </Link>
        </div>
      </div>
    </section>
  );
}

export default function Home() {
  return (
    <Layout
      title="Extension methods that feel built in"
      description={`A dependency-free library of ${publicExtensionCount} C# extension methods for strings, collections, objects, tasks, dates, numbers and types, in the BCL namespaces so no using is needed.`}>
      <Hero />
      <main>
        <Install />
        <Demo />
        <Language />
        <Features />
        <Areas />
        <CallToAction />
      </main>
    </Layout>
  );
}
