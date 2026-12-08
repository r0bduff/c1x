import type { AssembleStyle, Vec3 } from '../api/models';

export type { Vec3 };

/**
 * One box for the 3D viewer to draw. The viewer is generic (ADR 1): it knows boxes, not tote walls.
 * Later, one adapter maps the API's Part list (length/width/thickness + rotation) to these.
 *
 * Coordinates match CLAUDE.md: inches, Y up, origin = floor at the back-left corner,
 * X along the wall to the right, Z out from the wall into the room.
 */
export interface ViewerBox {
  id: string;
  /** Size along each world axis, in inches (already rotated). */
  size: Vec3;
  /** The box's lowest corner, in inches. */
  min: Vec3;
  /** Picks the material. 'context-*' boxes are reference objects (the totes), never lumber. */
  kind: 'upright' | 'rail' | 'context-body' | 'context-lid';
  /** Load animation: posts grow up, rails drop in, totes slide in from the front. */
  assemble: AssembleStyle;
  /** Seconds after load before this box starts animating. */
  delay: number;
}

/**
 * 'hero': home page. Slow auto-spin; scrolling adds spin; dragging turns it (spin resumes 3 s after release). No floor grid.
 * 'drag': configurator. Auto-spin until the first drag, then it stays put. Faint floor grid.
 */
export type ViewerMode = 'hero' | 'drag';
export type ViewerPreset = 'iso' | 'front' | 'side';
