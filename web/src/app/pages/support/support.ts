import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

/** EP-Site-Shell/ST-07: how to reach Robert. Plain text page in the shared text-page frame; no form, no scripts. */
@Component({
  selector: 'app-support',
  imports: [RouterLink],
  templateUrl: './support.html',
  styleUrl: './support.css',
})
export class Support {
  protected readonly contacts = [
    { address: 'support@cutonce.build', purpose: 'Questions, something wrong in a plan, or a bug' },
    { address: 'robert@cutonce.build', purpose: 'Feedback, ideas for plans, or anything personal' },
    { address: 'info@cutonce.build', purpose: 'General and business questions' },
  ];
}
