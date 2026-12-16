/**
 * The plan page's Questions until the plan detail carries them (EP-Plan-Page/CR-13, SS-D18). The shape is the `questions`
 * field EP-Plan-Engine/CR-27 adds to the plan detail: { question, answer }. Delete the sample, and the interface once the
 * generated client has the field.
 */
export interface Question {
  question: string;
  answer: string;
}

/** The board's questions, without the sums the board's prototype made. Sample words only. */
export const QUESTIONS_SAMPLE: Question[] = [
  { question: 'Which totes fit?', answer: 'The plan is drawn around one measured tote. The others in the list use store-listing sizes, so measure yours before you cut. Any tote with a lip that sticks out past its sides works: pick Custom and type its sizes, and the rails move to suit it.' },
  { question: 'Where should heavy totes go?', answer: 'Each tote hangs by its lip on two rails, and each rail is held by four construction screws into an upright. Keep the heavy totes on the bottom rows and light ones up top.' },
  { question: 'Do I need to anchor it to the wall?', answer: 'Not for most sizes. Free-standing is the default: a diagonal brace across the back stops it racking side to side. If it gets tall for its depth, a warning under the size controls says it could tip, and you should screw it to the wall. Where kids climb on things, screw it to the wall at any size.' },
  { question: 'What wood should I use?', answer: 'Standard 2x4s. Pick the straightest boards in the stack, and boards with few knots for the rails. Use pressure-treated boards for the two bottom stringers if the rack stands on concrete.' },
  { question: 'Can I make it roll?', answer: "Not with this plan. Casters raise a tall, loaded rack and let it shift, and the plan's tip check doesn't cover that. If it has to move, unload it and walk it with a helper." },
  { question: 'How do I change the size later?', answer: 'Open your saved link: every setting is in it. Change bays or rows and every list updates. Adding bays later means new, longer stringers. Adding rows means new, taller uprights.' },
];
