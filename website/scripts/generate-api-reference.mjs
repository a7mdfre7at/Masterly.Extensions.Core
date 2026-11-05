#!/usr/bin/env node
// Generates website/docs/api-reference.md: one section per public type of Masterly.Extensions.Core, one table row
// per public member, with its C# signature, its XML <summary> and a link to the guide page that documents it.
//
// Inputs:
//   1. The XML documentation file the compiler writes next to the assembly. Produce it with
//        dotnet build src/Masterly.Extensions.Core -c Release -f net10.0
//      which writes src/Masterly.Extensions.Core/bin/Release/net10.0/Masterly.Extensions.Core.xml (the default).
//   2. src/Masterly.Extensions.Core/PublicAPI.Shipped.txt and PublicAPI.Unshipped.txt, the public API baseline.
//      They list the members to document, with parameter names, nullability and default values.
//   3. website/docs/*.md(x), searched for the guide page of each member.
//
// Usage (from the repository root):
//   node website/scripts/generate-api-reference.mjs [path/to/Masterly.Extensions.Core.xml] [--out <file>] [--verbose]
//
// Plain Node 20+, no dependencies.

import fs from 'node:fs';
import path from 'node:path';
import {fileURLToPath} from 'node:url';

const scriptDirectory = path.dirname(fileURLToPath(import.meta.url));
const websiteDirectory = path.resolve(scriptDirectory, '..');
const repositoryDirectory = path.resolve(websiteDirectory, '..');
const docsDirectory = path.join(websiteDirectory, 'docs');
const libraryDirectory = path.join(repositoryDirectory, 'src', 'Masterly.Extensions.Core');

const OUTPUT_DOC_ID = 'api-reference';

// Pages that mention many members in passing. They are searched last, so a member links to the topic page that
// explains it rather than to the tour, the conventions or the upgrade guide.
const OVERVIEW_PAGES = new Set([
  'overview',
  'installation',
  'quick-start',
  'conventions',
  'examples',
  'trimming-and-aot',
  'upgrading-from-1x',
  OUTPUT_DOC_ID,
]);

// Namespaces stripped from type names in signatures (the library's own namespaces are added at run time).
const KNOWN_NAMESPACES = [
  'System',
  'System.Buffers',
  'System.Collections',
  'System.Collections.Concurrent',
  'System.Collections.Generic',
  'System.Collections.Immutable',
  'System.Collections.ObjectModel',
  'System.Collections.Specialized',
  'System.ComponentModel',
  'System.Diagnostics',
  'System.Diagnostics.CodeAnalysis',
  'System.Globalization',
  'System.IO',
  'System.Linq',
  'System.Linq.Expressions',
  'System.Net',
  'System.Net.Http',
  'System.Numerics',
  'System.Reflection',
  'System.Runtime.CompilerServices',
  'System.Security.Cryptography',
  'System.Text',
  'System.Text.Json',
  'System.Text.Json.Nodes',
  'System.Text.Json.Serialization',
  'System.Text.RegularExpressions',
  'System.Threading',
  'System.Threading.Channels',
  'System.Threading.Tasks',
];

// Value types that PublicAPI files write as `T?` and XML documentation ids write as System.Nullable{T}.
const KNOWN_VALUE_TYPES = [
  'System.TimeSpan',
  'System.DateTime',
  'System.DateTimeOffset',
  'System.DateOnly',
  'System.TimeOnly',
  'System.Guid',
  'System.Range',
  'System.Index',
  'System.Half',
  'System.Int128',
  'System.UInt128',
  'System.DayOfWeek',
  'System.StringComparison',
  'System.Threading.CancellationToken',
  'System.Threading.Tasks.ValueTask',
  'System.Collections.Generic.KeyValuePair',
  'System.ValueTuple',
  'System.Collections.Generic.EnumerationProgress',
  'System.RangeExtensions.RangeEnumerator',
];

const KEYWORD_TYPES = {
  bool: 'System.Boolean',
  byte: 'System.Byte',
  sbyte: 'System.SByte',
  char: 'System.Char',
  decimal: 'System.Decimal',
  double: 'System.Double',
  float: 'System.Single',
  int: 'System.Int32',
  uint: 'System.UInt32',
  long: 'System.Int64',
  ulong: 'System.UInt64',
  short: 'System.Int16',
  ushort: 'System.UInt16',
  nint: 'System.IntPtr',
  nuint: 'System.UIntPtr',
  object: 'System.Object',
  string: 'System.String',
  void: 'System.Void',
};
const KEYWORD_BY_CLR_NAME = Object.fromEntries(Object.entries(KEYWORD_TYPES).map(([keyword, clr]) => [clr, keyword]));
const VALUE_KEYWORDS = new Set(
  Object.keys(KEYWORD_TYPES).filter((keyword) => !['object', 'string', 'void'].includes(keyword)),
);

const OPERATOR_METHOD_NAMES = {
  '+': 'op_Addition',
  '-': 'op_Subtraction',
  '*': 'op_Multiply',
  '/': 'op_Division',
  '%': 'op_Modulus',
  '==': 'op_Equality',
  '!=': 'op_Inequality',
  '<': 'op_LessThan',
  '>': 'op_GreaterThan',
  '<=': 'op_LessThanOrEqual',
  '>=': 'op_GreaterThanOrEqual',
  '&': 'op_BitwiseAnd',
  '|': 'op_BitwiseOr',
  '^': 'op_ExclusiveOr',
  '<<': 'op_LeftShift',
  '>>': 'op_RightShift',
  '!': 'op_LogicalNot',
  '~': 'op_OnesComplement',
  '++': 'op_Increment',
  '--': 'op_Decrement',
  true: 'op_True',
  false: 'op_False',
  implicit: 'op_Implicit',
  explicit: 'op_Explicit',
};
const UNARY_OPERATOR_METHOD_NAMES = {'-': 'op_UnaryNegation', '+': 'op_UnaryPlus'};
const OPERATOR_SYMBOL_BY_METHOD = Object.fromEntries(
  [...Object.entries(OPERATOR_METHOD_NAMES), ...Object.entries(UNARY_OPERATOR_METHOD_NAMES)].map(([symbol, name]) => [
    name,
    symbol,
  ]),
);

// Summaries for members whose documentation is a bare <inheritdoc/> of a BCL contract.
const INHERITED_SUMMARIES = {
  Equals: 'Indicates whether this instance and another value are equal.',
  GetHashCode: 'Returns the hash code for this instance.',
  ToString: 'Returns a string that represents this instance.',
  Compare: 'Compares two values and returns whether the first is less than, equal to, or greater than the second.',
  Current: 'Gets the element at the current position of the enumerator.',
  MoveNext: 'Advances the enumerator to the next element.',
  Dispose: 'Releases the resources used by this instance.',
};

// ---------------------------------------------------------------------------------------------------------------
// Command line
// ---------------------------------------------------------------------------------------------------------------

