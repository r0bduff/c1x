// What the committed pictures used to guard (CR-18 AC5 to AC7, CR-19 AC7 and AC8), as numbers: each recorded build
// ends with every part drawn at the size and place the engine gave. Same answer on any machine or graphics card.
import * as THREE from 'three';
import tools from '../../../../tests/Plans.Api.Tests/Fixtures/CR38/tools-and-looks.json';
import bevels from '../../testing/fixtures/bevels-and-hardware.json';
import toteWall from '../../testing/fixtures/tote-wall-default.json';
import onTheWall from '../../testing/fixtures/tote-wall-on-the-wall.json';
import type { ConfigureResponse, Part } from '../api/models';
import { ModelStage } from './model-stage';
import { createLook } from './part-shapes';

const builds = { 'tote wall': toteWall, 'tote wall on the wall': onTheWall, 'bevels and hardware': bevels, 'tools and looks': tools };

/** The parts whose drawn box is off by more than 0.01 in. A cut only removes wood, so a cut part may be smaller, never bigger. */
function misplaced(model: THREE.Group, parts: Part[]): string[] {
  model.updateMatrixWorld(true);
  return parts.filter((p, i) => {
    const drawn = new THREE.Box3().setFromObject(model.children[i], true);
    return (['x', 'y', 'z'] as const).some((a) => {
      const [low, high] = [drawn.min[a] - p.min[a], p.min[a] + p.size[a] - drawn.max[a]]; // room left at each end
      return Math.min(low, high) < -0.01 || (!p.cuts.length && Math.max(low, high) > 0.01) || !model.children[i].visible;
    });
  }).map((p) => p.id);
}

for (const [name, recorded] of Object.entries(builds)) {
  it(`CR18_AC5 CR19_AC8 ${name}: every part is drawn at its size and place`, () => {
    const build = recorded as unknown as ConfigureResponse;
    const model = new THREE.Group();
    const stage = new ModelStage(model, createLook(), true); // reduced motion: the end state at once
    stage.setParts(build.parts, build.extent, 0);
    stage.tick(1000);

    expect(model.children).toHaveLength(build.parts.length);
    expect(misplaced(model, build.parts)).toEqual([]);

    // The check itself notices one part moved by half an inch, and one that isn't drawn.
    model.children[0].position.x += 0.5;
    model.children[1].visible = false;
    expect(misplaced(model, build.parts)).toEqual([build.parts[0].id, build.parts[1].id]);
  });
}
