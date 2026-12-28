import type { Pivot, Slide } from '../api/models';

/** What moving parts ride on (CR-17): a hinge-like pivot or a drawer-like slide, as the response gives them. */
export type Move = Pivot | Slide;

/**
 * 'hero': home page. Still at the three-quarter front view; dragging turns it a little, within a limit that keeps the
 * front in view. No floor grid.
 * 'drag': configurator. Still until someone turns, tilts or zooms it. Faint floor grid.
 * 'still': a card picture. Drawn once, finished, with no drags or dimension lines; kept as an image and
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
