import { Component, ElementRef, inject, signal, viewChild } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { IsActiveMatchOptions, NavigationEnd, Router, RouterLink, RouterLinkActive } from '@angular/router';
import { filter, map } from 'rxjs';

interface NavLink {
  label: string;
  path: string;
  fragment?: string;
  /** Shown in the phone menu too? (The phone menu has no "Home": the logo does that job.) */
  inMenu: boolean;
}

/**
 * Site header (docs/design/SPEC.md, "Site header"). Saw-blade logo top-left; links top-right in a pill bar.
 * Phones get a "Menu" pill that opens a full-screen sheet instead. Wide vs narrow is pure CSS (900px).
 * On the home page the link bar is fixed (always visible); elsewhere it scrolls away with the page.
 */
@Component({
  selector: 'app-site-header',
  imports: [RouterLink, RouterLinkActive],
  templateUrl: './site-header.html',
  styleUrl: './site-header.css',
})
export class SiteHeader {
  private readonly router = inject(Router);

  /** Match the path only: /tote-wall?bays=6&rows=5 still highlights Plans, /share?link=... still highlights Share. */
  protected readonly activeOptions: IsActiveMatchOptions = {
    paths: 'exact',
    queryParams: 'ignored',
    fragment: 'ignored',
    matrixParams: 'exact',
  };

  protected readonly links: NavLink[] = [
    { label: 'Home', path: '/', inMenu: false },
    { label: 'Plans', path: '/tote-wall', inMenu: true },
    { label: 'How it works', path: '/', fragment: 'how', inMenu: true },
    { label: 'Show us your build', path: '/share', inMenu: true },
    { label: 'About', path: '/', fragment: 'about-c1x', inMenu: true },
  ];
  protected readonly menuLinks = this.links.filter((l) => l.inMenu);

  /**
   * True on the home page. toSignal turns the router's stream of navigation events into a signal
   * the template can read; it re-checks the URL after every completed navigation.
   */
  protected readonly onHome = toSignal(
    this.router.events.pipe(
      filter((e) => e instanceof NavigationEnd),
      map(() => this.isHomeUrl()),
    ),
    { initialValue: this.isHomeUrl() },
  );

  protected readonly menuOpen = signal(false);
  private readonly menu = viewChild.required<ElementRef<HTMLDialogElement>>('menu');

  private isHomeUrl(): boolean {
    return this.router.url.split(/[?#]/)[0] === '/';
  }

  // <dialog>.showModal() gives us a focus trap, Escape-to-close and an inert page behind it, built in.
  protected openMenu(): void {
    this.menu().nativeElement.showModal();
    this.menuOpen.set(true);
    document.body.style.overflow = 'hidden'; // lock page scroll behind the sheet
  }

  protected closeMenu(): void {
    this.menu().nativeElement.close();
  }

  /** Runs however the dialog closed: close button, a link, or the Escape key. */
  protected onMenuClosed(): void {
    this.menuOpen.set(false);
    document.body.style.overflow = '';
  }
}
