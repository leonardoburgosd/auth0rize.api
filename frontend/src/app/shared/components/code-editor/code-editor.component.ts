import {
  Component,
  ElementRef,
  ViewEncapsulation,
  computed,
  input,
  output,
  signal,
  viewChild,
  ChangeDetectionStrategy,
} from '@angular/core';

export type CodeCompletionKind =
  'tag' | 'attribute' | 'value' | 'class' | 'property' | 'field' | 'snippet';

export interface CodeCompletion {
  label: string;
  detail?: string;
  insertText?: string;
  kind?: CodeCompletionKind;
}

export interface CodeSnippet {
  label: string;
  insertText: string;
  detail?: string;
}

type EditorMode = 'tag' | 'attr' | 'attrValue' | 'cssProp' | 'cssValue';

interface EditorContext {
  mode: EditorMode;
  prefix: string;
  start: number;
  end: number;
  attr?: string;
  property?: string;
}

const CURSOR_MARKER = '$$cursor$$';

const BOOLEAN_ATTRIBUTES = new Set([
  'required',
  'disabled',
  'readonly',
  'checked',
  'selected',
  'multiple',
  'novalidate',
]);

const HTML_TAGS: string[] = [
  'div',
  'span',
  'p',
  'h1',
  'h2',
  'h3',
  'h4',
  'h5',
  'h6',
  'form',
  'input',
  'button',
  'a',
  'label',
  'img',
  'select',
  'option',
  'textarea',
  'ul',
  'ol',
  'li',
  'table',
  'thead',
  'tbody',
  'tr',
  'td',
  'th',
  'section',
  'main',
  'header',
  'footer',
  'nav',
  'small',
  'strong',
  'em',
  'br',
  'hr',
  'picture',
  'source',
  'fieldset',
  'legend',
];

const HTML_ATTRIBUTES: string[] = [
  'class',
  'id',
  'name',
  'type',
  'value',
  'placeholder',
  'href',
  'src',
  'alt',
  'title',
  'target',
  'rel',
  'action',
  'method',
  'autocomplete',
  'required',
  'disabled',
  'readonly',
  'checked',
  'selected',
  'for',
  'maxlength',
  'minlength',
  'min',
  'max',
  'step',
  'pattern',
  'inputmode',
  'role',
  'aria-label',
  'aria-hidden',
  'aria-describedby',
  'tabindex',
  'accept',
  'multiple',
  'novalidate',
  'enctype',
  'loading',
  'width',
  'height',
  'colspan',
  'rowspan',
];

const INPUT_TYPES: string[] = [
  'text',
  'email',
  'password',
  'number',
  'tel',
  'url',
  'search',
  'submit',
  'button',
  'reset',
  'checkbox',
  'radio',
  'hidden',
  'date',
  'time',
  'datetime-local',
  'file',
  'range',
  'color',
];

const AUTOCOMPLETE_VALUES: string[] = [
  'off',
  'on',
  'name',
  'username',
  'email',
  'current-password',
  'new-password',
  'one-time-code',
  'tel',
  'url',
  'postal-code',
];

const ATTRIBUTE_VALUE_MAP: Record<string, string[]> = {
  method: ['get', 'post'],
  enctype: ['application/x-www-form-urlencoded', 'multipart/form-data', 'text/plain'],
  target: ['_self', '_blank', '_parent', '_top'],
  rel: ['noopener', 'noreferrer', 'nofollow', 'noopener noreferrer'],
  inputmode: ['text', 'numeric', 'decimal', 'tel', 'email', 'url', 'search'],
  loading: ['lazy', 'eager'],
  role: ['button', 'link', 'alert', 'status', 'form', 'navigation', 'main'],
  'aria-hidden': ['true', 'false'],
  autocomplete: AUTOCOMPLETE_VALUES,
};

