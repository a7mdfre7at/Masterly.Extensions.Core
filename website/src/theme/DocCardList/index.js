import React from 'react';
import clsx from 'clsx';
import Link from '@docusaurus/Link';
import {
  filterDocCardListItems,
  useCurrentSidebarSiblings,
  useDocById,
} from '@docusaurus/plugin-content-docs/client';
import Icon from '@site/src/components/home/Icon';
import styles from './styles.module.css';

// Ejected from @docusaurus/theme-classic (marked safe to swizzle). Renders the cards on generated category pages
// with the site's icon set and full page descriptions instead of emoji and truncated text.
// Keep the icons in step with the LinkCards on docs/overview.mdx.
const iconByDocId = {
  'overview': 'layers',
  'installation': 'box',
  'quick-start': 'zap',
  'conventions': 'checks',
  'await-anything': 'zap',
  'foreach-and-deconstruction': 'layers',
  'collection-initializers': 'box',
  'extension-members': 'sparkles',
  'string-predicates': 'text',
  'string-casing': 'text',
  'string-manipulation': 'text',
  'string-parsing': 'braces',
  'text-and-humanize': 'sparkles',
  'encoding-and-validation': 'shield',
  'fuzzy-and-natural': 'shuffle',
  'querying-sequences': 'list',
  'transforming-sequences': 'layers',
  'statistics': 'chart',
  'diff-and-dependencies': 'tree',
  'paging-and-sorting': 'database',
  'dictionaries': 'braces',
  'lists-and-collections': 'list',
  'console-output': 'terminal',
  'objects': 'box',
  'compare-clone-map': 'layers',
  'json-and-safe-logging': 'shield',
  'tasks': 'activity',
  'functions': 'zap',
  'dates': 'clock',
  'durations': 'clock',
  'numbers': 'hash',
  'random': 'shuffle',
  'types-and-reflection': 'plug',
  'enums': 'list',
  'exceptions-and-disposables': 'shield',
  'io-and-system': 'terminal',
  'examples': 'flask',
  'api-reference': 'database',
  'trimming-and-aot': 'zap',
  'upgrading-from-1x': 'arrow-right',
};

const fallbackIcon = 'braces';

function CardBody({icon, title, description}) {
  return (
    <>
      <span className={styles.icon}>
        <Icon name={icon} size={18} />
      </span>
      <span className={styles.title}>
        {title}
        <Icon name="arrow-right" size={14} className={styles.arrow} />
      </span>
      {description && <span className={styles.description}>{description}</span>}
    </>
  );
}

function DocLinkCard({item}) {
  const doc = useDocById(item.docId ?? undefined);
  const description = item.description ?? doc?.description;
  return (
    <Link to={item.href} className={styles.card}>
      <CardBody icon={iconByDocId[item.docId] ?? fallbackIcon} title={item.label} description={description} />
    </Link>
  );
}

function CategoryCard({item}) {
  const href = item.href ?? item.items?.find((child) => child.href)?.href;
  if (!href) {
    return null;
  }
  const count = item.items?.length ?? 0;
  return (
    <Link to={href} className={styles.card}>
      <CardBody
        icon="layers"
        title={item.label}
        description={item.description ?? `${count} ${count === 1 ? 'page' : 'pages'}`}
      />
    </Link>
  );
}

function DocCardListForCurrentSidebarCategory({className}) {
  const items = useCurrentSidebarSiblings();
  return <DocCardList items={items} className={className} />;
}

/**
 * A grid of linked cards, one per sidebar item.
 */
export default function DocCardList(props) {
  const {items, className} = props;
  if (!items) {
    return <DocCardListForCurrentSidebarCategory {...props} />;
  }
  const filteredItems = filterDocCardListItems(items);
  return (
    <ul className={clsx(styles.grid, className)}>
      {filteredItems.map((item, index) => (
        <li key={index} className={styles.item}>
          {item.type === 'category' ? <CategoryCard item={item} /> : <DocLinkCard item={item} />}
        </li>
      ))}
    </ul>
  );
}
