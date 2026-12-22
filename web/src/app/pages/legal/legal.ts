import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { formatMoney } from '../../core/format-money';
import { HealthService } from '../../core/health.service';
import { DraftSection } from '../../drafts/draft-section';
import { ContactSection, LAST_UPDATED } from '../fine-print/fine-print';

/**
 * Legal page: Safety and Terms, plus Paid plans, Store links and Email as draft sections (EP-Site-Shell/ST-06,
 * CR-14, SS-D18). Privacy has its own page. The frame styles are in styles.css.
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
}
