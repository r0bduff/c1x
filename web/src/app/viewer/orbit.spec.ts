import { clampZoom, startView, tiltBy } from './orbit';

describe('CR-21 orbit', () => {
  it('CR21_AC1 tilts 1 radian per 100 px and clamps between level and 89 degrees', () => {
    expect(tiltBy(0.3, -100)).toBeCloseTo(1.3);
    expect(tiltBy(0.3, 100)).toBe(0);
    expect(tiltBy(0.3, -1000)).toBeCloseTo(89 * Math.PI / 180);
  });

  it('CR21_AC4 clamps zoom to one quarter and twice the fitted distance', () => {
    expect(clampZoom(0.2)).toBe(0.25);
    expect(clampZoom(0.8)).toBe(0.8);
    expect(clampZoom(2.5)).toBe(2);
  });

  it('CR21_AC5 reset targets the starting yaw, tilt and fitted distance', () => {
    expect(startView({ x: 1, y: 1, z: 0 })).toEqual({ yaw: -Math.PI / 2, elevation: Math.PI / 4, zoom: 1 });
    expect(startView(null)).toEqual({ yaw: -0.5, elevation: Math.atan(0.29), zoom: 1 });
  });
});
