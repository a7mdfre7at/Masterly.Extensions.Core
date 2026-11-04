// @ts-check

/**
 * A sidebar category whose label links to a generated overview page of cards (one per page, using each
 * page's front-matter description).
 * @param {string} label
 * @param {string} slug
 * @param {string} description
 * @param {string[]} items
 * @param {boolean} [collapsed]
 * @returns {import('@docusaurus/plugin-content-docs').SidebarItemCategory}
 */
function section(label, slug, description, items, collapsed = false) {
  return {
    type: 'category',
    label,
    collapsed,
    link: {type: 'generated-index', slug: `/category/${slug}`, title: label, description},
    items,
  };
}

/** @type {import('@docusaurus/plugin-content-docs').SidebarsConfig} */
const sidebars = {
  docs: [
    section(
      'Getting started',
      'getting-started',
      'Install the package, take a short tour, and learn the rules every method follows.',
      ['overview', 'installation', 'quick-start', 'conventions'],
    ),
    section(
      'Language superpowers',
      'language',
      'Make await, foreach, deconstruction and collection initializers work on types that do not support them on their own.',
      ['await-anything', 'foreach-and-deconstruction', 'collection-initializers', 'extension-members'],
    ),
    section('Strings', 'strings', 'Check, recase, reshape, parse, humanize, encode and fuzzy-match text.', [
      'string-predicates',
      'string-casing',
      'string-manipulation',
      'string-parsing',
      'text-and-humanize',
      'encoding-and-validation',
      'fuzzy-and-natural',
    ]),
    section(
      'Collections',
      'collections',
      'Query, transform, measure, diff, page and sort sequences, and work with dictionaries and lists.',
      [
        'querying-sequences',
        'transforming-sequences',
        'statistics',
        'diff-and-dependencies',
        'paging-and-sorting',
        'dictionaries',
        'lists-and-collections',
      ],
    ),
    'console-output',
    section(
      'Objects',
      'objects',
      'Convert, compare, clone and map objects, and turn them into JSON that is safe to log.',
      ['objects', 'compare-clone-map', 'json-and-safe-logging'],
    ),
    section(
      'Async and functions',
      'async',
      'Run tasks with limits, retries and timeouts, and wrap functions to memoize, debounce or throttle them.',
      ['tasks', 'functions'],
    ),
    section(
      'Time and numbers',
      'time-and-numbers',
      'Work with dates and durations, format and convert numbers, and generate repeatable random values.',
      ['dates', 'durations', 'numbers', 'random'],
    ),
    section(
      'Types and system',
      'types-and-system',
      'Inspect types and enums, handle exceptions and disposables, and read streams, processes and URLs.',
      ['types-and-reflection', 'enums', 'exceptions-and-disposables', 'io-and-system'],
    ),
    'examples',
    section(
      'Reference',
      'reference',
      'Every public member, how the package behaves under trimming and Native AOT, and the 1.x to 2.0 upgrade guide.',
      ['api-reference', 'trimming-and-aot', 'upgrading-from-1x'],
    ),
  ],
};

export default sidebars;
