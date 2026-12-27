import { PlanLoop } from './plan-loop';

describe('PlanLoop', () => {
  const run = (loop: PlanLoop, seconds: number) => {
    for (let t = 0; t < seconds; t += 1 / 60) loop.step(1 / 60);
  };

  it('stops at each build in turn and starts over after the last', () => {
    const loop = new PlanLoop([0, 100, 250], 400);
    run(loop, 3);
    expect(loop.roll).toBeCloseTo(100);
    run(loop, 8);
    expect(loop.roll).toBeCloseTo(400); // the first again, one loop on
  });

  it('a picked build comes to the middle the short way round and waits until the mouse leaves', () => {
    const loop = new PlanLoop([0, 100, 250], 400);
    loop.pick(2);
    run(loop, 10);
    expect(loop.roll).toBeCloseTo(-150);
    loop.leave();
    run(loop, 5);
    expect(loop.roll).toBeCloseTo(0);
  });

  it('a flick goes on by one, a small drag settles back', () => {
    const loop = new PlanLoop([0, 100, 250], 400);
    loop.grab();
    loop.drag(20);
    loop.letGo(80, true);
    run(loop, 0.8);
    expect(loop.roll).toBeCloseTo(100);
    loop.grab();
    loop.drag(20);
    loop.letGo(0, false);
    run(loop, 0.6);
    expect(loop.roll).toBeCloseTo(100);
  });

  it('with reduced motion only an arrow moves it, at once', () => {
    const loop = new PlanLoop([0, 100], 200, true);
    run(loop, 10);
    expect(loop.roll).toBe(0);
    loop.nudge(1);
    loop.step(1 / 60);
    expect(loop.roll).toBe(100);
  });
});