function parseArguments(argv) {
  const options = {
    xmlPath: path.join(libraryDirectory, 'bin', 'Release', 'net10.0', 'Masterly.Extensions.Core.xml'),
    outPath: path.join(docsDirectory, `${OUTPUT_DOC_ID}.md`),
    verbose: false,
  };
  for (let index = 0; index < argv.length; index++) {
    const argument = argv[index];
    if (argument === '--out') {
      options.outPath = path.resolve(argv[++index]);
    } else if (argument === '--verbose') {
      options.verbose = true;
    } else if (argument === '--help' || argument === '-h') {
      console.log('Usage: node website/scripts/generate-api-reference.mjs [xml-doc-file] [--out <file>] [--verbose]');
      process.exit(0);
    } else if (argument.startsWith('--')) {
      throw new Error(`Unknown option ${argument}.`);
    } else {
      options.xmlPath = path.resolve(argument);
    }
  }
  return options;
}

// ---------------------------------------------------------------------------------------------------------------
// Small parsing helpers
// ---------------------------------------------------------------------------------------------------------------

const OPENERS = {'<': '>', '(': ')', '[': ']', '{': '}'};
const CLOSERS = new Set(Object.values(OPENERS));

/** Splits text on a separator that is outside brackets and quotes. */
function splitTopLevel(text, separator) {
  const parts = [];
  let depth = 0;
  let quote = null;
  let start = 0;
  for (let index = 0; index < text.length; index++) {
    const character = text[index];
    if (quote) {
      if (character === '\\') {
        index++;
      } else if (character === quote) {
        quote = null;
      }
      continue;
    }
    if (character === '"' || character === "'") {
      quote = character;
    } else if (depth === 0 && text.startsWith(separator, index)) {
      parts.push(text.slice(start, index));
      start = index + separator.length;
      index += separator.length - 1;
    } else if (character in OPENERS) {
      depth++;
    } else if (CLOSERS.has(character)) {
      depth--;
    }
  }
  parts.push(text.slice(start));
  return parts;
}

/** Returns the index just after the bracket that closes the one at `openIndex`. */
function skipBalanced(text, openIndex) {
  let depth = 0;
  let quote = null;
  for (let index = openIndex; index < text.length; index++) {
    const character = text[index];
    if (quote) {
      if (character === '\\') {
        index++;
      } else if (character === quote) {
        quote = null;
      }
      continue;
    }
    if (character === '"' || character === "'") {
      quote = character;
    } else if (character in OPENERS) {
      depth++;
    } else if (CLOSERS.has(character)) {
      depth--;
      if (depth === 0) {
        return index + 1;
      }
    }
  }
  throw new Error(`Unbalanced brackets in "${text}".`);
}

