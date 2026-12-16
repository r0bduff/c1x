import { Component, signal } from '@angular/core';
import { RouterLink } from '@angular/router';

/**
 * Resend my unlock link (EP-Site-Shell/CR-14): a draft page (SS-D18, route guarded by `draftRoute`). Pressing the
 * button only shows the confirmation; nothing is sent. The 0.7.0 resend card posts the address and removes the flag.
 */
@Component({
  selector: 'app-resend',
  imports: [RouterLink],
  templateUrl: './resend.html',
  styleUrl: './resend.css',
})
export class Resend {
  protected readonly sent = signal(false);

  protected send(event: Event): void {
    event.preventDefault(); // the form's own validation has already run
    this.sent.set(true);
  }
}
