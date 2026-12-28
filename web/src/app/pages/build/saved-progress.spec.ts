import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { SavedProgress, progressOf } from './saved-progress';

const size = { planId: 'tote-wall', version: 1, query: '' };
const key = 'c1x-steps:tote-wall@1?';
const endpoint = '/api/v1/builds/TEST1234/progress';
const empty = { have: [], done: [], last: 0 };
const at = { version: 1, query: '', revision: 0 };
const saved = { ...size, revision: 0, buildId: 'TEST1234', updated: '2020-01-01T00:00:00Z', progress: empty };

describe('saved progress writes', () => {
  let http: HttpTestingController;
  let build: ReturnType<SavedProgress['forSize']>;

  beforeEach(() => {
    vi.useFakeTimers();
    localStorage.clear();
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    http = TestBed.inject(HttpTestingController);
    build = TestBed.inject(SavedProgress).forSize(key, size, false);
    build.refresh('').subscribe();
    http.expectOne('/api/v1/me').flush({ plans: [], builds: [saved] });
  });

  afterEach(() => {
    http.verify();
    vi.useRealTimers();
    localStorage.clear();
  });

  it('ST10_AC3 combines edits within two seconds into the next write', () => {
    build.change({ done: [1] });
    vi.advanceTimersByTime(0);
    const first = http.expectOne(endpoint);
    expect(first.request.body).toEqual({ ...empty, ...at, done: [1] });
    first.flush(null, { status: 204, statusText: 'No Content' });
    build.change({ last: 1 });
    build.change({ have: ['board:2x4:96'] });
    vi.advanceTimersByTime(1999);
    http.expectNone(endpoint);
    vi.advanceTimersByTime(1);
    const next = http.expectOne(endpoint);
    expect(next.request.body).toEqual({ ...at, have: ['board:2x4:96'], done: [1], last: 1 });
    next.flush(null, { status: 204, statusText: 'No Content' });
  });

  it('ST10_AC3 retries failed progress on the next change and drops a missing build', () => {
    build.change({ done: [1] });
    vi.advanceTimersByTime(0);
    http.expectOne(endpoint).flush(null, { status: 503, statusText: 'Unavailable' });
    vi.advanceTimersByTime(3000);
    http.expectNone(endpoint);
    build.change({ last: 1 });
    vi.advanceTimersByTime(0);
    const retry = http.expectOne(endpoint);
    expect(retry.request.body).toEqual({ ...empty, ...at, done: [1], last: 1 });

    build.refresh('').subscribe(); // A lookup started before the server rejected the write.
    retry.flush(null, { status: 404, statusText: 'Not Found' });
    http.expectOne('/api/v1/me').flush({ plans: [], builds: [saved] });
    expect(build.accessible()).toBe(false);
    expect(build.local()).toMatchObject({ done: [1], last: 1, buildId: undefined });
  });

  it('ST10_AC3 keeps ticks made before this device had a saved build, and writes them to the blank one', () => {
    const other = { ...size, query: 'bays=3' };
    const old = key + other.query;
    localStorage.setItem(old, JSON.stringify({ have: [], done: [1, 2] }));
    const earlier = TestBed.inject(SavedProgress).forSize(old, other, false);
    earlier.refresh(other.query).subscribe();
    http.expectOne('/api/v1/me').flush({ plans: [], builds: [{ ...saved, ...other }] });
    expect(earlier.local().done).toEqual([1, 2]);
    vi.advanceTimersByTime(0);
    const write = http.expectOne(endpoint);
    expect(write.request.body).toEqual({ ...empty, ...at, query: other.query, done: [1, 2] });
    write.flush(null, { status: 204, statusText: 'No Content' });
  });

  it('ST10_AC3 sends a change the last visit closed before sending, and only once', () => {
    const other = { ...size, query: 'bays=5' };
    const old = key + other.query;
    localStorage.setItem(old, JSON.stringify({ have: [], done: [1, 2], updated: Date.now(), unsent: true, buildId: saved.buildId }));
    const reopened = TestBed.inject(SavedProgress).forSize(old, other, false);
    const lookup = () => {
      reopened.refresh(other.query).subscribe();
      http.expectOne('/api/v1/me').flush({ plans: [], builds: [{ ...saved, ...other, progress: { ...empty, done: [1] } }] });
      vi.advanceTimersByTime(2000);
    };
    lookup();
    const write = http.expectOne(endpoint);
    expect(write.request.body).toEqual({ ...empty, ...at, query: other.query, done: [1, 2] });
    write.flush(null, { status: 204, statusText: 'No Content' });
    lookup();
    http.expectNone(endpoint);
  });

  it('ST10_AC3 keeps what another tab changed when this one changes next', () => {
    const stored = JSON.parse(localStorage.getItem(key)!);
    localStorage.setItem(key, JSON.stringify({ ...stored, done: [1] }));
    window.dispatchEvent(new StorageEvent('storage', { key }));
    build.change({ have: ['board:2x4:96'] });
    vi.advanceTimersByTime(0);
    const write = http.expectOne(endpoint);
    expect(write.request.body).toEqual({ ...at, have: ['board:2x4:96'], done: [1], last: 0 });
    write.flush(null, { status: 204, statusText: 'No Content' });
  });

  it('DF010_AC4 drops ticks the server refuses because the build changed size', () => {
    build.change({ done: [1] });
    vi.advanceTimersByTime(0);
    const write = http.expectOne(endpoint);
    build.change({ done: [1, 2] });
    write.flush(null, { status: 409, statusText: 'Conflict' });
    vi.advanceTimersByTime(3000);
    http.expectNone(endpoint);
    expect(build.moved()).toBe(true);
    expect(build.local()).toEqual({ have: [], buildId: saved.buildId });
  });

  it('DF010_AC4 drops unsent ticks from before the build changed size and back', () => {
    build.change({ done: [1] });
    build.refresh('').subscribe();
    http.expectOne('/api/v1/me').flush({ plans: [], builds: [{ ...saved, revision: 2 }] });
    expect(build.local().done).toEqual([]);

    build.change({ done: [2] });
    vi.advanceTimersByTime(0);
    const write = http.expectOne(endpoint);
    expect(write.request.body).toEqual({ ...empty, ...at, done: [2], revision: 2 });
    write.flush(null, { status: 204, statusText: 'No Content' });
  });

  it('DF010_AC2 starting over clears every size kept on the device, and its unsent write', () => {
    const old = key + 'bays=3';
    const otherPlan = 'c1x-steps:tote-wall-two@1?';
    for (const k of [old, otherPlan]) localStorage.setItem(k, JSON.stringify({ have: ['a'], done: [1, 2], last: 2 }));
    build.change({ done: [1] });

    TestBed.inject(SavedProgress).clear(size.planId, saved.buildId);

    vi.advanceTimersByTime(3000);
    http.expectNone(endpoint);
    expect(build.local().done).toBeUndefined();
    for (const k of [key, old]) expect(JSON.parse(localStorage.getItem(k)!)).toEqual({ have: [], buildId: saved.buildId });
    expect(JSON.parse(localStorage.getItem(otherPlan)!).done).toEqual([1, 2]);
  });

  it('DF010 a tick the server has not taken yet counts as something done, at the build\'s own size only', () => {
    const newer = { done: [1, 2], have: [], last: 2, updated: Date.now(), unsent: true, buildId: saved.buildId };
    localStorage.setItem(key + 'rows=4&bays=3', JSON.stringify(newer));
    expect(progressOf(saved).done).toEqual([]);
    expect(progressOf({ ...saved, query: 'bays=3&rows=4' }).done).toEqual([1, 2]);
    expect(progressOf({ ...saved, query: 'bays=3&rows=4', revision: 2 }).done).toEqual([]);
  });
});
