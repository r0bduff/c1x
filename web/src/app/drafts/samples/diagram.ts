/**
 * The build page's cutting diagram (EP-Builds-and-Guide/ST-01 req 9, SS-D18): a sample board and its pieces. The real
 * drawing replaces this section in ST-11 (0.6.0), from the response's board layout; delete this file then.
 */
export interface DiagramBoard {
  head: string;
  /** Board length in inches. */
  length: number;
  /** Cut pieces in order along the board: a part letter and a length in inches. */
  pieces: { letter: string; length: number }[];
  dim: string;
  aria: string;
}

export const DIAGRAM_SAMPLE: DiagramBoard[] = [
  {
    head: 'A Upright · 2x4 · buy 10',
    length: 96,
    pieces: [{ letter: 'A', length: 81.5 }],
    dim: "8'",
    aria: 'Upright: cut a 2x4 at 81 1/2 inches. Buy 10.',
  },
  {
    head: 'C Top stringer · 2x4 · buy 2',
    length: 96,
    pieces: [{ letter: 'C', length: 91.5 }],
    dim: "8'",
    aria: 'Top stringer: cut a 2x4 at 91 1/2 inches. Buy 2.',
  },
];
