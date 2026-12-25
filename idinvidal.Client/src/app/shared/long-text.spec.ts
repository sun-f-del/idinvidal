import { TestBed } from '@angular/core/testing';
import { LongText } from './long-text';

describe('LongText', () => {
  let resized: () => void;

  beforeEach(() => {
    vi.stubGlobal(
      'ResizeObserver',
      class {
        constructor(callback: () => void) {
          resized = callback;
        }
        observe() {}
        disconnect() {}
      },
    );
  });

  afterEach(() => vi.unstubAllGlobals());

  async function render(lines: number) {
    const fixture = TestBed.createComponent(LongText);
    fixture.componentRef.setInput('text', '內容');
    fixture.componentRef.setInput('label', '做法');
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;
    const content = element.querySelector<HTMLElement>('.text')!;
    content.style.lineHeight = '20px';
    Object.defineProperty(content, 'offsetHeight', { value: lines * 20 });
    resized();
    await fixture.whenStable();
    return { fixture, element };
  }

  it('shows short text without a button', async () => {
    const { element } = await render(8);
    expect(element.querySelector('button')).toBeNull();
    expect(element.querySelector('.collapsed')).toBeNull();
  });

  it('collapses long text and toggles it', async () => {
    const { fixture, element } = await render(20);
    const button = element.querySelector('button')!;
    expect(button.textContent?.trim()).toBe('展開全文：做法');
    expect(button.getAttribute('aria-expanded')).toBe('false');
    expect(element.querySelector('.collapsed')).not.toBeNull();

    button.click();
    await fixture.whenStable();
    expect(button.textContent?.trim()).toBe('收合：做法');
    expect(button.getAttribute('aria-expanded')).toBe('true');
    expect(element.querySelector('.collapsed')).toBeNull();
  });
});
