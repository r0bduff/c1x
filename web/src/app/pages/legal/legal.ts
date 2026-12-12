import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

/** The one place the effective date lives. Set it to the day 0.4.0 goes live (ST-06 requirement 2). */
const EFFECTIVE = 'December 12, 2026';

/** Legal page: Safety, Terms and Privacy on one page (EP-Site-Shell/ST-06). The frame styles are in styles.css. */
@Component({
  selector: 'app-legal',
  imports: [RouterLink], // a bare href="#x" would resolve against <base href="/"> and leave the page
  templateUrl: './legal.html',
  styleUrl: './legal.css',
})
export class Legal {
  protected readonly effective = EFFECTIVE;
}
