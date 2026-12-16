import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';

/** Privacy moved to its own page (EP-Site-Shell/CR-14): a shared `/legal#privacy` or `/legal#privacy-h` opens `/privacy`. */
export const oldPrivacyLink: CanActivateFn = (route) =>
  route.fragment?.startsWith('privacy') ? inject(Router).createUrlTree(['/privacy']) : true;
