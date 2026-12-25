import { TestBed } from '@angular/core/testing';
import { TextSize } from './text-size';

describe('TextSize', () => {
  const root = document.documentElement;

  afterEach(() => {
    root.style.fontSize = '';
    localStorage.removeItem('text-size');
  });

  async function render() {
    const fixture = TestBed.createComponent(TextSize);
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;
    return {
      pressed: () => element.querySelector('[aria-pressed=true]')?.textContent?.trim(),
      choose: async (name: string) => {
        Array.from(element.querySelectorAll('button'))
          .find((button) => button.textContent?.trim() === name)!
          .click();
        await fixture.whenStable();
      },
    };
  }

  it('enlarges the text, remembers the choice and restores the default', async () => {
    const { pressed, choose } = await render();
    expect(pressed()).toBe('標準');

    await choose('特大');
    expect(pressed()).toBe('特大');
    expect(root.style.fontSize).toBe('150%');
    expect(localStorage.getItem('text-size')).toBe('150');

    await choose('標準');
    expect(root.style.fontSize).toBe('');
    expect(localStorage.getItem('text-size')).toBe('100');
  });

  it('shows the size that was applied before the app started', async () => {
    root.style.fontSize = '125%';
    expect((await render()).pressed()).toBe('大');
  });
});
