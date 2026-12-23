import { formatMoney } from '../../core/format-money';
import type { ConfigureResponse } from '../../api/models';

/** UAT fallback when a configure response has no People or Cost facts. */
export const GLANCE_SAMPLE: NonNullable<ConfigureResponse['glance']> = [
  { key: 'people', value: '2 to stand it up' },
  { key: 'cost', value: 'About ' + formatMoney(19000), note: 'Lumber and screws, ballpark' },
];
