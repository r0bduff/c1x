# CR-24: The plans list holds only live plans, with the facts the cards show (→ CR-17)

| Field | Value |
|---|---|
| Epic | EP-Plan-Engine |
| Type | Change request → CR-17 (built, merged into release/0.4.0 in #199) |
| Agent | Back end |
| Status | Tracked on the board |
| Release | 0.4.0 |
| Depends on | nothing new |
| Design refs | Revised design "C1X site, revised" (artifact `5rH5Xh56ivqDGAQ3xbSzvL`), boards `Plans`, `Home`; EP-Home-and-About HA-D12, HA-D16 |

## Intent
To have the plans list return only plans a visitor can open, each with its area, price, skill and time, so the user never sees a plan that isn't there and can compare plans on their cards, because Robert's rule is that every plan the site shows is live, on every page.

## What changes
CR-17 added announced plans (status `coming`, listed but not configurable) and a one-line summary. This change:
- leaves every plan whose status isn't `live` off `GET /api/v1/plans`. Announced plans stay registered, and their detail and configure still answer 404 exactly as for an unknown id (CR-17 Requirement 3, unchanged);
- adds four facts to a plan's identity and to the list and detail: `area`, `price`, `skill` and `time`;
- renames the tote wall "Tote storage wall" and gives it the revised design's blurb.

## Definition of done
This change is complete when the list returns only the tote wall today, with its area, price, skill and time, and the catalog refuses a plan at startup whose new facts are missing or inconsistent.

## Verified when
1. `GET /api/v1/plans` returns one plan: `tote-wall`, "Tote storage wall", area `garage-and-home`, price null, skill "Beginner", time "One weekend".
2. `GET /api/v1/plans/drill-battery-wall` still answers 404, and that id is not in the list.
3. Registering a paid plan with no price stops the app at startup with a clear message.

## Requirements
1. **Live only.** The list returns plans whose status is `live`, sorted by `position` as now. Nothing else about announced plans changes. EP-Plan-Engine CR-20 (drafted for 0.5) builds on this when it locks paid plans.
2. **Area.** A plan's identity gains a required `area`, one of `garage-and-home`, `workshop`, `garden-and-yard` (an enum in Core, serialised as those strings). Its display name ("Garage and home", "Workshop", "Garden and yard") is the front end's to show. `Category` stays as it is.
3. **Price.** A required-when-paid `price` in whole US dollars: a free plan (`access: free`) has none (null in the API); a paid plan has one from 1 to 999. The catalog refuses a free plan with a price or a paid plan without one.
4. **Skill.** A required `skill`, one of `beginner`, `beginner-plus`, `intermediate` (enum, shown as "Beginner", "Beginner+", "Intermediate"). The API sends both the value and its display text.
5. **Time.** A required `time`: one plain-text phrase, 1 to 40 characters, such as "One weekend".
6. **Tote wall.** Name "Tote storage wall"; summary "Wall shelving for 27-gallon storage totes that pull out on rails, built for your wall and ceiling."; area `garage-and-home`; access free, no price; skill `beginner`; time "One weekend". The two announced plans take the revised design's names and facts and become paid, so they're ready when they go live: `drill-battery-wall` "Power tool and battery wall", area `garage-and-home`, access paid, $10, `beginner-plus`, "One day"; `file-cabinet-workbench` "File cabinet workbench", area `workshop`, access paid, $15, `beginner-plus`, "One to two weekends". Their summaries become the design's blurbs ("Drills hang by the handle, with chargers and spare batteries on a shelf above." and "Old desk cabinets become a shop counter, with a miter saw station if you want one."). They stay off the list (Requirement 1).
7. **API.** List items and plan detail gain `area`, `price`, `skill`, `skillText` and `time`; the OpenAPI document and generated client follow. Nothing else changes shape.
8. Not in this story: paying, locking or hiding paid plans (CR-20, 0.5), showing the facts (EP-Home-and-About CR-07, ST-03).

## Assumptions
- Changing the tote wall's display name and summary changes no golden case: they check parts, sizes and steps, not the name. Tests that assert the old name are updated.

## Acceptance criteria
1. **CR-24.AC1** Given the catalog as registered, when `GET /api/v1/plans` is called, then it returns exactly one item, `tote-wall`, with name "Tote storage wall", the new summary, area `garage-and-home`, price null, skill `beginner` with text "Beginner", and time "One weekend".
2. **CR-24.AC2** Given `drill-battery-wall` and `file-cabinet-workbench`, then neither is in the list, and `GET /plans/{id}` and `POST /plans/{id}/configure` for each answer the same 404 problem as an unknown id.
3. **CR-24.AC3** Given a test catalog with a live paid plan priced 10 and a live free plan, then the list returns both by position, the paid one with price 10 and the free one with null.
4. **CR-24.AC4** Given a test catalog holding a paid plan with no price, a free plan with a price, a price of 0 or 1000, or a time of 41 characters, then building the catalog fails with a message naming the plan and the problem.
5. **CR-24.AC5** Given `GET /api/v1/plans/tote-wall`, then the detail carries the same five new fields; the OpenAPI document lists them and the generated client compiles.
6. **CR-24.AC6** All existing golden cases and API tests pass, with only the name and summary assertions updated.

## Questions
(none — build agents add questions here and comment on the card)

## Implementation notes
**Built.** The plans list now returns only plans whose status is live, by position. Announced plans stay registered (so the catalog still checks them), but they are left off the list, and their detail and configure still answer 404 like any unknown id. A plan's identity gains `Area` and `Skill` (enums in Core, sent as `garage-and-home`… and `beginner`, `beginner-plus`, `intermediate`), `Price` (whole dollars, null for free) and `Time` (1 to 40 characters). The list and detail send `area`, `price`, `skill`, `skillText` and `time`. The catalog refuses at startup a free plan with a price, a paid plan with no price or a price outside 1 to 999, a blank or over-long time, and an area or skill outside the lists, each message starting with the plan's id. The tote wall is "Tote storage wall" with the new blurb, beginner, "One weekend". The two announced plans take the design's names, blurbs, areas, prices ($10, $15), skills and times, and are paid.

**Decisions left open by the story.**
- Announced plans keep category "Storage" (the story didn't change it).
- The skill display text ("Beginner", "Beginner+", "Intermediate") lives in the API's `DisplayText`, next to the other display text, not in Core.

**Outside the back end (needed to keep the web checks green).** Regenerated `web/src/app/api/` (`openapi.json`, `schema.ts`). Added the five new fields to the typed samples in five web spec files and to `web/src/testing/fixtures/plans.json`; updated `tote-wall-plan.json` by hand to what the endpoint now returns (the fixture test confirms it matches). Web and browser tests that asserted the old name "Tote Wall" (and the home button text built from it) now say "Tote storage wall". No web code changed.

**Tests.** `AnnouncedPlanTests` (core): AC1 (live only; a registered plan still "coming" is also left off), AC3 (paid priced 10 and free with none, by position), AC4 (paid with no price, free with a price, 0 and 1000 fail, 1 and 999 pass, blank time, 40 ok and 41 fails, area/skill outside the lists). `AnnouncedPlansApiTests` (real registrations): AC1 (one item with every fact), AC2 (not in the list; detail and configure 404 like an unknown id), AC5 (detail carries the same facts). AC5's OpenAPI and client part: the regenerated client compiles in the web build. AC6: all 830 core, 107 API tests pass; only name and summary assertions changed.