function decodeEntities(text) {
  return text
    .replace(/&lt;/g, '<')
    .replace(/&gt;/g, '>')
    .replace(/&quot;/g, '"')
    .replace(/&apos;/g, "'")
    .replace(/&#(\d+);/g, (_, code) => String.fromCodePoint(Number(code)))
    .replace(/&#x([0-9a-f]+);/gi, (_, code) => String.fromCodePoint(parseInt(code, 16)))
    .replace(/&amp;/g, '&');
}

function stripGenericArguments(name) {
  return name.replace(/<.*$/, '');
}

function splitTypeParameterList(text) {
  return text
    .split(',')
    .map((parameter) => parameter.trim().replace(/^(in|out)\s+/, ''))
    .filter(Boolean);
}

function genericParameterNames(name) {
  const open = name.lastIndexOf('<');
  return open < 0 ? [] : splitTypeParameterList(name.slice(open + 1, name.lastIndexOf('>')));
}

const IDENTIFIER = /[A-Za-z_][A-Za-z0-9_]*/g;

function identifiers(text) {
  return text.match(IDENTIFIER) ?? [];
}

// ---------------------------------------------------------------------------------------------------------------
// PublicAPI.*.txt
// ---------------------------------------------------------------------------------------------------------------

/**
 * @typedef {{modifiers: string[], type: string, name: string, defaultValue: string | null}} Parameter
 * @typedef {{fullName: string, namespace: string, displayName: string, simpleName: string,
 *   typeParameters: string[], members: ApiMember[]}} ApiType
 * @typedef {{
 *   kind: 'method' | 'constructor' | 'operator' | 'property' | 'field' | 'enum-member',
 *   modifiers: string[], owner: ApiType, extension: {typeParameters: string[], receiver: string} | null,
 *   name: string, typeParameters: string[], parameters: Parameter[], returnType: string,
 *   accessors: string[], value: string | null, line: string
 * }} ApiMember
 */

function readPublicApi() {
  const lines = [];
  for (const file of ['PublicAPI.Shipped.txt', 'PublicAPI.Unshipped.txt']) {
    const filePath = path.join(libraryDirectory, file);
    if (!fs.existsSync(filePath)) {
      continue;
    }
    for (const rawLine of fs.readFileSync(filePath, 'utf8').split(/\r?\n/)) {
      const line = rawLine.trim();
      if (line && !line.startsWith('#') && !line.startsWith('*REMOVED*')) {
        lines.push(line);
      }
    }
  }
  return lines;
}

function isTypeDeclaration(line) {
  return !line.includes('->') && !/\.extension[<(]/.test(line) && !/ = /.test(line);
}

/** @returns {Map<string, ApiType>} */
function parsePublicApi(lines) {
  const types = new Map();
  for (const line of lines.filter(isTypeDeclaration)) {
    const fullName = line.replace(/^(?:(?:static|abstract|sealed|readonly|ref|partial)\s+)+/, '');
    types.set(fullName, {
      fullName,
      namespace: '',
      displayName: '',
      simpleName: stripGenericArguments(fullName.replace(/<[^>]*>/g, '').split('.').pop() ?? fullName),
      typeParameters: genericParameterNames(fullName),
      members: [],
    });
  }

  // A type is nested when a prefix of its name is another type: System.RangeExtensions.RangeEnumerator.
  const typeNamesWithoutGenerics = new Set([...types.keys()].map((name) => name.replace(/<[^>]*>/g, '')));
  for (const type of types.values()) {
    const segments = type.fullName.replace(/<[^>]*>/g, '').split('.');
    let namespaceLength = segments.length - 1;
    for (let length = 1; length < segments.length; length++) {
      if (typeNamesWithoutGenerics.has(segments.slice(0, length).join('.'))) {
        namespaceLength = length - 1;
        break;
      }
    }
    type.namespace = segments.slice(0, namespaceLength).join('.');
    type.displayName = type.fullName.slice(type.namespace.length + 1);
  }

  const typesByLength = [...types.values()].sort((left, right) => right.fullName.length - left.fullName.length);
  for (const line of lines) {
    if (isTypeDeclaration(line)) {
      continue;
    }
    const member = parseMemberLine(line, typesByLength);
    if (member) {
      member.owner.members.push(member);
    }
  }

  // A property's get and set accessors are separate lines; merge them into one member.
  for (const type of types.values()) {
    const merged = [];
    const properties = new Map();
    for (const member of type.members) {
      if (member.kind !== 'property') {
        merged.push(member);
        continue;
      }
      const key = [
        member.extension?.receiver ?? '',
        member.modifiers.includes('static'),
        member.name,
        member.parameters.map((parameter) => parameter.type).join(','),
      ].join('|');
      const existing = properties.get(key);
      if (existing) {
        existing.accessors.push(...member.accessors);
        if (member.accessors.includes('get')) {
          existing.returnType = member.returnType;
        }
      } else {
        properties.set(key, member);
        merged.push(member);
      }
    }
    type.members = merged;
  }
  return types;
}

/** @returns {ApiMember | null} */
function parseMemberLine(line, typesByLength) {
  let rest = line;
  const modifiers = [];
  for (;;) {
    const match = /^(static|override|virtual|abstract|sealed|const|readonly|new|extern|required)\s+/.exec(rest);
    if (!match) {
      break;
    }
    modifiers.push(match[1]);
    rest = rest.slice(match[0].length);
  }

  const owner = typesByLength.find((type) => rest.startsWith(`${type.fullName}.`));
  if (!owner) {
    return null;
  }
  rest = rest.slice(owner.fullName.length + 1);

  let extension = null;
  if (/^extension[<(]/.test(rest)) {
    let index = 'extension'.length;
    let typeParameters = [];
    if (rest[index] === '<') {
      const end = skipBalanced(rest, index);
      typeParameters = splitTypeParameterList(rest.slice(index + 1, end - 1));
      index = end;
    }
    const end = skipBalanced(rest, index);
    extension = {typeParameters, receiver: rest.slice(index + 1, end - 1)};
    rest = rest.slice(end);
    if (!rest.startsWith('.')) {
      return null; // the extension block declaration itself
    }
    rest = rest.slice(1);
  }

  const arrowParts = splitTopLevel(rest, ' -> ');
  const returnType = arrowParts.length > 1 ? arrowParts.pop().trim() : '';
  let left = arrowParts.join(' -> ').trim();

  let value = null;
  const valueParts = splitTopLevel(left, ' = ');
  if (valueParts.length > 1) {
    left = valueParts.shift().trim();
    value = valueParts.join(' = ').trim();
  }

  let kind = null;
  let name;
  let typeParameters = [];
  let parameters = [];
  let accessors = [];
  let index = 0;

  const operatorMatch = /^operator\s*(\S+?)(?=\()/.exec(left);
  if (operatorMatch) {
    kind = 'operator';
    name = operatorMatch[1];
    index = operatorMatch[0].length;
  } else {
    const nameMatch = /^[A-Za-z_][A-Za-z0-9_]*/.exec(left);
    if (!nameMatch) {
      throw new Error(`Cannot parse the member name in "${line}".`);
    }
    name = nameMatch[0];
    index = name.length;
    if (left[index] === '<') {
      const end = skipBalanced(left, index);
      typeParameters = splitTypeParameterList(left.slice(index + 1, end - 1));
      index = end;
    }
  }

  let hasParameterList = false;
  if (left[index] === '(' || left[index] === '[') {
    const end = skipBalanced(left, index);
    parameters = parseParameters(left.slice(index + 1, end - 1));
    hasParameterList = left[index] === '(';
    index = end;
  }

  const accessorMatch = /^\.(get|set|init)$/.exec(left.slice(index));
  if (accessorMatch) {
    accessors = [accessorMatch[1]];
  }

  if (kind === null) {
    if (accessors.length > 0) {
      kind = 'property';
    } else if (hasParameterList) {
      kind = name === owner.simpleName && !extension ? 'constructor' : 'method';
    } else if (value !== null && !modifiers.includes('const')) {
      kind = 'enum-member';
    } else {
      kind = 'field';
    }
  }

  return {kind, modifiers, owner, extension, name, typeParameters, parameters, returnType, accessors, value, line};
}

/** @returns {Parameter[]} */
function parseParameters(text) {
  if (!text.trim()) {
    return [];
  }
  return splitTopLevel(text, ',').map((rawParameter) => {
    const parts = splitTopLevel(rawParameter.trim(), ' = ');
    const declaration = parts.shift().trim();
    const defaultValue = parts.length > 0 ? parts.join(' = ').trim() : null;
    const tokens = splitTopLevel(declaration, ' ').filter(Boolean);
    const modifiers = [];
    while (tokens.length > 2 && ['this', 'ref', 'out', 'in', 'params', 'scoped', 'readonly'].includes(tokens[0])) {
      modifiers.push(tokens.shift());
    }
    const name = tokens.length > 1 ? tokens.pop() : '';
    return {modifiers, type: tokens.join(' '), name, defaultValue};
  });
}

// ---------------------------------------------------------------------------------------------------------------
// Readable C# signatures
// ---------------------------------------------------------------------------------------------------------------

/** Removes `!` annotations and namespace prefixes: System.Collections.Generic.IEnumerable<T>! -> IEnumerable<T>. */
function createTypeNameSimplifier(namespaces) {
  const namespaceSet = new Set(namespaces);
  return function simplify(text) {
    return text
      .replace(/!/g, '')
      .replace(/default\([^()]*\)/g, 'default')
      .replace(/[A-Za-z_][A-Za-z0-9_]*(?:\.[A-Za-z_][A-Za-z0-9_]*)+/g, (chain) => {
        const segments = chain.split('.');
        for (let length = segments.length - 1; length > 0; length--) {
          if (namespaceSet.has(segments.slice(0, length).join('.'))) {
            return segments.slice(length).join('.');
          }
        }
        return chain;
      });
  };
}

function formatParameter(parameter, simplify) {
  const parts = [...parameter.modifiers, simplify(parameter.type)];
  if (parameter.name) {
    parts.push(parameter.name);
  }
  const text = parts.join(' ');
  return parameter.defaultValue === null ? text : `${text} = ${simplify(parameter.defaultValue)}`;
}

/** @param {ApiMember} member */
function formatSignature(member, simplify) {
  const parameterList = member.parameters.map((parameter) => formatParameter(parameter, simplify)).join(', ');
  const typeParameterList = member.typeParameters.length > 0 ? `<${member.typeParameters.join(', ')}>` : '';
  const returnType = simplify(member.returnType || 'void');
  const isExtensionMethod = member.parameters[0]?.modifiers.includes('this') ?? false;
  // Classic extension methods are always static; saying so only adds noise.
  const modifiers = member.modifiers.filter((modifier) => modifier !== 'static' || !isExtensionMethod);
  const prefix = modifiers.length > 0 ? `${modifiers.join(' ')} ` : '';

  let signature;
  switch (member.kind) {
    case 'constructor':
      signature = `${member.name}(${parameterList})`;
      break;
    case 'operator':
      signature = `static ${returnType} operator ${member.name}(${parameterList})`;
      break;
    case 'property': {
      const accessorList = ['get', 'set', 'init'].filter((accessor) => member.accessors.includes(accessor));
      const name = member.name === 'this' ? `this[${parameterList}]` : member.name;
      signature = `${prefix}${returnType} ${name} { ${accessorList.map((accessor) => `${accessor};`).join(' ')} }`;
      break;
    }
    case 'field':
      signature = `${prefix}${returnType} ${member.name}${member.value === null ? '' : ` = ${simplify(member.value)}`}`;
      break;
    case 'enum-member':
      signature = `${member.name} = ${member.value}`;
      break;
    default:
      signature = `${prefix}${returnType} ${member.name}${typeParameterList}(${parameterList})`;
  }
  if (member.extension) {
    const typeParameters =
      member.extension.typeParameters.length > 0 ? `<${member.extension.typeParameters.join(', ')}>` : '';
    signature = `extension${typeParameters}(${simplify(member.extension.receiver)}) ${signature}`;
  }
  return signature;
}

// ---------------------------------------------------------------------------------------------------------------
// XML documentation ids
// ---------------------------------------------------------------------------------------------------------------

/** Converts a PublicAPI type to its form in XML documentation ids: IEnumerable<T>! -> IEnumerable{``0}. */
function toDocumentationType(type, methodTypeParameters, classTypeParameters, valueTypes) {
  const convert = (inner) => toDocumentationType(inner, methodTypeParameters, classTypeParameters, valueTypes);
  const text = type.replace(/!/g, '').trim();
  if (/\[\]\??$/.test(text)) {
    return `${convert(text.replace(/\?$/, '').slice(0, -2))}[]`;
  }
  if (text.endsWith('?')) {
    const inner = text.slice(0, -1);
    const isValueType =
      VALUE_KEYWORDS.has(inner) || inner.startsWith('(') || valueTypes.has(stripGenericArguments(inner));
    return isValueType ? `System.Nullable{${convert(inner)}}` : convert(inner);
  }
  if (text.startsWith('(')) {
    const elements = splitTopLevel(text.slice(1, -1), ',').map((element) => {
      const tokens = splitTopLevel(element.trim(), ' ').filter(Boolean);
      return convert(tokens.length > 1 ? tokens.slice(0, -1).join(' ') : tokens[0]);
    });
    return `System.ValueTuple{${elements.join(',')}}`;
  }
  if (text in KEYWORD_TYPES) {
    return KEYWORD_TYPES[text];
  }
  const methodIndex = methodTypeParameters.indexOf(text);
  if (methodIndex >= 0) {
    return `\`\`${methodIndex}`;
  }
  const classIndex = classTypeParameters.indexOf(text);
  if (classIndex >= 0) {
    return `\`${classIndex}`;
  }
  const open = text.indexOf('<');
  if (open >= 0) {
    const typeArguments = splitTopLevel(text.slice(open + 1, text.lastIndexOf('>')), ',').map(convert);
    return `${text.slice(0, open)}{${typeArguments.join(',')}}`;
  }
  return text;
}

/** Page<T> -> Page`1 */
function documentationTypeName(fullName) {
  return fullName.replace(/<([^>]*)>/g, (_, list) => `\`${list.split(',').length}`);
}

function documentationParameters(member, classTypeParameters, valueTypes) {
  if (member.parameters.length === 0) {
    return '';
  }
  const list = member.parameters.map((parameter) => {
    const type = toDocumentationType(parameter.type, member.typeParameters, classTypeParameters, valueTypes);
    const byReference = parameter.modifiers.some((modifier) => ['ref', 'out', 'in'].includes(modifier));
    return byReference ? `${type}@` : type;
  });
  return `(${list.join(',')})`;
}

function documentationMemberName(member) {
  if (member.kind === 'constructor') {
    return '#ctor';
  }
  if (member.kind === 'operator') {
    if (member.parameters.length === 1 && member.name in UNARY_OPERATOR_METHOD_NAMES) {
      return UNARY_OPERATOR_METHOD_NAMES[member.name];
    }
    return OPERATOR_METHOD_NAMES[member.name] ?? `op_${member.name}`;
  }
  if (member.kind === 'property' && member.name === 'this') {
    return 'Item';
  }
  return member.name;
}

function documentationPrefix(member) {
  if (member.kind === 'property') {
    return 'P';
  }
  return member.kind === 'field' || member.kind === 'enum-member' ? 'F' : 'M';
}

function lenientId(id) {
  let previous;
  let text = id;
  do {
    previous = text;
    text = text.replace(/System\.Nullable\{([^{}]*)\}/g, '$1');
  } while (text !== previous);
  return text;
}

/** Finds the XML documentation id of a PublicAPI member, or null. */
function findDocumentationId(member, documentation, valueTypes) {
  const owner = documentationTypeName(member.owner.fullName);
  const prefix = documentationPrefix(member);
  const name = documentationMemberName(member);
  const arity = member.typeParameters.length > 0 && prefix === 'M' ? `\`\`${member.typeParameters.length}` : '';

  if (member.extension) {
    // C# 14 extension members are documented on a compiler-named grouping type: StringExtensions.<G>$1A2B....IsBlank
    const parameters = documentationParameters(member, member.extension.typeParameters, valueTypes);
    const start = `${prefix}:${owner}.<G>$`;
    const suffix = `.${name}${arity}${parameters}`;
    const matches = documentation.idList.filter(
      (id) => id.startsWith(start) && (id.endsWith(suffix) || lenientId(id).endsWith(lenientId(suffix))),
    );
    if (matches.length > 0) {
      return matches[0];
    }
  }

  const id = `${prefix}:${owner}.${name}${arity}${documentationParameters(member, member.owner.typeParameters, valueTypes)}`;
  if (documentation.entries.has(id)) {
    return id;
  }
  const lenient = documentation.lenient.get(lenientId(id));
  return lenient && lenient.length === 1 ? lenient[0] : null;
}

// ---------------------------------------------------------------------------------------------------------------
// XML documentation text
// ---------------------------------------------------------------------------------------------------------------

function readDocumentation(xmlPath) {
  const xml = fs.readFileSync(xmlPath, 'utf8');
  const entries = new Map();
  for (const match of xml.matchAll(/<member name="([^"]+)"\s*(?:\/>|>([\s\S]*?)<\/member>)/g)) {
    entries.set(decodeEntities(match[1]), match[2] ?? '');
  }
  const lenient = new Map();
  for (const id of entries.keys()) {
    const key = lenientId(id);
    lenient.set(key, [...(lenient.get(key) ?? []), id]);
  }
  return {entries, idList: [...entries.keys()], lenient};
}

/** Returns the raw XML of a member's <summary>, following <inheritdoc cref="..."/>. */
function findSummaryXml(id, documentation, depth = 0) {
  const body = documentation.entries.get(id);
  if (body === undefined || depth > 5) {
    return null;
  }
  const summary = /<summary>([\s\S]*?)<\/summary>/.exec(body);
  if (summary) {
    return summary[1];
  }
  const inherit = /<inheritdoc\s+cref="([^"]+)"\s*\/>/.exec(body);
  return inherit ? findSummaryXml(decodeEntities(inherit[1]), documentation, depth + 1) : null;
}

function genericDisplay(segment) {
  return segment.replace(/`(\d+)$/, (_, countText) => {
    const count = Number(countText);
    if (count === 1) {
      return '<T>';
    }
    if (count === 2 && /Dictionary|KeyValuePair/.test(segment)) {
      return '<TKey, TValue>';
    }
    return `<${Array.from({length: count}, (_, position) => `T${position + 1}`).join(', ')}>`;
  });
}

/** A readable name for a cref: T:System.Collections.Generic.ICollection`1 -> ICollection<T>. */
function crefDisplayName(cref) {
  const kind = cref[1] === ':' ? cref[0] : '';
  let text = kind ? cref.slice(2) : cref;
  const parameterStart = text.indexOf('(');
  if (parameterStart >= 0) {
    text = text.slice(0, parameterStart);
  }
  const segments = text.split('.').filter((segment) => !segment.startsWith('<G>$') && !segment.startsWith('<M>$'));

  if (kind === 'T' || kind === 'N' || kind === '') {
    const fullName = segments.join('.');
    return KEYWORD_BY_CLR_NAME[fullName] ?? genericDisplay(segments[segments.length - 1]);
  }
  let member = segments[segments.length - 1].replace(/``\d+$/, '');
  const ownerSegment = segments[segments.length - 2] ?? '';
  const owner = genericDisplay(ownerSegment);
  if (member === '#ctor') {
    return `new ${owner}`;
  }
  if (member in OPERATOR_SYMBOL_BY_METHOD) {
    member = `operator ${OPERATOR_SYMBOL_BY_METHOD[member]}`;
  }
  return /Extensions$/.test(ownerSegment) || !owner ? member : `${owner}.${member}`;
}

/** Escapes plain text so CommonMark/GFM renders it literally, including inside a table cell. */
function escapeText(text) {
  return text
    .replace(/\\/g, '\\\\')
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/\|/g, '\\|')
    .replace(/([`*_[\]])/g, '\\$1');
}

/** A code span. Inside a table cell, pipes are escaped; GFM removes the backslash before rendering the code. */
function codeSpan(text, inTable = true) {
  let content = text.replace(/\s+/g, ' ').trim();
  if (inTable) {
    content = content.replace(/\|/g, '\\|');
  }
  const longestRun = Math.max(0, ...[...content.matchAll(/`+/g)].map((match) => match[0].length));
  const fence = '`'.repeat(longestRun + 1);
  const padding = longestRun > 0 ? ' ' : '';
  return `${fence}${padding}${content}${padding}${fence}`;
}

const CODE_START = '\u0001';
const CODE_END = '\u0002';
const STRONG = '\u0003';
const EMPHASIS = '\u0004';

/** Converts documentation XML to one line of Markdown that is safe in a table cell. */
function xmlToMarkdown(xml) {
  const code = (text) => `${CODE_START}${text}${CODE_END}`;
  const marked = xml
    // A <code> block is a multi-line example; it does not fit in a table cell, and the guide shows it anyway.
    .replace(/:\s*<code>[\s\S]*?<\/code>\s*/g, '. ')
    .replace(/\s*<code>[\s\S]*?<\/code>\s*/g, ' ')
    .replace(/<see\s+cref="([^"]+)"\s*\/>/g, (_, cref) => code(crefDisplayName(decodeEntities(cref))))
    .replace(/<see\s+cref="[^"]+"\s*>([\s\S]*?)<\/see>/g, (_, text) => code(text))
    .replace(/<seealso\s+cref="([^"]+)"\s*\/>/g, (_, cref) => code(crefDisplayName(decodeEntities(cref))))
    .replace(/<see\s+langword="([^"]+)"\s*\/>/g, (_, word) => code(word))
    .replace(/<see\s+href="([^"]+)"\s*\/>/g, (_, href) => href)
    .replace(/<see\s+href="[^"]+"\s*>([\s\S]*?)<\/see>/g, (_, text) => text)
    .replace(/<(?:paramref|typeparamref)\s+name="([^"]+)"\s*\/>/g, (_, name) => code(name))
    .replace(/<c>([\s\S]*?)<\/c>/g, (_, text) => code(text))
    .replace(/<\/?(?:b|strong)>/g, STRONG)
    .replace(/<\/?(?:em|i)>/g, EMPHASIS)
    .replace(/<\/?para\s*\/?>|<br\s*\/?>/g, ' ')
    .replace(/<[^>]+>/g, ' ');

  const pieces = [];
  for (const part of marked.split(CODE_START)) {
    const end = part.indexOf(CODE_END);
    if (end >= 0) {
      pieces.push({code: true, text: decodeEntities(part.slice(0, end))});
      pieces.push({code: false, text: part.slice(end + 1)});
    } else {
      pieces.push({code: false, text: part});
    }
  }
  return pieces
    .map((piece) =>
      piece.code
        ? codeSpan(piece.text)
        : escapeText(decodeEntities(piece.text).replace(/\s+/g, ' '))
            .replace(new RegExp(STRONG, 'g'), '**')
            .replace(new RegExp(EMPHASIS, 'g'), '*'),
    )
    .join('')
    .replace(/\s+/g, ' ')
    // Drop the space left before sentence punctuation by removed tags, but not in ".NET" or "{ ... }".
    .replace(/\s+([.,;:])(?=\s|$)/g, '$1')
    .trim();
}

