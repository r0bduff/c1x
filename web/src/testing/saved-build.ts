import type { HttpTestingController } from '@angular/common/http/testing';
import type { ConfigureResponse, PlanDetail } from '../app/api/models';
import { buildSize } from '../app/pages/build/saved-progress';
import { designQuery } from '../app/pages/plan/plan-top';

export function answerSavedBuild(http: HttpTestingController, result: ConfigureResponse, detail: PlanDetail): void {
  for (const call of http.match('/api/v1/me')) {
    call.flush({ plans: [], builds: [{
      ...buildSize(result.plan, designQuery(result, detail)), buildId: 'test-build', revision: 0,
      updated: '2020-01-01T00:00:00Z', progress: { have: [], done: [], last: 0 },
    }] });
  }
}
