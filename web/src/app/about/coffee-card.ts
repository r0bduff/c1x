import { Component } from '@angular/core';
import { TIP_URL } from './tip-url';

/** EP-Home-and-About/ST-02: the charcoal coffee card. Its own piece so the Home page can reuse it (ST-06). */
@Component({
  selector: 'app-coffee-card',
  templateUrl: './coffee-card.html',
  styleUrl: './coffee-card.css',
})
export class CoffeeCard {
  protected readonly tipUrl = TIP_URL;
}
