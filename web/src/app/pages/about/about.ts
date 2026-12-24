import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { PlansService } from '../../core/plans.service';

/** EP-Home-and-About/ST-02: Robert's story and the support address. */
@Component({
  selector: 'app-about',
  imports: [RouterLink],
  templateUrl: './about.html',
  styleUrl: './about.css',
})
export class About {
  /** The words stay; they are a link while there is an offer (EP-Site-Shell/ST-19 Req 6, 7). */
  protected readonly offer = toSignal(inject(PlansService).offer$, { initialValue: false });
}
