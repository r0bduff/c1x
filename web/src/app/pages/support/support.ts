import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CONTACTS } from '../fine-print/fine-print';

/** EP-Site-Shell/ST-07: how to reach Robert. Plain text page in the shared text-page frame; no form, no scripts. */
@Component({
  selector: 'app-support',
  imports: [RouterLink],
  templateUrl: './support.html',
  styleUrl: './support.css',
})
export class Support {
  protected readonly contacts = CONTACTS;
}
