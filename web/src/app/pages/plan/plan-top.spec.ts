import golden from '../../../../../docs/requirements/EP-Builds-and-Guide/golden-cases.json';
import { commonName } from './plan-top';

for (const { id, names, expected } of golden.partNames) {
  it(`${id}: a letter is named as the PDF names it`, () => expect(commonName(names)).toBe(expected));
}
