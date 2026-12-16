import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { DraftSection } from '../../drafts/draft-section';
import { ContactSection, LAST_UPDATED } from '../fine-print/fine-print';

/**
 * Privacy page (EP-Site-Shell/CR-14): what C1X collects and which services it uses. The paragraphs about email
 * addresses, saved builds, payments and store links are draft sections (SS-D18): UAT only, until those features exist.
 */
@Component({
  selector: 'app-privacy',
  imports: [RouterLink, DraftSection, ContactSection],
  templateUrl: './privacy.html',
  styleUrl: './privacy.css',
})
export class Privacy {
  protected readonly updated = LAST_UPDATED;
}
