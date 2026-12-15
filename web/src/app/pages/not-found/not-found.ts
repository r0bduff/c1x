import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';

/**
 * "Page not found" (EP-Site-Shell/ST-08). Rendered by the `**` route, and by the plan page when it has no
 * such plan (EP-Plan-Page), so it takes no inputs and makes no API call.
 */
@Component({
  selector: 'app-not-found',
  imports: [RouterLink],
  templateUrl: './not-found.html',
  styleUrl: './not-found.css',
})
export class NotFound {}
