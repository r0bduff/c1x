# Revised site design: the boards 0.5.0 builds against

Copied 2026-12-15 from the revised site design Robert reviewed on Dec 14 (artifact `5rH5Xh56ivqDGAQ3xbSzvL`, "C1X site, revised copy"; his original design `X4R6zGv2VLnn5R5VvpAGrG` is untouched). These files are the **reference for layout, sizes and copy** of the 0.5.0 page cards. They are design-canvas files: the `{{…}}` holes and the `<script>` at the bottom are the canvas's own runtime, and the `/_blob/…` and `support.js` scripts aren't in the repo, so they don't open in a browser. Read them as HTML and script.

Rules when building from them:
- **Numbers come from the configure response, never from these files.** The boards compute sizes, prices and step text in their own script as a prototype. The page draws what the server sends (foundational decision 1). Where a board shows something the server doesn't send yet, the card says which field it will read and the section shows nothing until then (EP-Site-Shell decision SS-D26).
- **Tote wall wording on these boards is sample content.** Nothing tote-wall-specific goes into `web/` code.
- **Already built in 0.4.0, so not copied:** Plans, About, Header, Footer, 404. Their built pages are the reference now.
- **One paid plan stands for all 13.** `PowerToolWall*` is the paid plan template: the product page before buying (`PowerToolWall.dc.html`), the plan after buying (`…Plan`) and the build guide after buying (`…Build`). The other 12 boards differ only in their content.
- **Not built:** the Save button (build records come after 1.0) and "Fit to my space" (fit-within suggestions come after 1.0), though both are drawn on the Plan board.

| Board | File | Built by (0.5.0) |
|---|---|---|
| Plan, tote wall | `Plan.dc.html`, `PlanPhone.dc.html` | EP-Plan-Page CR-10 to CR-13; Watch it build: EP-Model-Viewer CR-16 (`planwatch.js`) |
| Product page, paid plan | `PowerToolWall*.dc.html` (`paidwatch.js`) | EP-Plan-Page CR-14; build guide after buying: EP-Builds-and-Guide ST-01, ST-02 |
| Build guide, tote wall | `Build.dc.html`, `BuildPhone.dc.html` | EP-Builds-and-Guide ST-01, ST-02 |
| Step player, desktop and phone on a stand | `StepPlayer.dc.html`, `StepPlayerPhone.dc.html` | EP-Builds-and-Guide ST-03, ST-04 |
| Story stick, prints at full size on US Letter | `StoryStick.dc.html` | EP-Builds-and-Guide ST-05 |
| Legal, Privacy | `Legal*.dc.html`, `Privacy*.dc.html` | EP-Site-Shell CR-14 |
| Resend my unlock link, Corrections | `Resend*.dc.html`, `Corrections*.dc.html` | EP-Site-Shell CR-14 |
| Confirm your email, Get my plans back (`Resend`), unlock email | `Confirm*.dc.html`, `Resend*.dc.html`, `UnlockEmail.dc.html` (copied from "C1X site, revised" 2026-12-19) | 0.6.0: EP-Paid-Plans ST-08 (pages), ST-04 (email) |
| Save your build (free plan's email step) | `EmailGate*.dc.html` | 0.6.0: EP-Paid-Plans ST-10 |
| Support form, Legal and privacy, footer | `Support*.dc.html`, `Legal*.dc.html`, `Footer.dc.html` | 0.6.0: EP-Paid-Plans ST-05 (Privacy and Corrections boards are retired, PA-D24) |
| All plans with the My plans row | `Plans*.dc.html` | 0.6.0: EP-Paid-Plans ST-08 |
| Home | `Home.dc.html`, `HomePhone.dc.html` | Built in 0.4.0; Watch it build: CR-16; the cutting diagram figure: EP-Builds-and-Guide ST-01 |

The look (tokens, components, garage mode) is in [`../system/DESIGN-SYSTEM.md`](../system/DESIGN-SYSTEM.md).
