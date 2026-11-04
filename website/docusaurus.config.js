// @ts-check
// Docusaurus configuration for the Masterly.Extensions.Core documentation site.
// See: https://docusaurus.io/docs/api/docusaurus-config

import {execFileSync} from 'node:child_process';
import fs from 'node:fs';
import path from 'node:path';
import {fileURLToPath} from 'node:url';
import {themes as prismThemes} from 'prism-react-renderer';

const repositoryUrl = 'https://github.com/a7mdfre7at/Masterly.Extensions.Core';
const nugetUrl = 'https://www.nuget.org/packages/Masterly.Extensions.Core';
const changelogUrl = `${repositoryUrl}/blob/master/CHANGELOG.md`;
const roadmapUrl = `${repositoryUrl}/blob/master/ROADMAP.md`;
const socialImageUrl = 'img/social-card.png';

// The package version has one source of truth: <Version> in the library project file.
const siteDirectory = path.dirname(fileURLToPath(import.meta.url));
const projectFile = path.join(siteDirectory, '..', 'src', 'Masterly.Extensions.Core', 'Masterly.Extensions.Core.csproj');
const projectXml = fs.readFileSync(projectFile, 'utf8');
const versionMatch = /<Version>([^<]+)<\/Version>/.exec(projectXml);
if (!versionMatch) {
  throw new Error(`${projectFile} has no <Version> element.`);
}
const packageVersion = versionMatch[1].trim();
const majorMinor = packageVersion.split('.').slice(0, 2).join('.');

// "Last updated" dates come from Git history, and Docusaurus throws when the site is built outside a worktree
// or in one with no commits (a source archive, a fresh copy). Show the dates only when there is history to read.
// CI checks out with fetch-depth: 0 so every date is accurate.
function hasGitHistory() {
  try {
    execFileSync('git', ['rev-parse', '--verify', 'HEAD'], {cwd: siteDirectory, stdio: 'ignore'});
    return true;
  } catch {
    return false;
  }
}

const baseUrl = '/Masterly.Extensions.Core/';

/**
 * Prism theme with the comment colour raised to WCAG AA. Most samples put the result in a trailing comment
 * (`// "get-http-response"`), so comments carry content: #587572 measures 4.8:1 on the light code background
 * and #7fa49f measures 6.3:1 on the dark one (#0a1f1e).
 * @param {import('prism-react-renderer').PrismTheme} theme
 * @param {string} commentColor
 * @returns {import('prism-react-renderer').PrismTheme}
 */
function withReadableComments(theme, commentColor) {
  return {
    ...theme,
    styles: theme.styles.map((entry) =>
      entry.types.includes('comment') ? {...entry, style: {...entry.style, color: commentColor}} : entry,
    ),
  };
}

