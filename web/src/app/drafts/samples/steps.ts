import type { AssemblyStep } from '../../api/models';

/**
 * The build page's steps until the configure response carries captions (EP-Plan-Engine/CR-21, EP-Builds-and-Guide/ST-02
 * req 8, SS-D18): a few of the board's tote wall steps, UAT only. The numbers match the response's parts, so each still
 * has something to draw. Delete this file when the response carries them.
 */
const step = (s: Partial<AssemblyStep> & Pick<AssemblyStep, 'number' | 'title' | 'phase' | 'caption'>): AssemblyStep => ({
  titleKey: 'sample',
  partNumbers: [],
  hardwareCodes: [],
  people: 1,
  ...s,
});

export const STEPS_SAMPLE: AssemblyStep[] = [
  step({ number: 3, phase: 'Cut', title: 'Cut the uprights', caption: 'Set a stop block and cut every upright to the same length.', check: 'Stack two uprights: the ends should line up.' }),
  step({ number: 6, phase: 'Frames', title: 'Lay out the back frame', caption: 'Lay both back stringers flat on the floor, the treated one at the bottom.' }),
  step({ number: 7, phase: 'Frames', title: 'Screw in the uprights', caption: 'Screw each upright to the stringers, two screws at every joint.', check: 'Measure corner to corner: both ways should match.' }),
  step({ number: 9, phase: 'Rails', title: 'Stand the frames', caption: 'Stand both frames up, facing each other.', caution: 'Lift each frame with two people. An unbraced frame twists and tips easily.', people: 2 }),
  step({ number: 13, phase: 'Brace', title: 'Brace the back', caption: 'Screw each brace to every upright it crosses.', caution: 'Keep both ends plumb.' }),
];

/** The finish line's words until CR-27 content: a figure caption and the closing sentence. Sample words only. */
export const FINISH_SAMPLE = {
  caption: 'Your tote wall, 4 × 5, 91 1/2 in wide, 20 totes',
  lead: 'That is your wall: 91 1/2 × 84 1/2 in, 20 totes off the floor.',
};
