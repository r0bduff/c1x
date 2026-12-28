# ST-03: Home and About in the ink look

| Field | Value |
|---|---|
| Epic | EP-Ink-Look |
| Type | Story (replaces EP-Home-and-About ST-02 and ST-04 to ST-06 where they differ) |
| Agent | Front end |
| Size | L |
| Release | 0.7.0 |
| Status | Built first, written after (#562); tracked on the board |
| Depends on | ST-01, ST-02 (the plan list it ends on) |
| Design refs | SS-D27, HA-D20; the redesign mockup's Home and About boards |

## Intent
To make Home one scroll through one ink-drawn tote wall that ends on every plan on the site, and to let About's words sit beside the wall going together, so a visitor coming from an ad sees what the site does and lands on a plan.

## Definition of done
This story is complete when Home tells the tote wall's story and ends on every listed plan, named, priced and linked, and About shows the wall going together beside its words.

## Verified when
1. On UAT, scrolling Home shows the wall change size, come apart into its parts laid flat with counts, go back together, then step back to every plan on the site.
2. On production while only the free plan is listed, Home stops before the plans and names no price.
3. About keeps its words, with the tote wall going together beside them as you read.

## Requirements
1. **Home** is one scroll through one ink-drawn tote wall: it changes size, comes apart into its parts laid flat with counts, goes back together, then steps back to every plan on the site sliding along the wall, each named, priced and linked. A down button goes slide by slide.
2. **Everything from the server.** Every part and size comes from the engine; every name and price from the plans list. Home draws the other plans with the same code as the build page's step player (EP-Drawn-Plans ST-02).
3. **One plan listed.** With only the free plan listed, the story ends on it, with no price and nothing to slide.
4. **About** keeps its words. The tote wall goes together beside them as you read (above them on a phone), in the build guide's order.
5. **Without 3D,** both pages show pictures with the same words and links. **With reduced motion,** nothing plays by itself.
6. **Removed** from Home: the opener with its drag handle (HA-D14), Watch it build, How it works with FIG_01 and FIG_02, the cards, the About teaser and the offer card. From About: the blank photo spot (HA-D11). The reduced-motion check for Watch it build moves to the plan page.
7. Not in this story: the plan and build pages, which keep their layout.

## Assumptions
- ST-01's styles and header are in place.
- The tote wall's configure answer gives every part and its letter (EP-Tote-Wall).

## Acceptance criteria
1. **ST-03.AC1** Given Home with four plans listed, then it opens on the wall and the words, and scrolling reaches every plan, each with its name, price and link.
2. **ST-03.AC2** Given one plan listed, then the story ends on it, with no price and nothing to slide.
3. **ST-03.AC3** Given the down button, then it moves one slide at a time.
4. **ST-03.AC4** Given no 3D, then Home and About show the same words with pictures and links.
5. **ST-03.AC5** Given About at 1280 wide, then the wall is drawn beside the words and stays while they pass; at 375, above them.
6. **ST-03.AC6** Given reduced motion, then nothing on Home or About plays by itself.

## Questions
(none)

## Implementation notes
Built in #562 from the redesign mockup, before this story was written. Checks: `home.spec.ts` (HA_D20 tests: AC1 to AC4), `about.spec.ts` (HA_D20 tests: AC4, AC5), `plan-loop.spec.ts` (the slides), and the unit tests in `home.spec.ts` and `about.spec.ts`. AC6 has no browser test of its own on About; it is a manual check in UAT. Removed: `home-explainer.spec.ts`, `home-plans.spec.ts` and the tests of the old opener and cards.

**Dev notes from the build**
- Home builds the other plans' drawings one after another while you scroll; the last slide waits for all of them. Not measured on a real phone.
- The 3D viewer still has its Home-only options (the `hero` look and the drag handle's anchor). Nothing uses the anchor now.
