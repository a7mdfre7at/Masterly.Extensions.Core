import React from 'react';
import clsx from 'clsx';
import Link from '@docusaurus/Link';
import Icon from '@site/src/components/home/Icon';
import styles from './LinkCards.module.css';

const columnClasses = {
  2: styles.columns2,
  3: styles.columns3,
};

/**
 * A responsive grid of linked cards for use inside MDX pages.
 * Usage: <LinkCards columns={2} items={[{icon: 'text', title: 'Strings', text: 'One line.', to: '/docs/strings'}]} />
 * items: [{title, text, to, icon?, eyebrow?}]; columns: 2 or 3 (default 3), collapsing to one column on phones.
 */
export default function LinkCards({items = [], columns = 3}) {
  return (
    <ul className={clsx(styles.grid, columnClasses[columns] ?? styles.columns3)}>
      {items.map((item) => (
        <li key={item.to + item.title} className={styles.item}>
          <Link to={item.to} className={styles.card}>
            {item.icon && (
              <span className={styles.icon}>
                <Icon name={item.icon} size={18} />
              </span>
            )}
            {item.eyebrow && <span className={styles.eyebrow}>{item.eyebrow}</span>}
            <span className={styles.title}>
              {item.title}
              <Icon name="arrow-right" size={14} className={styles.arrow} />
            </span>
            {item.text && <span className={styles.text}>{item.text}</span>}
          </Link>
        </li>
      ))}
    </ul>
  );
}
