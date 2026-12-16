import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TIP_URL } from './tip-url';

/** EP-Home-and-About/ST-02: the charcoal coffee card. Its own piece so the Home page can reuse it (ST-06). */
@Component({
  selector: 'app-coffee-card',
  imports: [RouterLink],
  templateUrl: './coffee-card.html',
  styleUrl: './coffee-card.css',
})
export class CoffeeCard {
  /** `home`: a level-3 heading and a button that always shows and goes to /about#coffee (ST-06). */
  readonly form = input<'about' | 'home'>('about');
  protected readonly tipUrl = TIP_URL;
}