const TAILWIND_CLASSES: string[] = [
  'flex',
  'inline-flex',
  'grid',
  'block',
  'inline-block',
  'hidden',
  'relative',
  'absolute',
  'fixed',
  'sticky',
  'min-h-screen',
  'h-full',
  'w-full',
  'max-w-full',
  'min-w-0',
  'flex-col',
  'flex-wrap',
  'flex-1',
  'items-center',
  'items-start',
  'items-end',
  'justify-center',
  'justify-between',
  'justify-end',
  'justify-start',
  'gap-1',
  'gap-1.5',
  'gap-2',
  'gap-3',
  'gap-4',
  'gap-5',
  'gap-6',
  'grid-cols-2',
  'grid-cols-3',
  'mx-auto',
  'mx-4',
  'my-4',
  'mt-1',
  'mt-2',
  'mt-3',
  'mt-4',
  'mt-6',
  'mb-1',
  'mb-2',
  'mb-3',
  'mb-4',
  'mb-5',
  'mb-6',
  'ml-auto',
  'pt-2',
  'pt-5',
  'pb-5',
  'pb-6',
  'pl-1',
  'pr-1',
  'px-3',
  'px-4',
  'px-5',
  'px-6',
  'px-7',
  'py-1',
  'py-2',
  'py-2.5',
  'py-3',
  'py-4',
  'p-0',
  'p-2',
  'p-3',
  'p-4',
  'p-5',
  'p-6',
  'm-0',
  'rounded',
  'rounded-md',
  'rounded-lg',
  'rounded-xl',
  'rounded-full',
  'rounded-[10px]',
  'border',
  'border-2',
  'border-b',
  'border-t',
  'border-gray-200',
  'border-gray-300',
  'border-neutral-200',
  'border-sky-200',
  'border-sky-700',
  'border-emerald-200',
  'border-red-200',
  'bg-white',
  'bg-slate-900',
  'bg-blue-50',
  'bg-gray-50',
  'bg-gray-100',
  'bg-emerald-50',
  'bg-sky-50',
  'bg-red-50',
  'text-xs',
  'text-sm',
  'text-base',
  'text-lg',
  'text-xl',
  'text-2xl',
  'text-[26px]',
  'text-center',
  'text-left',
  'text-right',
  'text-black',
  'text-white',
  'text-gray-400',
  'text-gray-500',
  'text-gray-600',
  'text-gray-700',
  'text-gray-900',
  'text-sky-600',
  'text-sky-700',
  'text-slate-400',
  'text-slate-900',
  'font-normal',
  'font-medium',
  'font-semibold',
  'font-bold',
  'font-extrabold',
  'uppercase',
  'tracking-wide',
  'tracking-[0.4em]',
  'leading-5',
  'leading-6',
  'no-underline',
  'hover:underline',
  'hover:no-underline',
  'hover:bg-blue-100',
  'hover:bg-slate-800',
  'hover:bg-slate-700',
  'hover:bg-gray-50',
  'hover:bg-red-100',
  'focus:border-teal-500',
  'focus:ring-2',
  'focus:ring-teal-100',
  'disabled:opacity-50',
  'disabled:opacity-60',
  'disabled:bg-slate-600',
  'disabled:cursor-not-allowed',
  'cursor-pointer',
  'cursor-not-allowed',
  'outline-none',
  'ring-1',
  'ring-2',
  'shadow-sm',
  'shadow-md',
  'shadow-lg',
  'overflow-hidden',
  'overflow-auto',
  'opacity-0',
  'opacity-50',
  'transition',
  'duration-150',
  'select-none',
  'pointer-events-none',
  'z-10',
  'z-50',
  'space-y-2',
  'space-x-2',
  'col-span-2',
  'aspect-square',
  'object-cover',
  'truncate',
  'whitespace-nowrap',
  'break-words',
  'sr-only',
  'appearance-none',
  'resize-none',
  'align-middle',
  'align-top',
];

