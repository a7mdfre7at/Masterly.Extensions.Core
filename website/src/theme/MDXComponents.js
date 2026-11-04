import React from 'react';
import MDXComponents from '@theme-original/MDXComponents';

/**
 * Markdown tables render inside a rounded, scrollable wrapper. The wrapper scrolls a wide table sideways, so the
 * table itself can stay `display: table; width: 100%` and its header shading and row dividers reach the border.
 */
function Table(props) {
  return (
    <div className="mec-table-wrap">
      <table {...props} />
    </div>
  );
}

export default {
  ...MDXComponents,
  table: Table,
};
