/**
 * 'hero': home page. Slow auto-spin; scrolling adds spin; dragging turns it (spin resumes 3 s after release). No floor grid.
 * 'drag': configurator. Auto-spin until the first drag, then it stays put. Faint floor grid.
 * 'still': a card picture. Drawn once, finished, with no spin, drags or dimension lines; kept as an image and
 * the 3D drawing surface is released straight after.
 */
export type ViewerMode = 'hero' | 'drag' | 'still';
export type ViewerPreset = 'iso' | 'front' | 'side';