const CSS_PROPERTIES: string[] = [
  'display',
  'position',
  'top',
  'right',
  'bottom',
  'left',
  'width',
  'min-width',
  'max-width',
  'height',
  'min-height',
  'max-height',
  'margin',
  'margin-top',
  'margin-right',
  'margin-bottom',
  'margin-left',
  'padding',
  'padding-top',
  'padding-right',
  'padding-bottom',
  'padding-left',
  'color',
  'background',
  'background-color',
  'background-image',
  'background-size',
  'background-position',
  'background-repeat',
  'border',
  'border-width',
  'border-style',
  'border-color',
  'border-radius',
  'border-top',
  'border-bottom',
  'border-left',
  'border-right',
  'box-shadow',
  'font-family',
  'font-size',
  'font-weight',
  'font-style',
  'line-height',
  'letter-spacing',
  'text-align',
  'text-decoration',
  'text-transform',
  'white-space',
  'overflow',
  'opacity',
  'z-index',
  'flex',
  'flex-direction',
  'flex-wrap',
  'align-items',
  'justify-content',
  'gap',
  'grid-template-columns',
  'grid-template-rows',
  'transition',
  'transform',
  'cursor',
  'outline',
  'object-fit',
  'content',
  'visibility',
  'list-style',
  'vertical-align',
];

const CSS_VALUES: Record<string, string[]> = {
  display: ['block', 'inline', 'inline-block', 'flex', 'inline-flex', 'grid', 'none'],
  position: ['static', 'relative', 'absolute', 'fixed', 'sticky'],
  'text-align': ['left', 'center', 'right', 'justify'],
  'font-weight': ['400', '500', '600', '700', '800'],
  'font-style': ['normal', 'italic'],
  'text-transform': ['none', 'uppercase', 'lowercase', 'capitalize'],
  'text-decoration': ['none', 'underline', 'line-through'],
  'flex-direction': ['row', 'column', 'row-reverse', 'column-reverse'],
  'flex-wrap': ['nowrap', 'wrap', 'wrap-reverse'],
  'align-items': ['center', 'flex-start', 'flex-end', 'stretch', 'baseline'],
  'justify-content': [
    'center',
    'flex-start',
    'flex-end',
    'space-between',
    'space-around',
    'space-evenly',
  ],
  'border-style': ['solid', 'dashed', 'dotted', 'none'],
  overflow: ['hidden', 'auto', 'scroll', 'visible'],
  cursor: ['pointer', 'default', 'not-allowed', 'text', 'move'],
  'white-space': ['normal', 'nowrap', 'pre', 'pre-wrap'],
  visibility: ['visible', 'hidden'],
  'object-fit': ['cover', 'contain', 'fill', 'none'],
  'background-repeat': ['no-repeat', 'repeat', 'repeat-x', 'repeat-y'],
  'background-size': ['cover', 'contain', 'auto'],
  'list-style': ['none', 'disc', 'decimal'],
  'vertical-align': ['middle', 'top', 'bottom', 'baseline'],
  color: [
    '#fff',
    '#ffffff',
    '#000000',
    '#0f172a',
    '#334155',
    '#64748b',
    'transparent',
    'currentColor',
  ],
  'background-color': ['#fff', '#ffffff', '#f8fafc', '#0f172a', '#e2e8f0', 'transparent'],
  'border-color': ['#e2e8f0', '#cbd5e1', '#0f172a', 'transparent'],
  'border-radius': ['0', '4px', '6px', '8px', '10px', '12px', '16px', '9999px', '50%'],
  'font-size': ['12px', '13px', '14px', '16px', '18px', '20px', '24px'],
  'line-height': ['1', '1.4', '1.5', '1.6', '24px'],
  'letter-spacing': ['0', '0.02em', '0.05em', '0.1em'],
  width: ['auto', '100%', '50%', '100vw'],
  height: ['auto', '100%', '50%', '100vh'],
  'min-height': ['100vh', 'auto'],
  'max-width': ['100%', '420px', '462px', '640px'],
  margin: ['0', 'auto'],
  padding: ['0'],
  gap: ['0', '4px', '8px', '12px', '16px', '24px'],
  opacity: ['0', '0.5', '0.75', '1'],
  'z-index': ['0', '10', '20', '50', '999'],
  'box-shadow': ['none'],
  'background-image': ['none'],
  'grid-template-columns': ['1fr', '1fr 1fr', 'repeat(2, minmax(0, 1fr))'],
};

