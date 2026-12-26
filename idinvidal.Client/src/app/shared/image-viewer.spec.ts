import { TestBed } from '@angular/core/testing';
import { ImageViewer } from './image-viewer';

describe('ImageViewer', () => {
  // jsdom 沒有實作 dialog
  beforeEach(() => {
    HTMLDialogElement.prototype.showModal = function () { this.open = true; };
  });

  const group = ['a', 'b', 'c'].map((x) => ({ url: `/${x}.png`, caption: x }));

  async function open(images: typeof group) {
    const fixture = TestBed.createComponent(ImageViewer);
    fixture.componentRef.setInput('url', '/b.png');
    fixture.componentRef.setInput('caption', 'b');
    fixture.componentRef.setInput('group', images);
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;
    element.querySelector<HTMLElement>('figure a')!.click();
    await fixture.whenStable();
    const act = async (action: () => void) => { action(); await fixture.whenStable(); };
    const shown = () => element.querySelector('.canvas img')!.getAttribute('src');
    const button = (text: string) =>
      Array.from(element.querySelectorAll('button')).find((x) => x.textContent?.trim() === text);
    const press = (key: string) =>
      element.querySelector('.canvas')!.dispatchEvent(new KeyboardEvent('keydown', { key, bubbles: true }));
    return { element, act, shown, button, press };
  }

  it('starts at the chosen image and moves with buttons and arrow keys, stopping at the ends', async () => {
    const { element, act, shown, button, press } = await open(group);
    expect(shown()).toBe('/b.png');
    expect(element.querySelector('.title')?.textContent).toContain('2 / 3');

    await act(() => button('下一張')!.click());
    expect(shown()).toBe('/c.png');
    expect(button('下一張')!.getAttribute('aria-disabled')).toBe('true');
    await act(() => press('ArrowRight'));
    expect(shown()).toBe('/c.png');

    await act(() => press('ArrowLeft'));
    await act(() => press('ArrowLeft'));
    expect(shown()).toBe('/a.png');
    // 縮圖維持原本的圖片
    expect(element.querySelector('figure img')?.getAttribute('src')).toBe('/b.png');
  });

  it('has no navigation for a single image', async () => {
    const { shown, button } = await open([]);
    expect(shown()).toBe('/b.png');
    expect(button('下一張')).toBeUndefined();
  });
});
