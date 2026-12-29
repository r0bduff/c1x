# DF-013: Before buying, Watch it build shows about one step

| Field | Value |
|---|---|
| Status | Fixed |
| Severity | Major |
| Found in | live |
| Found in build | 0.7.0 |
| Fixed in build | pending UAT |
| Found by | Robert |
| Golden case that should have caught it | none: preview rule, covered by tests (see Fix notes) |

## Steps to reproduce
1. On a device that hasn't bought it, open the File cabinet workbench plan page.
2. Press Watch it build.

## Expected
The whole assembly plays smoothly, each step with its name (Robert, 2026-12-28).

## Actual
The base frame appears without moving, the feet turn in, and play ends. The Power tool shelf played 6 of its assembly steps and jumped over the rest.

## Fix notes
The preview only kept the pictures a plan marked as given away (two on the workbench). It now keeps the picture of every step that puts a part on, still without words, marks or props, and play starts from an empty page so the first parts fly in like the rest (PA-D4, PA-D5).

Tests: `BeforeItIsPurchasedOnlyTheAssemblyShows`, `BeforeItIsPurchasedNothingIsMeasured`, `APlanNotBoughtYetGetsNoCuttingPicturesAndNoWords`, e2e `PE40`.
