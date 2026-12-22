import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CONTACTS } from '../fine-print/fine-print';
import { SupportForm } from './support-form';

/** EP-Site-Shell/ST-07: how to reach Robert, in the shared text-page frame, with EP-Paid-Plans/ST-05's form. */
@Component({
  selector: 'app-support',
  imports: [RouterLink, SupportForm],
  templateUrl: './support.html',
  styleUrl: './support.css',
})
export class Support {
  protected readonly contacts = CONTACTS;
}
