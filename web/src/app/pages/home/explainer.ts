import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import type { ConfigureResponse, PlanView } from '../../api/models';
import { CutDiagram } from '../../drawing/cut-diagram';
import { FigureFrame } from '../../drawing/figure-frame';
import { PlanDrawing } from '../../drawing/plan-drawing';

/** What FIG_01 draws: the opener's build and the plan's view of it. */
export interface Elevation {
  answer: ConfigureResponse;
  view: PlanView;
  /** The plan's name, for the figure's plain-words label. */
  planName: string;
}

interface Row {
  name: string;
  note: string;
}

/** One list for each half, so a wording change is a one-line edit (HA-D13). */
const PLAN_ROWS: Row[] = [
  { name: 'Size it', note: 'bays, rows, gaps' },
  { name: '3D model and drawings', note: 'update live' },
  { name: 'Problems caught early', note: 'before you buy' },
  { name: 'Shopping list and estimate', note: 'your prices' },
  { name: 'Save or share', note: 'one link' },
];
const BUILD_ROWS: Row[] = [
  { name: 'Cut list', note: 'to 1/16 in' },
  { name: 'Cutting diagram', note: 'every board' },
  { name: 'Numbered steps', note: 'with drawings and 3D' },
  { name: 'Track your progress', note: 'check off as you go' },
  { name: 'Phone or print', note: 'PDF' },
];

/**
 * "How it works" and the Plan / Build band (EP-Home-and-About/ST-05). FIG_01 is the engine's drawing of the opener's
 * current build and FIG_02 the cutting diagram of its default build (EP-Builds-and-Guide/ST-11), both handed in by the
 * page (no request of its own).
 * `elevation` is undefined while the build loads and null when it can't be drawn.
 */
@Component({
  selector: 'app-home-explainer',
  imports: [RouterLink, FigureFrame, PlanDrawing, CutDiagram],
  templateUrl: './explainer.html',
  styleUrl: './explainer.css',
})
export class HomeExplainer {
  readonly elevation = input<Elevation | null | undefined>(undefined);
  /** The default build FIG_02 draws; undefined while it loads and null when there is none. */
  readonly cuts = input<ConfigureResponse | null | undefined>(undefined);
  protected readonly planRows = PLAN_ROWS;
  protected readonly buildRows = BUILD_ROWS;
  /** From the engine's own texts, with the inch mark read as a word. */
  protected readonly label = computed(() => {
    const e = this.elevation();
    const x = e?.answer.extent;
    if (!e || !x) return null;
    const inches = (t: string) => t.replace(/"$/, '');
    return `${e.view.title} of the ${e.planName.toLowerCase()}, ${inches(x.widthText)} by ${inches(x.heightText)} inches`;
  });
}