/** @type {import('@docusaurus/types').Config} */
const config = {
  title: 'Masterly.Extensions.Core',
  tagline: 'Extension methods that feel built in.',

  future: {
    v4: true,
  },

  url: 'https://a7mdfre7at.github.io',
  baseUrl,
  organizationName: 'a7mdfre7at',
  projectName: 'Masterly.Extensions.Core',
  trailingSlash: false,

  onBrokenLinks: 'throw',
  onBrokenAnchors: 'throw',

  customFields: {
    packageVersion,
    repositoryUrl,
    nugetUrl,
  },

  markdown: {
    // .md files are plain CommonMark, so C# generics such as IEnumerable<T> need no escaping.
    format: 'detect',
    hooks: {
      onBrokenMarkdownLinks: 'throw',
    },
  },

  headTags: [
    {tagName: 'link', attributes: {rel: 'preconnect', href: 'https://fonts.googleapis.com'}},
    {tagName: 'link', attributes: {rel: 'preconnect', href: 'https://fonts.gstatic.com', crossorigin: 'anonymous'}},
    // PNG first as the fallback for browsers without SVG favicons (older Safari); the SVG after it wins elsewhere.
    {
      tagName: 'link',
      attributes: {rel: 'icon', type: 'image/png', sizes: '32x32', href: `${baseUrl}icons/favicon-32.png`},
    },
    {tagName: 'link', attributes: {rel: 'icon', type: 'image/svg+xml', href: `${baseUrl}img/favicon.svg`}},
    {
      tagName: 'link',
      attributes: {rel: 'apple-touch-icon', sizes: '180x180', href: `${baseUrl}icons/apple-touch-icon.png`},
    },
    // Matches the navbar background in each color mode.
    {tagName: 'meta', attributes: {name: 'theme-color', media: '(prefers-color-scheme: light)', content: '#ffffff'}},
    {tagName: 'meta', attributes: {name: 'theme-color', media: '(prefers-color-scheme: dark)', content: '#061716'}},
  ],

  stylesheets: [
    'https://fonts.googleapis.com/css2?family=IBM+Plex+Sans:ital,wght@0,400;0,500;0,600;0,700;1,400&family=JetBrains+Mono:wght@400;500;600&display=swap',
  ],

  i18n: {
    defaultLocale: 'en',
    locales: ['en'],
  },

  presets: [
    [
      'classic',
      /** @type {import('@docusaurus/preset-classic').Options} */
      ({
        docs: {
          // A single version: website/docs is served at /docs and always describes the current release.
          sidebarPath: './sidebars.js',
          editUrl: `${repositoryUrl}/tree/master/website/`,
          showLastUpdateTime: hasGitHistory(),
        },
        blog: false,
        theme: {
          customCss: './src/css/custom.css',
        },
      }),
    ],
  ],

  themes: [
    [
      '@easyops-cn/docusaurus-search-local',
      /** @type {import('@easyops-cn/docusaurus-search-local').PluginOptions} */
      ({
        hashed: true,
        indexBlog: false,
        docsRouteBasePath: '/docs',
        highlightSearchTermsOnTargetPage: true,
        explicitSearchResultPath: true,
        searchResultLimits: 10,
        searchBarShortcutHint: true,
      }),
    ],
  ],

  themeConfig:
    /** @type {import('@docusaurus/preset-classic').ThemeConfig} */
    ({
      image: socialImageUrl,
      metadata: [
        {
          name: 'keywords',
          content:
            '.NET, C#, extension methods, extension members, LINQ, string extensions, collections, netstandard2.1',
        },
      ],
      colorMode: {
        defaultMode: 'dark',
        respectPrefersColorScheme: true,
      },
      announcementBar: {
        id: `release-${majorMinor}`,
        content: `<strong>${packageVersion}</strong>: a rewrite with no dependencies, C# 14 extension members and trim-safe builds. <a href='${baseUrl}docs/upgrading-from-1x'>Upgrading from 1.x →</a>`,
        isCloseable: true,
      },
      docs: {
        sidebar: {
          hideable: true,
          autoCollapseCategories: false,
        },
      },
      tableOfContents: {
        minHeadingLevel: 2,
        maxHeadingLevel: 3,
      },
      navbar: {
        title: 'Masterly.Extensions.Core',
        hideOnScroll: false,
        logo: {
          alt: '',
          src: 'img/logo.svg',
          width: 28,
          height: 28,
        },
        items: [
          {type: 'docSidebar', sidebarId: 'docs', position: 'left', label: 'Docs'},
          {to: '/docs/examples', label: 'Examples', position: 'left'},
          {to: '/docs/api-reference', label: 'API', position: 'left'},
          {
            type: 'html',
            position: 'right',
            value: `<a class="navbar-version" href="${changelogUrl}" title="Changelog">v${packageVersion}</a>`,
          },
          {
            href: nugetUrl,
            position: 'right',
            className: 'navbar-icon-link navbar-icon-link--nuget',
            'aria-label': 'NuGet package',
          },
          {
            href: repositoryUrl,
            position: 'right',
            className: 'navbar-icon-link navbar-icon-link--github',
            'aria-label': 'GitHub repository',
          },
        ],
      },
      footer: {
        style: 'dark',
        links: [
          {
            title: 'Learn',
            items: [
              {label: 'Quick start', to: '/docs/quick-start'},
              {label: 'Conventions', to: '/docs/conventions'},
              {label: 'Real-world examples', to: '/docs/examples'},
            ],
          },
          {
            title: 'Reference',
            items: [
              {label: 'API reference', to: '/docs/api-reference'},
              {label: 'Upgrading from 1.x', to: '/docs/upgrading-from-1x'},
              {label: 'Changelog', href: changelogUrl},
              {label: 'Roadmap', href: roadmapUrl},
            ],
          },
          {
            title: 'Project',
            items: [
              {label: 'GitHub', href: repositoryUrl},
              {label: 'Issues', href: `${repositoryUrl}/issues`},
              {label: 'NuGet', href: nugetUrl},
            ],
          },
        ],
        copyright: `MIT licensed · © ${new Date().getFullYear()} Ahmad Omar Al-Freihat`,
      },
      prism: {
        theme: withReadableComments(prismThemes.oneLight, '#587572'),
        darkTheme: withReadableComments(prismThemes.oneDark, '#7fa49f'),
        additionalLanguages: ['csharp', 'bash', 'json', 'powershell'],
      },
    }),
};

export default config;
