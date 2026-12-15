import { Component } from '@angular/core';
import { CoffeeCard } from '../../about/coffee-card';

/** EP-Home-and-About/ST-02: Robert's story, the coffee card and the support address. */
@Component({
  selector: 'app-about',
  imports: [CoffeeCard],
  templateUrl: './about.html',
  styleUrl: './about.css',
})
export class About {}
