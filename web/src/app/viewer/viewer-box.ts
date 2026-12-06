/**
 * One box for the 3D viewer to draw. The viewer is generic (ADR 1): it knows boxes, not tote walls.
 * Later, one adapter maps the API's Part list (length/width/thickness + rotation) to these.
 *
 * Coordinates match CLAUDE.md: inches, Y up, origin = floor at the back-left corner,
 * X along the wall to the right, Z out from the wall into the room.
 */
export interface ViewerBox {
  /** Stable across resizes, so the viewer can morph a part to its new size instead of rebuilding it. */
  id: string;
  /** Size along each world axis, in inches (already rotated). */
  size: Vec3;
  /** The box's lowest corner, in inches. */
  min: Vec3;
  /** Picks the material. 'context-*' boxes are reference objects (the totes), never lumber. */
  kind: 'upright' | 'rail' | 'context-body' | 'context-lid';
  /** Load animation: posts grow up, rails drop in, totes slide in from the front. */
  assemble: 'grow' | 'drop' | 'slide-in';
  /** Seconds after load before this box starts animating. */
  delay: number;
  /**
   * Parts that share a group are the same cut (every rail, every upright). Hovering or picking one
   * highlights them all, and the viewer reports the group, so the page can say "50 rails, 30 in".
   */
  group?: string;
  /** Pull the bottom or top face in by this much per side (tapered tote bodies, lid tops). */
  taper?: { bottom?: { x: number; z: number }; top?: { x: number; z: number } };
}

export interface Vec3 {
  x: number;
  y: number;
  z: number;
}

/**
 * 'hero': home page. Slow auto-spin; scrolling adds spin; dragging turns it (spin resumes 3 s after release). No floor grid.
 * 'drag': configurator. Auto-spin until the first drag, then it stays put. Faint floor grid. Parts can be
 *         hovered and picked, vertical mouse drags tilt, the wheel zooms, double-click resets the camera.
 */
export type ViewerMode = 'hero' | 'drag';
export type ViewerPreset = 'iso' | 'front' | 'side';
