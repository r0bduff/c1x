/**
 * "How it goes together" content the server doesn't send yet (EP-Plan-Page/CR-10, SS-D18).
 * `AssemblyNote` is the `assembly` field EP-Plan-Engine/CR-27 adds to the configure response: one sentence per lettered
 * part or group. `LETTERS_SAMPLE` stands in for the parts' letters until EP-Plan-Engine/CR-22 reaches the tote wall
 * (EP-Tote-Wall/CR-10). Delete both samples, and the interface once the generated client has the field.
 */
export interface AssemblyNote {
  letters: string[];
  text: string;
}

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

export const ASSEMBLY_SAMPLE: AssemblyNote[] = [
  { letters: ['A'], text: 'Uprights stand between the stringers, one bay apart.' },
  { letters: ['B'], text: 'Top and bottom stringers make two matching frames, back and front.' },
  { letters: ['C'], text: 'Rails join the frames. The totes ride on them.' },
  { letters: ['D'], text: 'Braces cross the back frame to stop it racking.' },
];
