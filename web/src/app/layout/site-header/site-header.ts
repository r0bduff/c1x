import { Component, ElementRef, signal, viewChild } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';

interface NavLink {
  label: string;
  path: string;
  fragment?: string;
}

/**
 * Site header (docs/design/SPEC.md, "Header"). Wide: "C1X" + pill link bar + orange call to action.
 * Narrow (< 900px): "C1X" + short call to action + menu button that opens a full-screen sheet.
 * Which one shows is pure CSS (a media query); this class only tracks scroll and the menu.
 */
@Component({
  selector: 'app-site-header',
  imports: [RouterLink, RouterLinkActive],
  templateUrl: './site-header.html',
  styleUrl: './site-header.css',
  host: {
    // Listen to window scroll without writing addEventListener/removeEventListener by hand.
    '(window:scroll)': 'onScroll()',
  },
})
export class SiteHeader {
  protected readonly links: NavLink[] = [
    { label: 'Home', path: '/' },
    { label: 'Plans', path: '/', fragment: 'plans' },
    { label: 'How it works', path: '/', fragment: 'how' },
    { label: 'About', path: '/', fragment: 'about' },
  ];

  /** True once the page is scrolled past ~80px: the logo and links fade away, the call to action stays. */
  protected readonly scrolledAway = signal(false);
  protected readonly menuOpen = signal(false);

  private readonly menu = viewChild.required<ElementRef<HTMLDialogElement>>('menu');

  protected onScroll(): void {
    this.scrolledAway.set(window.scrollY > 80);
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
