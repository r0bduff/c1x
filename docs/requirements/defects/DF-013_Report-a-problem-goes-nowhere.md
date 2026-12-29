# DF-013: "Report a problem with this step" goes nowhere

| Field | Value |
|---|---|
| Status | Open |
| Severity | Major |
| Found in | EP-Builds-and-Guide/ST-02 |
| Found in build | 0.7.0 (live) |
| Fixed in build | pending UAT |
| Found by | Robert |
| Golden case that should have caught it | none: page behaviour, covered by tests (see Fix notes) |
| Card fields | Front end · Sonnet · Size XS · Release 0.7.1 |

## Steps to reproduce
1. On a computer with no mail app set to open email links, open a plan's build page.
2. Open "All steps" and press "Report a problem with step 13".

## Expected
A way to send the report.

## Actual
Nothing happens: the link is a `mailto:`.

## Fix notes
Both report links now open `/support?message=…` in a new tab, with the plan, step and page address in the message (Robert, 2026-12-28). "Send a photo" stays an email link: the form takes no files.

Tests: `ST02_AC4` (build.spec, build-steps e2e), `DF013` (support-form.spec).
