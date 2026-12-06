import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PartsViewer } from '../../viewer/parts-viewer';
import { demoToteWallBoxes } from '../../viewer/demo-tote-wall';

interface ShopItem {
  letter: string;
  title: string;
  text: string;
}

/** Home page (docs/design/SPEC.md, "Home"). Mockup: docs/design/mockups/home.mockup.html. */
@Component({
  selector: 'app-home',
  imports: [RouterLink, PartsViewer],
  templateUrl: './home.html',
  styleUrl: './home.css',
})
export class Home {
  // TEMPORARY: demo geometry until the configure endpoint exists (see demo-tote-wall.ts).
  protected readonly featured = demoToteWallBoxes();

  protected readonly shopItems: ShopItem[] = [
    {
      letter: 'A',
      title: 'Cut list',
      text: 'Every board, every length, to the nearest 1/16 in. Grouped so you make each saw setting once.',
    },
    { letter: 'B', title: 'Shopping list', text: 'How many 2x4s to buy at the lengths your store stocks.' },
    { letter: 'C', title: 'Build steps', text: 'Numbered assembly steps that match the model, part for part.' },
    { letter: 'D', title: 'Share link', text: 'Your settings live in the URL. Send it and they get your exact build.' },
  ];
}