const CSS_VALUE_LIST = [
  '0',
  '2px',
  '4px',
  '6px',
  '8px',
  '10px',
  '12px',
  '16px',
  '24px',
  'auto',
  'inherit',
  'none',
];

function startsWithIgnoreCase(value: string, prefix: string): boolean {
  return value.toLowerCase().startsWith(prefix.toLowerCase());
}

function escapeHtml(value: string): string {
  return value.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
}

function highlightText(raw: string): string {
  if (!raw) {
    return '';
  }

  let output = '';
  let lastIndex = 0;
  const entities = /&[a-zA-Z][a-zA-Z0-9]*;|&#\d+;/g;
  let match: RegExpExecArray | null;

  while ((match = entities.exec(raw)) !== null) {
    output += escapeHtml(raw.slice(lastIndex, match.index));
    output += `<span class="tok-entity">${escapeHtml(match[0])}</span>`;
    lastIndex = match.index + match[0].length;
  }

  return output + escapeHtml(raw.slice(lastIndex));
}

function highlightTag(tag: string): string {
  if (tag.startsWith('<!--')) {
    return `<span class="tok-comment">${escapeHtml(tag)}</span>`;
  }

  const tagMatch = /^(<\/?)([a-zA-Z][\w:-]*)([\s\S]*?)(\/?>)?$/.exec(tag);
  if (!tagMatch) {
    return escapeHtml(tag);
  }

  const [, open, name, rest, close] = tagMatch;
  let output =
    `<span class="tok-punct">${escapeHtml(open)}</span>` +
    `<span class="tok-tag">${escapeHtml(name)}</span>`;

  const attributes = /(\s+)([^\s=/>]+)(?:(\s*=\s*)("[^"]*"?|'[^']*'?|[^\s>]+))?/g;
  let consumed = 0;
  let attrMatch: RegExpExecArray | null;

  while ((attrMatch = attributes.exec(rest)) !== null) {
    if (attrMatch.index > consumed) {
      output += escapeHtml(rest.slice(consumed, attrMatch.index));
    }

    const [, space, attrName, equals, attrValue] = attrMatch;
    output += escapeHtml(space);
    output += `<span class="tok-attr">${escapeHtml(attrName)}</span>`;

    if (equals) {
      output += `<span class="tok-punct">${escapeHtml(equals)}</span>`;
    }
    if (attrValue) {
      output += `<span class="tok-string">${escapeHtml(attrValue)}</span>`;
    }

    consumed = attrMatch.index + attrMatch[0].length;
  }

  if (consumed < rest.length) {
    output += escapeHtml(rest.slice(consumed));
  }

  return output + (close ? `<span class="tok-punct">${escapeHtml(close)}</span>` : '');
}

function highlightHtmlSource(code: string): string {
  if (!code) {
    return '';
  }

  let output = '';
  let lastIndex = 0;
  const tags = /<!--[\s\S]*?-->|<\/?[a-zA-Z](?:[^>"']|"[^"]*"?|'[^']*'?)*(?:\/?>|$)/g;
  let match: RegExpExecArray | null;

  while ((match = tags.exec(code)) !== null) {
    output += highlightText(code.slice(lastIndex, match.index));
    output += highlightTag(match[0]);
    lastIndex = match.index + match[0].length;
  }

  return output + highlightText(code.slice(lastIndex));
}

function filterCompletions(items: CodeCompletion[], prefix: string, limit = 12): CodeCompletion[] {
  const normalized = prefix.trim();
  if (!normalized) {
    return items.slice(0, limit);
  }
  const starts = items.filter((item) => startsWithIgnoreCase(item.label, normalized));
  const contains = items.filter(
    (item) =>
      !startsWithIgnoreCase(item.label, normalized) &&
      item.label.toLowerCase().includes(normalized.toLowerCase()),
  );
  return [...starts, ...contains].slice(0, limit);
}

@Component({
  selector: 'app-code-editor',
  standalone: true,
  templateUrl: './code-editor.component.html',
  styleUrl: './code-editor.component.scss',
  changeDetection: ChangeDetectionStrategy.Eager,
  encapsulation: ViewEncapsulation.None,
})
export class CodeEditorComponent {
  readonly value = input<string>('');
  readonly language = input<'html' | 'css'>('html');
  readonly placeholder = input<string>('');
  readonly minHeight = input<number>(220);
  readonly fillHeight = input<boolean>(false);
  readonly extraCompletions = input<CodeCompletion[]>([]);
  readonly snippets = input<CodeSnippet[]>([]);

  readonly valueChange = output<string>();

  private readonly textareaRef = viewChild<ElementRef<HTMLTextAreaElement>>('editor');
  private readonly highlightRef = viewChild<ElementRef<HTMLElement>>('highlight');

  readonly highlighted = computed(() => highlightHtmlSource(this.value()));

  readonly suggestions = signal<CodeCompletion[]>([]);
  readonly activeIndex = signal(0);
  readonly popupOpen = signal(false);
  readonly popupTop = signal(0);
  readonly popupLeft = signal(0);

  private context: EditorContext | null = null;

  onInput(event: Event): void {
    const textarea = event.target as HTMLTextAreaElement;
    this.valueChange.emit(textarea.value);
    this.refreshSuggestions();
    this.scheduleScrollSync();
  }

  onKeyDown(event: KeyboardEvent): void {
    if ((event.ctrlKey || event.metaKey) && event.code === 'Space') {
      event.preventDefault();
      this.refreshSuggestions(true);
      return;
    }

    if (!this.popupOpen()) {
      if (event.key === 'Tab' && !event.shiftKey && !event.ctrlKey && !event.metaKey) {
        event.preventDefault();
        this.insertAtCursor('  ');
      }
      return;
    }

    switch (event.key) {
      case 'ArrowDown':
        event.preventDefault();
        this.moveActive(1);
        break;
      case 'ArrowUp':
        event.preventDefault();
        this.moveActive(-1);
        break;
      case 'Enter':
      case 'Tab':
        event.preventDefault();
        this.acceptSuggestion(this.suggestions()[this.activeIndex()]);
        break;
      case 'Escape':
        event.preventDefault();
        this.closePopup();
        break;
      case 'ArrowLeft':
      case 'ArrowRight':
      case 'Home':
      case 'End':
      case 'PageUp':
      case 'PageDown':
        this.closePopup();
        break;
    }
  }

  onBlur(): void {
    this.closePopup();
  }

  onSnippetSelect(event: Event): void {
    const select = event.target as HTMLSelectElement;
    const index = Number(select.value);
    select.value = '';
    if (Number.isNaN(index)) {
      return;
    }
    const snippet = this.snippets()[index];
    if (snippet) {
      this.insertAtCursor(snippet.insertText);
    }
  }

  onScroll(): void {
    this.syncScroll();
    if (this.popupOpen()) {
      this.updatePopupPosition();
    }
  }

  insertAtCursor(text: string): void {
    const textarea = this.textareaRef()?.nativeElement;
    if (!textarea) {
      return;
    }
    this.applyValue(textarea.value, textarea.selectionStart, textarea.selectionEnd, text);
  }

  acceptSuggestion(item: CodeCompletion | undefined): void {
    const textarea = this.textareaRef()?.nativeElement;
    const ctx = this.context;
    if (!textarea || !ctx || !item) {
      return;
    }

    const raw = item.insertText ?? item.label;
    const plain = raw.replace(CURSOR_MARKER, '');
    const markerIndex = raw.indexOf(CURSOR_MARKER);
    const value = textarea.value.slice(0, ctx.start) + plain + textarea.value.slice(ctx.end);
    const caret = ctx.start + (markerIndex >= 0 ? markerIndex : plain.length);

    textarea.value = value;
    textarea.setSelectionRange(caret, caret);
    textarea.focus();
    this.valueChange.emit(value);
    this.closePopup();
    this.scheduleScrollSync();
  }

  private applyValue(current: string, start: number, end: number, insert: string): void {
    const textarea = this.textareaRef()?.nativeElement;
    if (!textarea) {
      return;
    }
    const markerIndex = insert.indexOf(CURSOR_MARKER);
    const plain = insert.replace(CURSOR_MARKER, '');
    const value = current.slice(0, start) + plain + current.slice(end);
    const caret = start + (markerIndex >= 0 ? markerIndex : plain.length);

    textarea.value = value;
    textarea.setSelectionRange(caret, caret);
    textarea.focus();
    this.valueChange.emit(value);
    this.closePopup();
    this.scheduleScrollSync();
  }

  private scheduleScrollSync(): void {
    requestAnimationFrame(() => this.syncScroll());
  }

  private syncScroll(): void {
    const textarea = this.textareaRef()?.nativeElement;
    const highlight = this.highlightRef()?.nativeElement;
    if (!textarea || !highlight) {
      return;
    }
    highlight.scrollTop = textarea.scrollTop;
    highlight.scrollLeft = textarea.scrollLeft;
  }

  private moveActive(delta: number): void {
    const items = this.suggestions();
    if (items.length === 0) {
      return;
    }
    const next = (this.activeIndex() + delta + items.length) % items.length;
    this.activeIndex.set(next);
  }

  private refreshSuggestions(manual = false): void {
    const textarea = this.textareaRef()?.nativeElement;
    if (!textarea) {
      return;
    }

    const ctx = this.buildContext(textarea);
    this.context = ctx;

    if (!ctx) {
      this.closePopup();
      return;
    }

    let items: CodeCompletion[] = [];

    switch (ctx.mode) {
      case 'tag':
        items = this.tagCompletions(ctx.prefix);
        break;
      case 'attr':
        items = this.attributeCompletions(ctx.prefix);
        break;
      case 'attrValue':
        items = this.attributeValueCompletions(ctx);
        break;
      case 'cssProp':
        items = filterCompletions(this.cssPropertyCompletions(), ctx.prefix);
        break;
      case 'cssValue':
        items = this.cssValueCompletions(ctx);
        break;
    }

    if (manual && items.length === 0 && ctx.mode !== 'cssValue') {
      items = this.snippetCompletions(ctx.prefix);
    }

    this.setSuggestions(items);
  }

  private setSuggestions(items: CodeCompletion[]): void {
    if (items.length === 0) {
      this.closePopup();
      return;
    }
    this.suggestions.set(items);
    this.activeIndex.set(0);
    this.popupOpen.set(true);
    this.updatePopupPosition();
  }

  private closePopup(): void {
    this.popupOpen.set(false);
    this.suggestions.set([]);
    this.activeIndex.set(0);
  }

  private buildContext(textarea: HTMLTextAreaElement): EditorContext | null {
    const text = textarea.value;
    const caret = textarea.selectionStart ?? 0;
    if (textarea.selectionEnd !== caret) {
      return null;
    }
    return this.language() === 'css'
      ? this.buildCssContext(text, caret)
      : this.buildHtmlContext(text, caret);
  }

  private buildHtmlContext(text: string, caret: number): EditorContext | null {
    const before = text.slice(0, caret);
    const lastLt = before.lastIndexOf('<');
    const lastGt = before.lastIndexOf('>');

    if (lastLt > lastGt) {
      const tagText = before.slice(lastLt);
      const tagNameMatch = /^<\s*([a-zA-Z0-9-]*)$/.exec(tagText);
      if (tagNameMatch) {
        const prefix = tagNameMatch[1];
        return { mode: 'tag', prefix, start: caret - prefix.length, end: caret };
      }

      const valueMatch = /([\w:.-]+)\s*=\s*(["'])([^"'<>]*)$/.exec(tagText);
      if (valueMatch) {
        const attr = valueMatch[1].toLowerCase();
        const rawValue = valueMatch[3];
        const lastSpace = Math.max(rawValue.lastIndexOf(' '), rawValue.lastIndexOf('\n'));
        const token = attr === 'class' ? rawValue.slice(lastSpace + 1) : rawValue;
        return {
          mode: 'attrValue',
          attr,
          prefix: token,
          start: caret - token.length,
          end: caret,
        };
      }

      const attrMatch = /([\w:.-]*)$/.exec(tagText);
      const prefix = attrMatch ? attrMatch[1] : '';
      return { mode: 'attr', prefix, start: caret - prefix.length, end: caret };
    }

    return null;
  }

  private buildCssContext(text: string, caret: number): EditorContext | null {
    const before = text.slice(0, caret);
    const lineStart = before.lastIndexOf('\n') + 1;
    const line = before.slice(lineStart);
    const lastOpen = before.lastIndexOf('{');
    const lastClose = before.lastIndexOf('}');
    if (lastOpen <= lastClose) {
      return null;
    }

    const declarationStart = Math.max(line.lastIndexOf('{'), line.lastIndexOf(';')) + 1;
    const declaration = line.slice(declarationStart);
    const colon = declaration.indexOf(':');

    if (colon >= 0) {
      const property = declaration.slice(0, colon).trim();
      const rawValue = line.slice(declarationStart + colon + 1);
      const prefix = rawValue.trimStart();
      return {
        mode: 'cssValue',
        property: property.toLowerCase(),
        prefix,
        start: caret - prefix.length,
        end: caret,
      };
    }

    const prefixMatch = /([\w-]*)$/.exec(declaration);
    const prefix = prefixMatch ? prefixMatch[1] : '';
    return { mode: 'cssProp', prefix, start: caret - prefix.length, end: caret };
  }

  private tagCompletions(prefix: string): CodeCompletion[] {
    return filterCompletions(
      HTML_TAGS.map((tag) => ({ label: tag, detail: 'Etiqueta HTML', kind: 'tag' as const })),
      prefix,
      10,
    );
  }

  private attributeCompletions(prefix: string): CodeCompletion[] {
    return filterCompletions(
      HTML_ATTRIBUTES.map((attribute) => {
        if (BOOLEAN_ATTRIBUTES.has(attribute)) {
          return {
            label: attribute,
            detail: 'Atributo booleano',
            kind: 'attribute' as const,
            insertText: attribute,
          };
        }
        return {
          label: attribute,
          detail: 'Atributo HTML',
          kind: 'attribute' as const,
          insertText: `${attribute}="${CURSOR_MARKER}"`,
        };
      }),
      prefix,
      12,
    );
  }

  private attributeValueCompletions(ctx: EditorContext): CodeCompletion[] {
    const attr = ctx.attr ?? '';

    if (attr === 'class') {
      return filterCompletions(
        TAILWIND_CLASSES.map((cls) => ({
          label: cls,
          detail: 'Clase Tailwind',
          kind: 'class' as const,
        })),
        ctx.prefix,
        12,
      );
    }

    if (attr === 'name' || attr === 'id' || attr === 'for' || attr === 'form') {
      return filterCompletions(this.fieldCompletions(), ctx.prefix, 12);
    }

    if (attr === 'type') {
      return filterCompletions(
        INPUT_TYPES.map((type) => ({
          label: type,
          detail: 'Tipo de input',
          kind: 'value' as const,
        })),
        ctx.prefix,
      );
    }

    const values = ATTRIBUTE_VALUE_MAP[attr];
    if (values) {
      return filterCompletions(
        values.map((value) => ({
          label: value,
          detail: `Valor de ${attr}`,
          kind: 'value' as const,
        })),
        ctx.prefix,
      );
    }

    if (attr === 'style') {
      return [];
    }

    return [];
  }

  private fieldCompletions(): CodeCompletion[] {
    return this.extraCompletions().filter((item) => item.kind === 'field');
  }

  private snippetCompletions(prefix: string): CodeCompletion[] {
    return filterCompletions(
      this.extraCompletions().filter((item) => item.kind === 'snippet'),
      prefix,
    );
  }

  private cssPropertyCompletions(): CodeCompletion[] {
    return CSS_PROPERTIES.map((property) => ({
      label: property,
      detail: 'Propiedad CSS',
      kind: 'property' as const,
      insertText: `${property}: ${CURSOR_MARKER};`,
    }));
  }

  private cssValueCompletions(ctx: EditorContext): CodeCompletion[] {
    const property = ctx.property ?? '';
    const known = CSS_VALUES[property] ?? [];
    const items = [...known, ...CSS_VALUE_LIST]
      .filter((value, index, all) => all.indexOf(value) === index)
      .map((value) => ({
        label: value,
        detail: `Valor de ${property || 'CSS'}`,
        kind: 'value' as const,
      }));
    return filterCompletions(items, ctx.prefix);
  }

  private updatePopupPosition(): void {
    const textarea = this.textareaRef()?.nativeElement;
    if (!textarea) {
      return;
    }

    const coords = this.caretCoordinates(textarea);
    const styles = window.getComputedStyle(textarea);
    const lineHeight = Number.parseFloat(styles.lineHeight) || 18;
    const shellWidth = textarea.parentElement?.clientWidth ?? textarea.clientWidth;
    const top = textarea.offsetTop + coords.top + lineHeight + 4;
    const left = textarea.offsetLeft + coords.left;

    this.popupTop.set(Math.max(0, top));
    this.popupLeft.set(Math.max(0, Math.min(left, Math.max(0, shellWidth - 268))));
  }

  private caretCoordinates(textarea: HTMLTextAreaElement): { top: number; left: number } {
    const mirror = document.createElement('div');
    const computed = window.getComputedStyle(textarea);
    const copied = [
      'boxSizing',
      'borderTopWidth',
      'borderRightWidth',
      'borderBottomWidth',
      'borderLeftWidth',
      'paddingTop',
      'paddingRight',
      'paddingBottom',
      'paddingLeft',
      'fontStyle',
      'fontVariant',
      'fontWeight',
      'fontStretch',
      'fontSize',
      'lineHeight',
      'fontFamily',
      'letterSpacing',
      'textTransform',
      'textIndent',
      'whiteSpace',
      'wordBreak',
      'overflowWrap',
      'tabSize',
    ];

    mirror.style.position = 'absolute';
    mirror.style.visibility = 'hidden';
    mirror.style.top = '0';
    mirror.style.left = '0';
    mirror.style.width = `${textarea.offsetWidth}px`;
    mirror.style.height = `${textarea.offsetHeight}px`;
    mirror.style.overflow = 'hidden';
    mirror.style.whiteSpace = 'pre-wrap';
    mirror.style.overflowWrap = 'break-word';

    for (const property of copied) {
      mirror.style.setProperty(property, computed.getPropertyValue(property));
    }

    mirror.textContent = textarea.value.slice(0, textarea.selectionStart ?? 0);
    const marker = document.createElement('span');
    marker.textContent = '\u200b';
    mirror.appendChild(marker);

    document.body.appendChild(mirror);
    const top = marker.offsetTop - textarea.scrollTop;
    const left = marker.offsetLeft - textarea.scrollLeft;
    document.body.removeChild(mirror);

    return { top, left };
  }
}
