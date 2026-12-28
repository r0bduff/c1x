import { tokens } from './plan-text';

it('PE40 a sentence splits into words, lengths and part letters, and joins back to what was sent', () => {
  const text = 'Cut 2 stringers (C) at 91 1/2", then 40 rails (AB) at 30". Match within 1/16" (or so).';
  const all = tokens(text);
  expect(all.filter((t) => t.kind === 'length').map((t) => t.text)).toEqual(['91 1/2"', '30"', '1/16"']);
  expect(all.filter((t) => t.kind === 'letter').map((t) => t.text)).toEqual(['C', 'AB']);
  expect(all.map((t) => (t.kind === 'letter' ? `(${t.text})` : t.text)).join('')).toBe(text);
});
