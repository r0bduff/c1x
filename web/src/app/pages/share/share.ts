import { NgTemplateOutlet } from '@angular/common';
import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';

interface Photo {
  file: File;
  /** Object URL for the preview, or null if the browser can't show it (e.g. HEIC outside Safari). */
  url: string | null;
}

const MAX_PHOTOS = 3;
const PHOTO_TYPES = ['image/jpeg', 'image/png', 'image/heic', 'image/heif'];

/** " · 3 × 4" from a build link like c1x.duffhome.net/tote-wall?bays=3&rows=4 (params in any order), else ''. */
function buildSize(link: string): string {
  try {
    const params = new URL(/^https?:\/\//i.test(link) ? link : `https://${link}`).searchParams;
    const bays = params.get('bays');
    const rows = params.get('rows');
    return bays && rows && /^\d+$/.test(bays) && /^\d+$/.test(rows) ? ` · ${bays} × ${rows}` : '';
  } catch {
    return ''; // not a URL yet (still typing, or something else pasted)
  }
}

/**
 * "Show us your build" (docs/design/SPEC.md; mockup: share-your-build.mockup.html).
 * FRONT END ONLY: there's no backend yet, so submitting validates and then says nothing was sent.
 * Launch plan from the spec: email each submission to Robert for manual approval; never publish automatically.
 */
@Component({
  selector: 'app-share',
  imports: [ReactiveFormsModule, NgTemplateOutlet],
  templateUrl: './share.html',
  styleUrl: './share.css',
})
export class Share {
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly route = inject(ActivatedRoute);

  protected readonly plans = [{ id: 'tote-wall', name: 'Tote Wall' }];

  /** The form's fields and their rules. Validators.requiredTrue = a checkbox that must be ticked. */
  protected readonly form = this.fb.group({
    plan: ['tote-wall', Validators.required],
    link: [this.route.snapshot.queryParamMap.get('link') ?? ''],
    rating: [0, Validators.min(1)],
    story: ['', Validators.required],
    name: ['', Validators.required],
    place: [''],
    email: ['', [Validators.required, Validators.email]],
    handle: [''],
    ownPhotos: [false, Validators.requiredTrue],
    consent: [false, Validators.requiredTrue],
    newsletter: [false],
  });

  /** Live values for the "How it will look" preview card. */
  private readonly values = toSignal(this.form.valueChanges, { initialValue: this.form.getRawValue() });
  protected readonly previewRating = computed(() => this.values().rating ?? 0);
  protected readonly previewQuote = computed(() => this.values().story?.trim() || '[Your words about the build]');
  protected readonly previewName = computed(() => this.values().name?.trim() || '[First name L.]');
  protected readonly previewSize = computed(() => buildSize(this.values().link ?? ''));
  protected readonly planName = computed(
    () => this.plans.find((p) => p.id === this.values().plan)?.name ?? 'Tote Wall',
  );

  protected readonly photos = signal<Photo[]>([]);
  protected readonly photoError = signal('');
  protected readonly submitted = signal(false);
  protected readonly sent = signal(false);
  protected readonly stars = [1, 2, 3, 4, 5];

  constructor() {
    inject(DestroyRef).onDestroy(() => this.photos().forEach((p) => p.url && URL.revokeObjectURL(p.url)));
    // Arriving again with a new ?link= (same page, so the same component) refills the field.
    this.route.queryParamMap.pipe(takeUntilDestroyed()).subscribe((query) => {
      const link = query.get('link');
      if (link !== null && link !== this.form.controls.link.value) this.form.controls.link.setValue(link);
    });
  }

  protected setRating(n: number): void {
    this.form.controls.rating.setValue(n);
    this.form.controls.rating.markAsTouched();
  }

  protected onFilesChosen(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.addPhotos(Array.from(input.files ?? []));
    input.value = ''; // so choosing the same file again still fires a change
  }

  protected onDrop(event: DragEvent): void {
    event.preventDefault();
    this.addPhotos(Array.from(event.dataTransfer?.files ?? []));
  }

  protected removePhoto(index: number): void {
    const photo = this.photos()[index];
    if (photo.url) URL.revokeObjectURL(photo.url);
    this.photos.update((list) => list.filter((_, i) => i !== index));
  }

  private addPhotos(files: File[]): void {
    const images = files.filter((f) => PHOTO_TYPES.includes(f.type) || /\.hei[cf]$/i.test(f.name));
    const room = MAX_PHOTOS - this.photos().length;
    const problems: string[] = [];
    if (images.length < files.length) problems.push('Only JPG, PNG or HEIC photos can be added.');
    if (images.length > room) problems.push(`Up to ${MAX_PHOTOS} photos. The extras weren't added.`);
    this.photoError.set(problems.join(' '));
    const added = images.slice(0, Math.max(room, 0)).map((file) => ({
      file,
      url: file.type === 'image/jpeg' || file.type === 'image/png' ? URL.createObjectURL(file) : null,
    }));
    this.photos.update((list) => [...list, ...added]);
  }

  /** True when a field should show its error: it's invalid and the person has left it or tried to submit. */
  protected showError(name: keyof typeof this.form.controls): boolean {
    const control = this.form.controls[name];
    return control.invalid && (control.touched || this.submitted());
  }

  protected onSubmit(): void {
    this.submitted.set(true);
    this.form.markAllAsTouched();
    if (this.form.invalid || this.photos().length === 0) return;
    // TODO: send to the API once a submission endpoint exists (multipart upload + email to Robert).
    this.sent.set(true);
  }
}
