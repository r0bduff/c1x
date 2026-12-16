/**
 * What a paid plan's page draws that the plan detail doesn't send yet (EP-Plan-Page/CR-14, SS-D18). The 0.7.0 money
 * epic defines the real fields; until the generated client has them, these hand-made shapes and samples stand in.
 * Delete the interface and the matching sample once the client has the field.
 */
export interface PaidPlanExtras {
  /** Short lines under the price, e.g. "Half off until the first build is done". */
  priceNotes?: string[];
  /** The "Check first" box: what the plan needs from the buyer's wall or tools. */
  caution?: { title: string; items: string[] };
  /** "What's in the plan": a big number or word and its text per item. */
  includes?: { big: string; text: string }[];
}

/** The price (whole dollars, as the client has it today) the draft page `/drafts/paid-plan` gives the plan it borrows. */
export const PAID_SAMPLE_PRICE = 10;

export const PRICE_NOTES_SAMPLE: string[] = ['Half off until the first build is done'];

export const CAUTION_SAMPLE: NonNullable<PaidPlanExtras['caution']> = {
  title: 'Check first',
  items: ['The wall needs studs you can screw into, 16 in apart.', 'Measure the wall before you cut: the plan is sized to it.'],
};

export const INCLUDES_SAMPLE: NonNullable<PaidPlanExtras['includes']> = [
  { big: '28', text: 'parts in 9 kinds, lettered to the exploded view' },
  { big: '14', text: 'build steps, each one played in the 3D model' },
  { big: '6', text: 'boards to buy, plus glue and screws' },
  { big: '$120', text: 'for the wood and hardware at this size' },
];
