// EP-Plan-Page/CR-12: the parsing behind the shopping list's price boxes.
import { parseDollars } from './shopping-state';

describe('parseDollars', () => {
  it.each([
    ['7.50', 750],
    ['7.5', 750],
    ['$7.50', 750],
    ['1,200', 120000],
    ['0', 0],
    ['.5', 50],
    ['1.15', 115],
  ])('CR12_AC3 %s is %d cents', (text, cents) => expect(parseDollars(text)).toBe(cents));

  it.each(['', 'cheap', '-1', '1.234', '1.2.3', '$'])('CR12_AC3 "%s" is not a price', (text) =>
    expect(parseDollars(text)).toBeNull(),
  );
});