// ---------------------------------------------------------------------------------------------------------------
// Guide pages
// ---------------------------------------------------------------------------------------------------------------

/**
 * @typedef {{page: GuidePage, href: string, codeSpans: string[], plainText: string, description: string,
 *   order: number}} GuideRow
 * @typedef {{level: number, text: string, anchor: string}} Heading
 * @typedef {{content: string, anchor: string | null}} CodeBlock
 * @typedef {{id: string, file: string, label: string, titleWords: Set<string>, descriptionWords: Set<string>,
 *   rows: GuideRow[], headings: Heading[],
 *   codeBlocks: CodeBlock[]}} GuidePage
 */

/** Doc ids in the order sidebars.js lists them (read as text, so the site's ES module is not imported). */
function readSidebarOrder() {
  const sidebarsPath = path.join(websiteDirectory, 'sidebars.js');
  if (!fs.existsSync(sidebarsPath)) {
    return [];
  }
  const text = fs.readFileSync(sidebarsPath, 'utf8').replace(/^\s*\/\/.*$/gm, '').replace(/\/\*[\s\S]*?\*\//g, '');
  return [...text.matchAll(/['"`]([A-Za-z0-9_/-]+)['"`]/g)].map((match) => match[1]);
}

function parseFrontMatter(text) {
  const match = /^---\r?\n([\s\S]*?)\r?\n---\r?\n?/.exec(text);
  const fields = {};
  if (!match) {
    return {fields, body: text};
  }
  for (const line of match[1].split(/\r?\n/)) {
    const field = /^([A-Za-z_]+):\s*(.*)$/.exec(line);
    if (field) {
      fields[field[1]] = field[2].trim().replace(/^(["'])(.*)\1$/, '$2');
    }
  }
  return {fields, body: text.slice(match[0].length)};
}

/** The id Docusaurus gives a heading: an explicit {#id}, or the github-slugger slug of its text. */
function createSlugger() {
  const seen = new Map();
  return function slug(headingText) {
    const explicit = /\s*\{#([^}]+)\}\s*$/.exec(headingText);
    if (explicit) {
      return explicit[1];
    }
    const plain = headingText
      .replace(/\[([^\]]*)\]\([^)]*\)/g, '$1')
      .replace(/`([^`]*)`/g, '$1')
      .replace(/\*\*|__/g, '')
      .trim();
    const base = plain
      .toLowerCase()
      .replace(/[^\p{L}\p{N}\p{M}\s_-]/gu, '')
      .replace(/ /g, '-');
    const count = seen.get(base) ?? 0;
    seen.set(base, count + 1);
    return count === 0 ? base : `${base}-${count}`;
  };
}

function splitTableRow(line) {
  const cells = [];
  let current = '';
  let inCode = false;
  const content = line.trim().replace(/^\|/, '').replace(/\|$/, '');
  for (let index = 0; index < content.length; index++) {
    const character = content[index];
    if (character === '\\' && content[index + 1] === '|') {
      current += '|';
      index++;
    } else if (character === '`') {
      inCode = !inCode;
      current += character;
    } else if (character === '|' && !inCode) {
      cells.push(current.trim());
      current = '';
    } else {
      current += character;
    }
  }
  cells.push(current.trim());
  return cells;
}

/** @returns {GuidePage} */
function readGuidePage(file) {
  const text = fs.readFileSync(path.join(docsDirectory, file), 'utf8');
  const {fields, body} = parseFrontMatter(text);
  const id = fields.id || file.replace(/\.mdx?$/, '');
  const titleWords = new Set(identifiers(`${fields.title ?? ''} ${fields.sidebar_label ?? ''}`).map(canonicalWord));
  const descriptionWords = new Set(identifiers(fields.description ?? '').map(canonicalWord));
  const label = fields.sidebar_label || fields.title || id;
  const page = {id, file, label, titleWords, descriptionWords, rows: [], headings: [], codeBlocks: []};

  const slug = createSlugger();
  let fence = null;
  let codeLines = [];
  let inAtAGlance = false;
  let currentAnchor = null;
  for (const line of body.split(/\r?\n/)) {
    if (fence) {
      if (line.trim().startsWith(fence)) {
        page.codeBlocks.push({content: codeLines.join('\n'), anchor: currentAnchor});
        fence = null;
      } else {
        codeLines.push(line);
      }
      continue;
    }
    const fenceMatch = /^\s*(```+|~~~+)/.exec(line);
    if (fenceMatch) {
      fence = fenceMatch[1];
      codeLines = [];
      continue;
    }
    const heading = /^(#{1,6})\s+(.*?)\s*$/.exec(line);
    if (heading) {
      const anchor = slug(heading[2]);
      page.headings.push({level: heading[1].length, text: heading[2].replace(/\s*\{#[^}]+\}\s*$/, ''), anchor});
      currentAnchor = anchor;
      inAtAGlance = heading[1].length === 2 && /^At a glance\b/i.test(heading[2]);
      continue;
    }
    if (inAtAGlance && line.trim().startsWith('|')) {
      const [firstCell, description = ''] = splitTableRow(line);
      if (/^:?-+:?$/.test(firstCell) || /^(Method|Member|Topic|Type)s?$/i.test(firstCell)) {
        continue;
      }
      const link = /^\[([\s\S]*)\]\(([^)\s]+)\)$/.exec(firstCell);
      const label = link ? link[1] : firstCell;
      const codeSpans = [...label.matchAll(/`([^`]+)`/g)].map((match) => match[1]);
      const plainText = label.replace(/`[^`]+`/g, ' ');
      page.rows.push({page, href: link ? link[2] : '', codeSpans, plainText, description, order: page.rows.length});
    }
  }
  return page;
}

/** Guide pages in sidebar order, with the overview pages last. */
function readGuidePages() {
  const files = fs
    .readdirSync(docsDirectory)
    .filter((file) => /\.mdx?$/.test(file) && file.replace(/\.mdx?$/, '') !== OUTPUT_DOC_ID);
  const pages = files.map(readGuidePage);
  const sidebarOrder = readSidebarOrder();
  const rank = (page) => {
    const position = sidebarOrder.indexOf(page.id);
    return (OVERVIEW_PAGES.has(page.id) ? 10000 : 0) + (position >= 0 ? position : 5000);
  };
  return pages.sort((left, right) => rank(left) - rank(right) || left.file.localeCompare(right.file));
}

// Words that a guide uses for a type: "sequence" for IEnumerable<T>, "list" for IReadOnlyList<T>, ...
const NUMBER_WORDS = ['number', 'numeric'];
const WORD_SYNONYMS = {
  enumerable: ['sequence'],
  queryable: ['query', 'sequence'],
  datetime: ['date'],
  datetimeoffset: ['date'],
  timespan: ['duration'],
  int: NUMBER_WORDS,
  long: NUMBER_WORDS,
  double: NUMBER_WORDS,
  decimal: NUMBER_WORDS,
  float: NUMBER_WORDS,
};

/** Canonical form of a word: IReadOnlyDictionary -> dictionary, ICollection -> collection, tasks -> task. */
function canonicalWord(word) {
  let text = /^I[A-Z]/.test(word) ? word.slice(1) : word;
  text = text.replace(/^ReadOnly(?=[A-Z])/, '').toLowerCase();
  return text.length > 4 && text.endsWith('s') && !text.endsWith('ss') ? text.slice(0, -1) : text;
}

/**
 * Canonical words that say what a member works on: the receiver of an extension, otherwise the declaring type.
 * @param {ApiMember} member
 */
function memberContext(member) {
  const words = new Set();
  const add = (text) => {
    let outer = text.replace(/[A-Za-z_][A-Za-z0-9_]*\./g, '');
    while (/<[^<>]*>/.test(outer)) {
      outer = outer.replace(/<[^<>]*>/g, '');
    }
    for (const word of identifiers(outer)) {
      if (word.length > 2 && !['this', 'params', 'ref', 'out'].includes(word)) {
        const canonical = canonicalWord(word);
        words.add(canonical);
        (WORD_SYNONYMS[canonical] ?? []).forEach((synonym) => words.add(synonym));
      }
    }
  };
  if (member.extension) {
    add(member.extension.receiver);
  } else if (member.parameters[0]?.modifiers.includes('this')) {
    add(member.parameters[0].type);
  } else {
    add(member.owner.simpleName);
  }
  return words;
}

function contextMatches(word, context) {
  return word.length > 2 && context.has(canonicalWord(word));
}

/** The receiver of an extension: its parameter name and its type without namespaces or `!`. */
function receiverOf(member) {
  if (member.extension) {
    return {name: '', type: simplifyForMatching(member.extension.receiver)};
  }
  const first = member.parameters[0];
  return first?.modifiers.includes('this') ? {name: first.name, type: simplifyForMatching(first.type)} : null;
}

function simplifyForMatching(type) {
  return type.replace(/!/g, '').replace(/[A-Za-z_][A-Za-z0-9_]*\./g, '').replace(/\s+/g, '');
}

function guideName(member) {
  return member.kind === 'constructor' ? member.owner.simpleName : member.name;
}

/** Scores how well an At a glance row fits a member; null when the row does not list it. */
function scoreRow(row, member) {
  const name = guideName(member);
  const context = memberContext(member);
  const parameterWords = new Set();
  for (const parameter of member.parameters) {
    if (parameter.modifiers.includes('this')) {
      continue;
    }
    if (parameter.name) {
      parameterWords.add(parameter.name.toLowerCase());
    }
    for (const word of identifiers(parameter.type.replace(/[A-Za-z_][A-Za-z0-9_]*\./g, ''))) {
      parameterWords.add(word.toLowerCase());
    }
  }

  let best = null;
  for (const span of row.codeSpans) {
    let score = null;
    if (member.kind === 'operator') {
      if (span.includes(` ${member.name} `)) {
        score = identifiers(span).filter((word) => contextMatches(word, context)).length * 2;
      }
    } else if (name === 'GetAwaiter' && /^await\s/.test(span) && !/^await\s+foreach\b/.test(span)) {
      // `await timeSpan` lists the GetAwaiter extension on TimeSpan, `await (task1, task2, ...)` the tuple ones.
      const receiver = receiverOf(member);
      const operand = span.slice('await'.length).trim();
      if (operand.startsWith('(')) {
        score = receiver?.type.startsWith('(') ? 5 : -5;
      } else {
        score = 0;
        for (const word of identifiers(operand)) {
          const isReceiverName = receiver !== null && word.toLowerCase() === receiver.name.toLowerCase();
          score += isReceiverName || contextMatches(word, context) ? 3 : -1;
        }
      }
    } else {
      const heads = [];
      const firstWord = /^\s*([A-Za-z_][A-Za-z0-9_]*)/.exec(span);
      if (firstWord) {
        heads.push({name: firstWord[1], qualifier: null, end: firstWord[0].length});
      }
      for (const match of span.matchAll(/([A-Za-z_][A-Za-z0-9_]*)(?:<[^>]*>)?\.([A-Za-z_][A-Za-z0-9_]*)/g)) {
        heads.push({name: match[2], qualifier: match[1], end: match.index + match[0].length});
      }
      for (const head of heads.filter((candidate) => candidate.name === name)) {
        let headScore = 0;
        if (head.qualifier) {
          headScore += contextMatches(head.qualifier, context) ? 3 : -5;
        }
        const argumentList = /^\(([^)]*)\)/.exec(span.slice(head.end).replace(/^<[^>]*>/, ''));
        if (argumentList) {
          const words = identifiers(argumentList[1]).filter((word) => !['this', 'params', 'ref', 'out'].includes(word));
          for (const word of words) {
            headScore += parameterWords.has(word.toLowerCase()) ? 1 : -1;
          }
        }
        score = score === null ? headScore : Math.max(score, headScore);
      }
      // `foreach` over a `Range` lists GetEnumerator; `await foreach` over a `TimeSpan` lists GetAsyncEnumerator.
      const isForeach = name === 'GetEnumerator' && /^foreach\b/.test(span.trim());
      const isAwaitForeach = name === 'GetAsyncEnumerator' && /^await\s+foreach\b/.test(span.trim());
      if (score === null && (isForeach || isAwaitForeach)) {
        score = 0;
      }
    }
    if (score !== null) {
      best = best === null ? score : Math.max(best, score);
    }
  }
  if (best === null) {
    return null;
  }
  // Words beside the member name, such as "(IQueryable)", say which overload a row means.
  for (const word of identifiers(row.plainText)) {
    if (word.length >= 4 && contextMatches(word, context)) {
      best += 2;
    }
  }
  // A code span that spells out a type, such as (`IEnumerable<Task<T>>`), names the receiver of one overload.
  const receiver = receiverOf(member);
  for (const span of row.codeSpans.filter((candidate) => !identifiers(candidate).includes(name))) {
    if (receiver && /^[A-Za-z_][\w.]*(<.*>)?(\[\])?\??$/.test(span.trim())) {
      best += simplifyForMatching(span) === receiver.type ? 3 : -1;
    } else {
      best += identifiers(span).filter((word) => word.length >= 4 && contextMatches(word, context)).length;
    }
  }
  // The description names the receiver too: "true when the collection is null or has no items".
  if (identifiers(row.description).some((word) => contextMatches(word, context))) {
    best += 1;
  }
  // So does the page: its title ("Lists and collections") or its description ("... rounding for DateTime").
  if ([...context].some((word) => row.page.titleWords.has(word))) {
    best += 3;
  } else if ([...context].some((word) => row.page.descriptionWords.has(word))) {
    best += 1;
  }
  return best;
}

function resolveRowLink(row) {
  if (!row.href) {
    return `./${row.page.file}`;
  }
  if (row.href.startsWith('#')) {
    return `./${row.page.file}${row.href}`;
  }
  if (/^[a-z]+:/i.test(row.href) || row.href.startsWith('/')) {
    return row.href;
  }
  return `./${path.posix.normalize(row.href.replace(/^\.\//, ''))}`;
}

function pageLabelForLink(link, pages, fallbackPage) {
  const file = link.replace(/^\.\//, '').replace(/#.*$/, '');
  return pages.find((page) => page.file === file)?.label ?? fallbackPage.label;
}

/** Finds the guide section that documents a member, or null. */
function findGuide(member, pages, typeGuide) {
  const candidates = [];
  for (const [pageIndex, page] of pages.entries()) {
    for (const row of page.rows) {
      const score = scoreRow(row, member);
      if (score !== null) {
        candidates.push({row, score, pageIndex});
      }
    }
  }
  if (candidates.length > 0) {
    // The row that fits best wins: one that names the receiver (guid.IsEmpty, `ToPage` (IQueryable)) or the
    // parameters (GetOrDefault(key, defaultValue)). Between equal rows, the first page in sidebar order wins.
    // A row that names another type (guid.IsEmpty, for the IsEmpty of a sequence) scores below zero.
    // Overview pages (quick start, conventions, upgrade guide) only count when no topic page lists the member.
    const fitting = candidates.filter((candidate) => candidate.score >= 0);
    const onTopicPages = fitting.filter((candidate) => !OVERVIEW_PAGES.has(candidate.row.page.id));
    const pool = onTopicPages.length > 0 ? onTopicPages : fitting.length > 0 ? fitting : candidates;
    const chosen = [...pool].sort(
      (left, right) => right.score - left.score || left.pageIndex - right.pageIndex || left.row.order - right.row.order,
    )[0];
    const link = resolveRowLink(chosen.row);
    return {link, label: pageLabelForLink(link, pages, chosen.row.page), source: 'table', candidates};
  }
  // A member of Page<T> or PropertyChange is explained where its type is; a name like Items or ToString would
  // match unrelated headings and code.
  if (typeGuide) {
    return {...typeGuide, source: 'type', candidates: []};
  }
  if (member.kind === 'operator' || !/Extensions$/.test(member.owner.simpleName)) {
    return null;
  }

  const name = guideName(member);
  const word = new RegExp(`(^|[^A-Za-z0-9_])${name}([^A-Za-z0-9_]|$)`);
  for (const page of pages) {
    const heading = page.headings.find((candidate) => candidate.level > 1 && word.test(candidate.text));
    if (heading) {
      return {link: `./${page.file}#${heading.anchor}`, label: page.label, source: 'heading', candidates: []};
    }
  }
  const usage = new RegExp(`\\b${name}\\s*(<[^>]*>)?\\s*\\(|\\.${name}\\b`);
  for (const page of pages) {
    const block = page.codeBlocks.find((candidate) => usage.test(candidate.content));
    if (block) {
      const link = block.anchor ? `./${page.file}#${block.anchor}` : `./${page.file}`;
      return {link, label: page.label, source: 'code', candidates: []};
    }
  }
  return null;
}

/** The guide page of a type that is not an extension class (Page<T>, CollectionDiff<T>, ...). */
function findTypeGuide(type, pages) {
  if (/Extensions$/.test(type.simpleName)) {
    return null;
  }
  for (const page of pages) {
    for (const row of page.rows) {
      if (row.codeSpans.some((span) => identifiers(span)[0] === type.simpleName)) {
        const link = resolveRowLink(row);
        return {link, label: pageLabelForLink(link, pages, page)};
      }
    }
  }
  return null;
}

// ---------------------------------------------------------------------------------------------------------------
// Output
// ---------------------------------------------------------------------------------------------------------------

const KIND_ORDER = {constructor: 0, property: 1, field: 2, 'enum-member': 2, method: 3, operator: 4};

function sortMembers(members) {
  return [...members].sort(
    (left, right) =>
      KIND_ORDER[left.kind] - KIND_ORDER[right.kind] ||
      left.name.localeCompare(right.name, 'en', {sensitivity: 'base'}) ||
      left.name.localeCompare(right.name) ||
      left.parameters.length - right.parameters.length ||
      left.line.localeCompare(right.line),
  );
}

function slugifyTypeName(text) {
  return text
    .toLowerCase()
    .replace(/<([^>]*)>/g, (_, list) => `-${list.replace(/\s/g, '')}`)
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/^-|-$/g, '');
}

function renderSummary(member, documentation, valueTypes, report) {
  const id = findDocumentationId(member, documentation, valueTypes);
  const summaryXml = id ? findSummaryXml(id, documentation) : null;
  const summary = summaryXml ? xmlToMarkdown(summaryXml) : '';
  if (summary) {
    return summary;
  }
  const isImplicitConstructor = member.kind === 'constructor' && member.parameters.length === 0;
  if (!id && !isImplicitConstructor) {
    report.unresolvedIds.push(member.line);
  }
  if (isImplicitConstructor) {
    return 'Creates an instance with every field set to its default value.';
  }
  if (INHERITED_SUMMARIES[member.name]) {
    return INHERITED_SUMMARIES[member.name];
  }
  report.missingSummaries.push(member.line);
  return '—';
}

function render(types, documentation, pages, valueTypes, simplify, report) {
  const sortedTypes = [...types.values()].sort(
    (left, right) =>
      left.displayName.localeCompare(right.displayName, 'en', {sensitivity: 'base'}) ||
      left.namespace.length - right.namespace.length ||
      left.namespace.localeCompare(right.namespace),
  );
  const memberCount = sortedTypes.reduce((total, type) => total + type.members.length, 0);
  const output = [
    '---',
    `id: ${OUTPUT_DOC_ID}`,
    'title: "API Reference"',
    'description: "Every public type and member of Masterly.Extensions.Core, with its C# signature, a one-line summary and a link to the guide that explains it."',
    'sidebar_label: "API Reference"',
    '---',
    '',
    `This page lists all ${sortedTypes.length} public types and ${memberCount} public members of the package, grouped by the type that declares them. Each row shows the member as it is declared in C#, the summary from its XML documentation, and a link to the guide section that explains it with examples.`,
    '',
    'Extension classes are declared in the namespace of the type they extend (`System`, `System.Collections.Generic`, `System.Linq`, ...), so their methods show up without an extra `using`. A signature that starts with `extension(...)` is a C# 14 extension member; see [C# 14 extension members](./extension-members.md).',
    '',
    ':::info[Generated page]',
    '',
    'This page is generated from the XML documentation and the public API baseline (`PublicAPI.Unshipped.txt`) by `website/scripts/generate-api-reference.mjs`. Do not edit it by hand. To regenerate it, run from the repository root:',
    '',
    '```bash',
    'dotnet build src/Masterly.Extensions.Core -c Release -f net10.0',
    'node website/scripts/generate-api-reference.mjs src/Masterly.Extensions.Core/bin/Release/net10.0/Masterly.Extensions.Core.xml',
    '```',
    '',
    ':::',
  ];

  const seenNames = new Set();
  for (const type of sortedTypes) {
    // When two types share a name (System.ObjectExtensions and System.Reflection.ObjectExtensions), the second
    // heading says its namespace.
    const isDuplicate = seenNames.has(type.displayName);
    seenNames.add(type.displayName);
    const title = type.displayName.replace(/</g, '&lt;').replace(/>/g, '&gt;');
    const anchor = slugifyTypeName(isDuplicate ? `${type.displayName} ${type.namespace}` : type.displayName);
    output.push('', `## ${isDuplicate ? `${title} (${type.namespace})` : title} {#${anchor}}`, '');

    const typeSummaryXml = findSummaryXml(`T:${documentationTypeName(type.fullName)}`, documentation);
    if (typeSummaryXml) {
      output.push(xmlToMarkdown(typeSummaryXml), '');
    } else {
      report.missingSummaries.push(`T:${type.fullName}`);
    }

    const typeGuide = findTypeGuide(type, pages);
    const namespaceLine = `Namespace: ${codeSpan(type.namespace, false)}.`;
    output.push(
      ':::note',
      '',
      typeGuide ? `${namespaceLine} Guide: [${escapeText(typeGuide.label)}](${typeGuide.link}).` : namespaceLine,
      '',
      ':::',
      '',
    );

    if (type.members.length === 0) {
      output.push('This type has no public members of its own.');
      continue;
    }
    output.push('| Member | Summary | Guide |', '| --- | --- | --- |');
    for (const member of sortMembers(type.members)) {
      const signature = formatSignature(member, simplify);
      const summary = renderSummary(member, documentation, valueTypes, report);
      const guide = findGuide(member, pages, typeGuide);
      const memberName = `${type.displayName}.${member.name}`;
      if (guide) {
        report.guides.push({member: memberName, signature, guide});
      } else {
        report.withoutGuide.push(memberName);
      }
      const guideCell = guide ? `[${escapeText(guide.label)}](${guide.link})` : '—';
      output.push(`| ${codeSpan(signature)} | ${summary} | ${guideCell} |`);
    }
  }
  output.push('');
  return output.join('\n');
}

// ---------------------------------------------------------------------------------------------------------------
// Main
// ---------------------------------------------------------------------------------------------------------------

async function main() {
  const options = parseArguments(process.argv.slice(2));
  if (!fs.existsSync(options.xmlPath)) {
    throw new Error(
      `XML documentation file not found: ${options.xmlPath}\n` +
        'Build it with: dotnet build src/Masterly.Extensions.Core -c Release -f net10.0',
    );
  }
  const documentation = readDocumentation(options.xmlPath);
  const types = parsePublicApi(readPublicApi());
  const simplify = createTypeNameSimplifier([...KNOWN_NAMESPACES, ...[...types.values()].map((type) => type.namespace)]);
  const valueTypes = new Set(KNOWN_VALUE_TYPES);
  const pages = readGuidePages();
  const report = {missingSummaries: [], unresolvedIds: [], withoutGuide: [], guides: []};
  const markdown = render(types, documentation, pages, valueTypes, simplify, report);
  fs.writeFileSync(options.outPath, markdown, 'utf8');

  const memberCount = [...types.values()].reduce((total, type) => total + type.members.length, 0);
  console.log(`Wrote ${path.relative(process.cwd(), options.outPath)}: ${types.size} types, ${memberCount} members.`);
  if (report.unresolvedIds.length > 0) {
    console.warn(`${report.unresolvedIds.length} members have no XML documentation entry:`);
    report.unresolvedIds.forEach((line) => console.warn(`  ${line}`));
  }
  if (report.missingSummaries.length > 0) {
    console.warn(`${report.missingSummaries.length} entries have no summary:`);
    report.missingSummaries.forEach((line) => console.warn(`  ${line}`));
  }
  if (report.withoutGuide.length > 0) {
    console.warn(`${report.withoutGuide.length} members have no guide section: ${report.withoutGuide.join(', ')}`);
  }
  if (options.verbose) {
    for (const {member, guide} of report.guides) {
      const pageIds = [...new Set(guide.candidates.map((candidate) => `${candidate.row.page.id}(${candidate.score})`))];
      const alternatives = pageIds.length > 1 ? `  candidates: ${pageIds.join(' ')}` : '';
      console.log(`${member} -> ${guide.link} [${guide.source}]${alternatives}`);
    }
  }
}

main().catch((error) => {
  console.error(error instanceof Error ? error.message : error);
  process.exit(1);
});
