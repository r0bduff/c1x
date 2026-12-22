import type { Pivot, Slide } from '../api/models';

/** What moving parts ride on (CR-17): a hinge-like pivot or a drawer-like slide, as the response gives them. */
export type Move = Pivot | Slide;

/**
 * 'hero': home page. Sways gently around the three-quarter front view; scrolling and dragging turn it a little, within a
 * limit that keeps the front in view (the sway resumes 3 s after a drag). No floor grid.
 * 'drag': configurator. Auto-spin until the first drag, then it stays put. Faint floor grid.
 * 'still': a card picture. Drawn once, finished, with no spin, drags or dimension lines; kept as an image and
 * the 3D drawing surface is released straight after.
 */
export type ViewerMode = 'hero' | 'drag' | 'still';
export type ViewerPose = 'assembled' | 'exploded';
export type ViewerPreset = 'iso' | 'front' | 'side' | 'top';

/**
 * A size limit the engine gave, to draw around the model (EP-Plan-Page/ST-08): the axis it limits (x width, y height; z
 * is not drawn), its value in inches, the engine's own words for it, and whether the engine's check for it failed.
 */
export interface ViewerLimit {
  axis: 'x' | 'y' | 'z';
  value: number;
  label: string;
  valueText: string;
  failed: boolean;
}
