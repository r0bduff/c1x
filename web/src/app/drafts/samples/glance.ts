/**
 * The plan page's "At a glance" facts that the server doesn't send yet (EP-Plan-Page/CR-10, SS-D18). The shape is the
 * `glance` field EP-Plan-Engine/CR-27 adds to the configure response: a list of { key, value, note? }. Delete this
 * sample, and keep the interface only until the generated client has the field, once CR-27 and the shopping
 * list's estimate (EP-Plan-Page/CR-12) land.
 */
export interface GlanceFact {
  key: string;
  value: string;
  note?: string;
}

/** What the board shows for the two cells nothing sends yet: People (CR-27) and Cost (CR-12). Sample words only. */
export const GLANCE_SAMPLE: GlanceFact[] = [
  { key: 'people', value: '2 to stand it up' },
  { key: 'cost', value: 'About $190', note: 'Lumber and screws, ballpark' },
];
