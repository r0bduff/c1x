import type { PlanSummary } from '../api/models';

/** Where a plan goes (HA-D16): the area filter's order and the words for each area. */
export const AREAS: { id: PlanSummary['area']; name: string }[] = [
  { id: 'garage-and-home', name: 'Garage and home' },
  { id: 'workshop', name: 'Workshop' },
  { id: 'garden-and-yard', name: 'Garden and yard' },
];

export const areaName = (id: PlanSummary['area']) => AREAS.find((a) => a.id === id)?.name ?? '';
