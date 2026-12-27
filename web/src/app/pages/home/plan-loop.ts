/*
 * How the builds slide along the wall at the end of Home, in inches along it. They stand in a loop: the view stops at each
 * in turn, a mouse that settles on one brings it to the middle, and a swipe or an arrow moves on. No drawing here.
 */
import { clamp, ease, lerp } from '../../ink/ink-style';

const HOLD = 2.1; // seconds at a build
const MOVE = 1.9; // and between two

export class PlanLoop {
  /** How far along the wall the view has gone. */
  roll = 0;
  /** The build a mouse holds in the middle, or -1. */
  held = -1;
  /** A mouse or the keyboard is on the words and buttons, so nothing moves. */
  resting = false;
  /** A finger has the wall. */
  dragging = false;
  private at = 0; // the stop it is at or going to; past the last build it starts over, so it can be any whole number
  private leg: { from: number; to: number; t: number; secs: number; fling: boolean } | null = null;
  private glide: number | null = null; // where a build the mouse picked goes, at the speed the wall already has
  private rest = 0.7;
  private rate = 1;
  private speed = 0;
  private left = false; // the mouse has left every build since

  /** `stops` are where the view stops, in order; `length` is the whole loop. `still` moves without sliding. */
  constructor(private readonly stops: number[], readonly length: number, private readonly still = false) {}

  stop(n: number): number {
    const count = this.stops.length;
    return this.stops[((n % count) + count) % count] + this.length * Math.floor(n / count);
  }

  /** On the way to a build the mouse picked: another can't be picked until it is there. */
  get gliding(): boolean {
    return this.glide !== null;
  }

  private go(n: number, secs = MOVE, fling = false): void {
    this.at = n;
    this.glide = null;
    this.leg = { from: this.roll, to: this.stop(n), t: 0, secs, fling };
  }

  /** An arrow: one build back or on. */
  nudge(by: number): void {
    this.held = -1;
    this.go(this.at + by, 0.9, true);
  }

  /** The mouse settled on build `i`: it slides to the middle the short way round, and waits there. */
  pick(i: number): void {
    this.held = i;
    this.left = false;
    if (this.still) return;
    const count = this.stops.length;
    const on = this.at + ((((i - this.at) % count) + count) % count);
    this.at = Math.abs(this.stop(on) - this.roll) < Math.abs(this.stop(on - count) - this.roll) ? on : on - count;
    this.leg = null;
    this.glide = this.stop(this.at);
  }

  /** The mouse is off every build, or back on one. */
  leave(gone = true): void {
    this.left = gone;
    if (gone && !this.gliding) this.held = -1;
  }

  grab(): void {
    this.dragging = true;
    this.leg = null;
    this.glide = null;
  }

  drag(inches: number): void {
    this.held = -1;
    this.roll += inches;
  }

  /** Settles on the build it is heading for; a flick (`speed` in inches a second) always goes on by one. */
  letGo(speed: number, swiped: boolean): void {
    this.dragging = false;
    const aim = this.roll + speed * 0.25;
    let to = this.at - 2;
    for (let n = this.at - 1; n <= this.at + 2; n++) if (Math.abs(this.stop(n) - aim) < Math.abs(this.stop(to) - aim)) to = n;
    if (swiped && to === this.at && Math.abs(speed) > 60) to += Math.sign(speed);
    this.go(to, swiped ? 0.7 : 0.4, true);
  }

  /** Moves on by `dt` seconds. */
  step(dt: number): void {
    if (this.dragging) return;
    if (this.glide !== null) {
      const k = 5.5;
      const off = this.roll - this.glide;
      const c = this.speed + k * off;
      const fade = Math.exp(-k * dt);
      this.roll = this.glide + (off + c * dt) * fade;
      this.speed = (this.speed - k * c * dt) * fade;
      if (Math.abs(this.roll - this.glide) < 0.03 && Math.abs(this.speed) < 0.3) {
        this.roll = this.glide;
        this.speed = 0;
        this.glide = null;
        this.rest = HOLD;
        if (this.left) this.held = -1;
      }
      return;
    }
    const was = this.roll;
    this.rate = lerp(this.rate, this.held >= 0 || this.resting ? 0 : 1, 1 - Math.exp(-dt * 9)); // comes to rest softly, not at once
    if (this.leg) {
      const leg = this.leg;
      leg.t = this.still ? 1 : leg.t + (dt / leg.secs) * (leg.fling ? 1 : this.rate);
      const t = clamp(leg.t);
      this.roll = lerp(leg.from, leg.to, leg.fling ? 1 - (1 - t) ** 3 : ease(t));
      if (t === 1) {
        this.leg = null;
        this.rest = HOLD;
      }
    } else if (!this.still && (this.rest -= dt * this.rate) <= 0) this.go(this.at + 1);
    this.speed = dt ? (this.roll - was) / dt : 0;
  }

  /** Scrolling back up: the wall runs back to where it started. True while it is still on its way. */
  rewind(dt: number): boolean {
    if (!this.roll) return false;
    const start = Math.round(this.roll / this.length) * this.length;
    this.leg = this.glide = null;
    this.at = 0;
    this.rest = 0.7;
    this.held = -1;
    this.roll = this.still || Math.abs(start - this.roll) < this.length * 0.002 ? 0 : lerp(this.roll, start, 1 - Math.exp(-dt * 8));
    return true;
  }
}
