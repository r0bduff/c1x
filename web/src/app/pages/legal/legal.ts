import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { map } from 'rxjs';
import { formatMoney } from '../../core/format-money';
import { HealthService } from '../../core/health.service';
import { PlansService } from '../../core/plans.service';
import { DraftSection } from '../../drafts/draft-section';
import { ContactSection, LAST_UPDATED } from '../fine-print/fine-print';

/**
 * Legal and privacy: Safety, Terms, Privacy and Contact; Paid plans when a paid plan is listed (PA-D10); Store links
 * and Email as draft sections (EP-Site-Shell/CR-14, SS-D18). The frame styles are in styles.css.
 */
@Component({
  selector: 'app-legal',
  imports: [RouterLink, DraftSection, ContactSection], // a bare href="#x" would resolve against <base href="/"> and leave the page
  templateUrl: './legal.html',
  styleUrl: './legal.css',
})
export class Legal {
  protected readonly formatMoney = formatMoney;
  protected readonly updated = LAST_UPDATED;
  protected readonly health = inject(HealthService);
  protected readonly paid = toSignal(
    inject(PlansService).plans$.pipe(map((plans) => plans.some((p) => p.access === 'paid'))),
    { initialValue: false },
  );
}
