import React, {useCallback, useEffect, useRef, useState} from 'react';
import clsx from 'clsx';
import CodeBlock from '@theme/CodeBlock';
import Icon from './Icon';
import styles from './ConsoleDemo.module.css';

// A complete top-level program. It was compiled and run against the package on net10.0, and `output` below is
// what it printed, character for character. Change one only together with the other.
const code = `double[] latencies = [118, 92, 104, 97, 2310, 101, 95, 99, 110, 93, 106, 98];
double[] typical = latencies.WithoutOutliers().ToArray();

Console.WriteLine($"raw    {latencies.ToSparkline(),-12}  p95 {latencies.Percentile(95):0} ms");
Console.WriteLine($"clean  {typical.ToSparkline(),-12}  p95 {typical.Percentile(95):0} ms");

Endpoint[] endpoints =
[
    new("GET /orders", 1240, 104),
    new("GET /users", 655, 97),
    new("POST /orders", 410, 231),
];

Console.WriteLine(endpoints.ToBarChart(e => e.Route, e => e.Calls, 20));
Console.WriteLine(endpoints.ToTable());

record Endpoint(string Route, int Calls, int P95);`;

const output = `raw    ▁▁▁▁█▁▁▁▁▁▁▁  p95 1104 ms
clean  █▁▄▂▃▂▃▆▁▅▃   p95 114 ms
GET /orders   ████████████████████  1,240
GET /users    ██████████▋           655
POST /orders  ██████▋               410
┌──────────────┬───────┬─────┐
│ Route        │ Calls │ P95 │
├──────────────┼───────┼─────┤
│ GET /orders  │  1240 │ 104 │
│ GET /users   │   655 │  97 │
│ POST /orders │   410 │ 231 │
└──────────────┴───────┴─────┘`;

const outputLines = output.split('\n');
const finalStep = outputLines.length;
const firstLineDelayMs = 420;
const lineDelayMs = 110;

// Colors runs of block elements (sparklines, bars) and box-drawing characters; the text itself is never changed.
const tokenPattern = /([▁-▏]+)|([─-╿]+)|(p95 1104 ms)/g;

function renderLine(line) {
  const parts = [];
  let last = 0;
  for (const match of line.matchAll(tokenPattern)) {
    if (match.index > last) {
      parts.push(line.slice(last, match.index));
    }
    const className = match[1] ? styles.bar : match[2] ? styles.frame : styles.hot;
    parts.push(
      <span key={match.index} className={className}>
        {match[0]}
      </span>,
    );
    last = match.index + match[0].length;
  }
  if (last < line.length) {
    parts.push(line.slice(last));
  }
  return parts;
}

function prefersReducedMotion() {
  return typeof window !== 'undefined' && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
}

/**
 * A C# file next to the console output it produces. The output "prints" line by line the first time the panel
 * scrolls into view, and again on Run. Every line is in the DOM from the start (hidden lines are only transparent),
 * so screen readers get the whole output and the animation never shifts the layout. The server render shows the
 * finished output, so the panel is complete without JavaScript.
 */
export default function ConsoleDemo() {
  const [step, setStep] = useState(finalStep);
  const [running, setRunning] = useState(false);
  const container = useRef(null);

  const run = useCallback(() => {
    if (prefersReducedMotion()) {
      setStep(finalStep);
      setRunning(false);
      return;
    }
    setStep(0);
    setRunning(true);
  }, []);

  useEffect(() => {
    if (!running) {
      return undefined;
    }
    if (step >= finalStep) {
      setRunning(false);
      return undefined;
    }
    const timer = setTimeout(() => setStep((current) => current + 1), step === 0 ? firstLineDelayMs : lineDelayMs);
    return () => clearTimeout(timer);
  }, [running, step]);

  // Play once when the panel first scrolls into view. A panel already on screen at load keeps its finished output,
  // so nothing the reader is looking at disappears.
  useEffect(() => {
    const element = container.current;
    if (!element || typeof IntersectionObserver === 'undefined' || prefersReducedMotion()) {
      return undefined;
    }
    const bounds = element.getBoundingClientRect();
    if (bounds.top < window.innerHeight && bounds.bottom > 0) {
      return undefined;
    }
    setStep(0);
    const observer = new IntersectionObserver(
      (entries) => {
        if (entries.some((entry) => entry.isIntersecting)) {
          observer.disconnect();
          run();
        }
      },
      {threshold: 0.35},
    );
    observer.observe(element);
    return () => observer.disconnect();
  }, [run]);

  const done = step >= finalStep;

  return (
    <div className={styles.window} ref={container}>
      <div className={styles.titleBar}>
        <span className={styles.dots} aria-hidden="true">
          <span />
          <span />
          <span />
        </span>
        <span className={styles.fileName}>LatencyReport.cs</span>
        <span className={styles.target}>net10.0</span>
        <button type="button" className={styles.runButton} onClick={run} disabled={running}>
          <Icon name={done ? 'replay' : 'play'} size={14} />
          <span>{done ? 'Run again' : running ? 'Running' : 'Run'}</span>
        </button>
      </div>

      <div className={styles.panes}>
        <div className={styles.codePane}>
          <CodeBlock language="csharp" className={styles.code}>
            {code}
          </CodeBlock>
        </div>

        <section className={styles.console} aria-labelledby="console-demo-output">
          <div className={styles.consoleHeader}>
            <span id="console-demo-output" className={styles.consoleTitle}>
              <Icon name="terminal" size={14} />
              Console output
            </span>
            <span className={styles.status} role="status" aria-live="polite">
              {done ? 'exit code 0' : 'running…'}
            </span>
          </div>
          <pre className={styles.screen}>
            <span className={styles.prompt}>
              <span className={styles.promptSign} aria-hidden="true">
                ${' '}
              </span>
              dotnet run
            </span>
            {outputLines.map((line, index) => (
              <span
                key={index}
                className={clsx(
                  styles.line,
                  index < step ? styles.shown : styles.pending,
                  running && index === step - 1 && styles.current,
                )}>
                {renderLine(line)}
              </span>
            ))}
          </pre>
        </section>
      </div>
    </div>
  );
}
