/**
 * 'hero': home page. Slow auto-spin; scrolling adds spin; dragging turns it (spin resumes 3 s after release). No floor grid.
 * 'drag': configurator. Auto-spin until the first drag, then it stays put. Faint floor grid.
 */
export type ViewerMode = 'hero' | 'drag';
export type ViewerPreset = 'iso' | 'front' | 'side';
