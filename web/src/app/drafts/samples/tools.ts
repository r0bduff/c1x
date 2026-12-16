/**
 * The build page's Tools list (EP-Builds-and-Guide/ST-01 req 7, SS-D18). The shape is the `tools` field
 * EP-Plan-Engine/CR-27 adds to the plan detail. Delete this sample, and keep the interface only until the generated
 * client has the field.
 */
export interface ToolItem {
  name: string;
  /** What a builder without it can use instead; drawn as a "Cheaper:" line. */
  cheaper?: string;
}

/** Sample words only, from the board. */
export const TOOLS_SAMPLE: ToolItem[] = [
  { name: 'Tape measure, pencil and speed square' },
  { name: 'Miter saw or circular saw', cheaper: 'a hand saw and a speed square cut the same lines, just slower' },
  { name: 'Drill and impact driver', cheaper: 'one drill with a driver bit does both jobs' },
  { name: 'Two clamps' },
  { name: '4 ft level and a few shims' },
  { name: 'Safety glasses and hearing protection' },
];
