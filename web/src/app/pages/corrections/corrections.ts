import { DatePipe } from '@angular/common';
import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { DraftSection } from '../../drafts/draft-section';
import { correctionsSample, newestFirst } from '../../drafts/samples/corrections';

/**
 * Plan corrections (EP-Site-Shell/CR-14): a draft page (SS-D18, route guarded by `draftRoute`) listing corrections
 * by plan, newest first. Nothing supplies the real list yet, so the draft section draws the sample.
 */
@Component({
  selector: 'app-corrections',
  imports: [DatePipe, DraftSection, RouterLink],
  templateUrl: './corrections.html',
  styleUrl: './corrections.css',
})
export class Corrections {
  protected readonly sample = correctionsSample;
  protected readonly newestFirst = newestFirst;
}
