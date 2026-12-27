/* About's drawing: the wall goes together while you read. */
import type { ConfigureResponse } from '../../api/models';
import { type View, blend, createStage } from '../../ink/ink-stage';
import { clamp, ease } from '../../ink/ink-style';
import { drawWallBuild } from './wall-build';

export function createAboutScene(host: HTMLElement, story: HTMLElement, answer: ConfigureResponse, still: boolean) {
  let views: [View, View] | null = null;
  let at = -1;
  const stage = createStage(host, () => {
    views = null;
    at = -1;
  });
  const wall = drawWallBuild(stage, answer);
  const phone = () => innerWidth < 900;

  function look(): [View, View] {
    const { w, h } = stage.size;
    const place = phone() ? { l: 34, r: w - 34, t: 20, b: h - 40 } : { l: w * 0.16, r: w * 0.93, t: h * 0.17, b: h * 0.87 };
    const middle = (wall.onFloor.k + wall.onFloor.f) / 2;
    return [stage.fit([wall.onFloor], { ...place, az: 0.5, el: 0.72 }, middle), stage.fit([wall.standing], { ...place, az: 0.62, el: 0.3 }, 0)];
  }
  stage.loop(() => {
    const { top, bottom, height } = story.getBoundingClientRect();
    if (bottom < 0) return;
    const read = clamp(-top / Math.max(1, height - innerHeight * (phone() ? 1.1 : 1.65)));
    const want = still ? wall.last : wall.first + (wall.last - wall.first) * read;
    if (want === at) return;
    at = at < 0 || Math.abs(want - at) < 1e-3 ? want : at + (want - at) * 0.12;
    wall.show(at);
    views ??= look();
    stage.aim(blend(views[0], views[1], ease(clamp(at - (wall.stands - 1)))));
    stage.render();
  });
  return stage;
}
