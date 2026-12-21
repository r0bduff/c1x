import type { ConfigureResponse } from '../../api/models';

export interface LetterRow {
  letter: string;
  name: string;
  count: number;
}

export const LETTERS_SAMPLE: LetterRow[] = [
  { letter: 'A', name: 'Upright', count: 10 },
  { letter: 'B', name: 'Stringer', count: 4 },
  { letter: 'C', name: 'Rail', count: 40 },
  { letter: 'D', name: 'Back brace', count: 2 },
];

/** UAT fallback when a configure response has no assembly notes. */
export const ASSEMBLY_SAMPLE: NonNullable<ConfigureResponse['assembly']> = [
  { letters: ['A'], text: 'Uprights stand between the stringers, one bay apart.' },
  { letters: ['B'], text: 'Top and bottom stringers make two matching frames, back and front.' },
  { letters: ['C'], text: 'Rails join the frames. The totes ride on them.' },
  { letters: ['D'], text: 'Braces cross the back frame to stop it racking.' },
];
