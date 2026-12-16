/**
 * The plan page's Tools list until the plan detail carries it (EP-Plan-Page/CR-13, SS-D18). The shape is the `tools` field
 * EP-Plan-Engine/CR-27 adds to the plan detail: { name, needed, cheaper? }. `use` (what the tool is for) is on the board
 * and in CR-13's row but not in CR-27's list; it stays optional, so a live row without it shows no line.
 * Delete the sample, and the interface once the generated client has the field.
 */
export interface Tool {
  name: string;
  needed: 'required' | 'helpful';
  use?: string;
  cheaper?: string;
}

/** The board's list. Sample words only. */
export const TOOLS_SAMPLE: Tool[] = [
  { name: 'Saw for crosscuts', needed: 'required', use: 'A miter saw for the uprights, stringers, rails and braces.', cheaper: 'A circular saw and a speed square. Clamp a stop block for repeat cuts.' },
  { name: 'Saw for ripping', needed: 'helpful', use: 'A table saw with a fence and a push stick to rip the rails.', cheaper: 'A circular saw with a rip guide, or turn off Rip rails and use whole 2x4s.' },
  { name: 'Drill and driver', needed: 'required', use: 'An impact driver for the construction screws, a drill for any pilot holes.', cheaper: 'One drill/driver does both, just slower.' },
  { name: 'Measure and mark', needed: 'required', use: 'A tape measure, a speed square and a pencil. One upright becomes your story stick.' },
  { name: 'Clamps', needed: 'helpful', use: 'Two clamps to gang the uprights together while you transfer marks.', cheaper: 'Tape the uprights edge to edge.' },
  { name: 'Level', needed: 'required', use: 'A 4 ft level to set the rack level side to side and front to back.', cheaper: 'A 2 ft level checked in two spots.' },
  { name: 'Stud finder', needed: 'helpful', use: 'Only for a rack screwed to the wall: find every stud along the top stringer.', cheaper: 'Probe with a thin finish nail behind where the rack will hide it.' },
  { name: 'Safety', needed: 'required', use: 'Safety glasses and hearing protection for every cut. Two people to stand the frames.' },
];
