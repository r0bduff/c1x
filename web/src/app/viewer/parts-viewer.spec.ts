// EP-Model-Viewer/ST-02: the viewer component's empty and error states. jsdom has no WebGL, so
// "no geometry is created" is proved by the canvas never being asked for a drawing context.
import { TestBed } from '@angular/core/testing';
import type { ConfigureResponse, Extent } from '../api/models';
import fixtureJson from '../../testing/fixtures/viewer-parts.json';
import defaultWall from '../../testing/fixtures/tote-wall-default.json';
import { PartsViewer } from './parts-viewer';

const parts = (fixtureJson as unknown as ConfigureResponse).parts;
const extent = (defaultWall as unknown as ConfigureResponse).extent!; // any real extent: these tests don't draw
const message = 'The model is taking a break. Try again in a moment.';

describe('PartsViewer empty and error states', () => {
  let getContext: ReturnType<typeof vi.spyOn>;

  beforeEach(() => {
    // The canvas counts as on screen straight away, so the viewer would start drawing if it could.
    vi.stubGlobal(
      'IntersectionObserver',
      class {
        constructor(private readonly callback: (entries: { isIntersecting: boolean }[]) => void) {}
        observe(): void {
          this.callback([{ isIntersecting: true }]);
        }
        disconnect(): void {}
      },
    );
    getContext = vi.spyOn(HTMLCanvasElement.prototype, 'getContext').mockReturnValue(null);
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    getContext.mockRestore();
  });

  async function render(inputs: {
    parts: ConfigureResponse['parts'];
    failed?: boolean;
    extent?: Extent | null;
  }) {
    const fixture = TestBed.createComponent(PartsViewer);
    fixture.componentRef.setInput('parts', inputs.parts);
    fixture.componentRef.setInput('extent', inputs.extent === undefined ? extent : inputs.extent);
    if (inputs.failed) fixture.componentRef.setInput('failed', true);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
    return fixture;
  }

  it('ST02_AC7 with no parts the message shows and nothing is drawn', async () => {
    const fixture = await render({ parts: [] });
    const el = fixture.nativeElement as HTMLElement;

    expect(el.textContent).toContain(message);
    expect(el.querySelector('canvas')!.hidden).toBe(true);
    await new Promise((resolve) => setTimeout(resolve, 50)); // time for a lazy load to start, if one would
    expect(getContext).not.toHaveBeenCalled();
    fixture.destroy();
  });

  it('ST02_AC7 when told the load failed, the message shows even if parts are given, and nothing is drawn', async () => {
    const fixture = await render({ parts, failed: true });
    const el = fixture.nativeElement as HTMLElement;

    expect(el.textContent).toContain(message);
    await new Promise((resolve) => setTimeout(resolve, 50));
    expect(getContext).not.toHaveBeenCalled();
    fixture.destroy();
  });

  it('ST02_AC7 if the drawing cannot start (no WebGL), the message shows instead of a blank box', async () => {
    const fixture = await render({ parts }); // getContext gives nothing, so three.js cannot start
    const el = fixture.nativeElement as HTMLElement;

    await vi.waitFor(() => {
      fixture.detectChanges();
      expect(el.textContent).toContain(message);
    });
    expect(el.querySelector('canvas')!.hidden).toBe(true);
    fixture.destroy();
  });

  it('ST06_AC2 with no extent the message shows and nothing is drawn, rather than framing by the parts\' boxes', async () => {
    const fixture = await render({ parts, extent: null });
    const el = fixture.nativeElement as HTMLElement;

    expect(el.textContent).toContain(message);
    await new Promise((resolve) => setTimeout(resolve, 50));
    expect(getContext).not.toHaveBeenCalled();
    fixture.destroy();
  });

  it('ST09_AC1 the width, height and depth labels carry the extent\'s own texts, in that order', async () => {
    const fixture = await render({ parts });
    const labels = [...(fixture.nativeElement as HTMLElement).querySelectorAll<HTMLElement>('.dimension')];

    expect(labels.map((l) => l.textContent!.trim())).toEqual([extent.widthText, extent.heightText, extent.depthText]);
    expect(labels.map((l) => l.textContent!.trim())).toEqual(['91 1/2"', '84 1/2"', '31 1/2"']);
    expect(labels.every((l) => !l.hidden)).toBe(true);
    fixture.destroy();
  });

  it('ST09 a new extent from the page replaces whatever a test hook put on the labels', async () => {
    const fixture = await render({ parts });
    const el = fixture.nativeElement as HTMLElement;
    el.querySelector('canvas')!.dispatchEvent(
      new CustomEvent('c1x:set-model', { detail: { parts, extent: { ...extent, widthText: '114"' } } }),
    );
    fixture.detectChanges();
    expect(el.querySelector('.dimension')!.textContent!.trim()).toBe('114"');

    fixture.componentRef.setInput('extent', { ...extent, widthText: '60"' });
    fixture.detectChanges();
    expect(el.querySelector('.dimension')!.textContent!.trim()).toBe('60"');
    fixture.destroy();
  });

  it('ST09 a text that comes without a unit gets " in" added', async () => {
    const fixture = await render({ parts, extent: { ...extent, widthText: '91.5', heightText: '7 ft', depthText: '31 1/2"' } });
    const labels = [...(fixture.nativeElement as HTMLElement).querySelectorAll<HTMLElement>('.dimension')];

    expect(labels.map((l) => l.textContent!.trim())).toEqual(['91.5 in', '7 ft', '31 1/2"']);
    fixture.destroy();
  });

  it('ST10_AC2 a new build from the page closes the pop-up', async () => {
    const fixture = await render({ parts });
    const popup = (fixture.nativeElement as HTMLElement).querySelector<HTMLElement>('.popup')!;
    (fixture.componentInstance as unknown as { open: { set(v: unknown): void } }).open.set({ name: 'A', size: 'B' });
    fixture.detectChanges();
    expect(popup.hidden).toBe(false);

    fixture.componentRef.setInput('parts', [...parts]);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
    expect(popup.hidden).toBe(true);
    fixture.destroy();
  });

  it('ST02_AC7 with parts and no failure there is no message', async () => {
    const fixture = await render({ parts });
    const el = fixture.nativeElement as HTMLElement;

    expect(el.textContent).not.toContain(message);
    expect(el.querySelector('canvas')!.hidden).toBe(false);
    fixture.destroy(); // before the lazy load finishes, so no drawing is attempted in jsdom
  });
});
