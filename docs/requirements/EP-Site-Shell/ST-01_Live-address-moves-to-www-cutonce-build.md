# ST-01: The live site moves to www.cutonce.build

| Field | Value |
|---|---|
| Epic | EP-Site-Shell |
| Type | Story |
| Agent | Back end |
| Status | Tracked on the board |
| Depends on | none |
| Design refs | [decisions.md](decisions.md) SS-D2, SS-D9; `docs/deployment.md`; EP-Release-Pipeline `handoffs/homelab-agent.md` (how the UAT address was set up) |

## Intent
To make `www.cutonce.build` the live address of C1X, with the old and bare addresses sending visitors there, so the user finds the site at its real name and old shared links still work, because the brand is Cut Once and `c1x.duffhome.net` was only a placeholder.

## Definition of done
This story is complete when the site loads at `https://www.cutonce.build`, `cutonce.build` and `c1x.duffhome.net` forward to it, UAT still answers at `c1x-uat.duffhome.net`, and nothing in the repo that describes the live site still gives the old address.

## Verified when
1. `https://www.cutonce.build/` shows the site and `https://www.cutonce.build/api/v1/health` reports environment `Production` and the live version.
2. `https://cutonce.build/tote-wall?bays=3` and `https://c1x.duffhome.net/tote-wall?bays=3` both end up at `https://www.cutonce.build/tote-wall?bays=3`.
3. UAT at `c1x-uat.duffhome.net` still works behind its sign-in, and the next UAT deploy still passes the UAT checks.

## Requirements
1. Every statement in the repo of where the live site is changes from `c1x.duffhome.net` to `www.cutonce.build`: `.claude/story-stick.json` (production URL), `.claude/skills/ship-release/SKILL.md`, `.claude/agents/qa.md` (the "never touch production" line), `.github/workflows/publish.yml` (the summary line), `README.md`, `deploy/docker-compose.yml` (the comment about the tunnel route), `deploy/HANDOFF-uat.md` (its check that production is unchanged), `docs/qa/README.md` and `docs/design/brand/BRAND.md`. Search the repo for `c1x.duffhome.net` to find any others, and leave `c1x-uat.duffhome.net` alone.
2. Dated records keep the address they were written with. This story does not edit anything under `docs/requirements/` or `docs/adr/`, or `CLAUDE.md`: the build agent may not, and requirements Claude updates those in a separate requirements PR.
3. Write `deploy/HANDOFF-domain.md` for Robert and the homelab agent, in the style of `deploy/HANDOFF-uat.md`: what changes and why; the order of the steps (add the new hostname to the production tunnel first, check it, then add the redirects last); and a checklist with the exact command to run and the result to expect for each step. It covers: DNS for `www.cutonce.build` and the tunnel's public hostname `www.cutonce.build` → `http://app:8080`; a redirect from `cutonce.build` to `https://www.cutonce.build` and from `c1x.duffhome.net` to `https://www.cutonce.build`, each keeping path and query (301); **log retention:** Privacy says server logs are kept 60 days, so the homelab agent sets Docker log rotation and retention on the production VM (app and cloudflared containers) to match, and records how in the handoff; that the VM, the app image and the UAT stack do not change; and how to roll back (remove the redirects, the old hostname still serves).
4. The app and its configuration never name the live address, so no code change is expected. If the search finds one in `src/` or `web/`, change it to be relative where possible, and say so in the PR. (The old "Show us your build" form has an example link; ST-09 deletes that page, so it is left alone here.)
5. **Traffic stats (Robert, 2026-12-12).** Add Robert's two Umami tags (stats, then session recorder) to the `<head>` of `web/src/index.html`, exactly:
   `<script defer src="https://stats.cutonce.build/script.js" data-website-id="d867f973-c38c-414f-a4c8-f6733bcdd81a" data-domains="www.cutonce.build"></script>`
   `<script defer src="https://stats.cutonce.build/recorder.js" data-website-id="d867f973-c38c-414f-a4c8-f6733bcdd81a" data-domains="www.cutonce.build"></script>`
   It is the app's only page shell, so every page carries it. `data-domains` keeps UAT and local runs out of the stats. Add one web unit test that reads `web/src/index.html` and fails if either tag (its `src` and `data-website-id`) is missing. This is the one `web/` file this story changes.
6. Not in this story: the Cloudflare and DNS changes themselves (Robert and the homelab agent, from the handoff), canonical links, social previews and sitemap (0.11, 0.12), and email (already set up).

**Already done (2026-12-12):** Robert finished the cut-over before this story was built. `www.cutonce.build` serves production 0.3.1, and `cutonce.build` and `c1x.duffhome.net` answer 301 with path and query kept, so AC3 and AC4 are met. Requirements Claude checked them on 2026-12-12. The handoff still records the steps, for rollback and for the record.

## Assumptions
- Robert owns the `cutonce.build` zone in Cloudflare and Email Routing for it is already working.
- The production tunnel and VM stay as they are.

## Acceptance criteria
1. **ST-01.AC1** Given the repo after this story, when `c1x.duffhome.net` is searched for outside `docs/requirements/`, `docs/adr/`, `CLAUDE.md` and `web/` (and `c1x-uat.duffhome.net` is ignored), then nothing is found except in `deploy/HANDOFF-domain.md`, which must name the old address to describe the redirect (Robert, 2026-12-12); the search and its result are in the PR.
2. **ST-01.AC2** Given `deploy/HANDOFF-domain.md`, when read by someone who has not seen this story, then it lists the three hostnames, the order of steps, a command and expected result for each step, and the rollback.
3. **ST-01.AC3** Given the cut-over done, when `curl -s https://www.cutonce.build/api/v1/health` runs, then it answers 200 with `"environment":"Production"` and the live version (manual check by Robert or the homelab agent; result in the PR or the release record).
4. **ST-01.AC4** Given the redirects done, when `curl -sI "https://cutonce.build/tote-wall?bays=3"` and `curl -sI "https://c1x.duffhome.net/tote-wall?bays=3"` run, then each answers 301 with `location: https://www.cutonce.build/tote-wall?bays=3` (manual check).
5. **ST-01.AC5** Given `https://www.cutonce.build/` opened on a phone (375 × 812, touch) and on a desktop (1280 × 800), when the home page and the tote wall page load and a few links are followed, then every link stays on `www.cutonce.build` and nothing is blocked or broken (manual check, screenshots in the PR).
6. **ST-01.AC6** Given a UAT deploy after this story, when the UAT checks run, then they still pass against `c1x-uat.duffhome.net` (CI's *UAT stack starts* job is unchanged and green).
7. **ST-01.AC7** Given the production VM after the handoff, when its container log settings are read, then logs rotate and are removed after 60 days at most (manual check by the homelab agent; the setting is quoted in the handoff).
8. **ST-01.AC8** Given the built app, when any page's HTML `<head>` is read, then it holds both Umami tags from requirement 5, and the unit test from requirement 5 passes.

## Questions
(none — build agents add questions here and set the story to Blocked)

## Implementation notes
**Built.** The repo now names `www.cutonce.build` as the live address (story-stick config, ship-release and QA skills, publish workflow, README, compose comment, UAT handoff, QA README, BRAND.md, two mockups). `deploy/HANDOFF-domain.md` holds the cut-over steps, redirects, 60-day log retention and rollback. Both Umami tags are in the `<head>` of `web/src/index.html`, exactly as requirement 5 gives them.

**Decisions left open by the story.**
- The guard test is a Node test (`web/scripts/umami-tags.test.mjs`), next to the existing `no-raw-colours` check, rather than an Angular spec: it reads `index.html` as plain text and needs no browser. It is wired into `npm test` and `npm run api:test` (the one CI runs).
- No Subresource Integrity attribute on the tags: requirement 5 says "exactly", and Umami's script is not a fixed file.
- No code in `src/` or `web/` named the live address, so requirement 4 needed no change.

**Not done, by design.** The Cloudflare, DNS and log-rotation steps are Robert's and the homelab agent's (AC3, AC4, AC7, AC5 are manual checks). Robert's earlier edits to `CLAUDE.md` and the requirement files on this branch were left as they are.

**Tests.** AC8: `ST01_AC8_index_html_head_has_umami_script.js` and `…_recorder.js` (each checks the `src`, `data-website-id` and `data-domains`). AC1: search below. AC2, AC3, AC4, AC5, AC7: manual. AC6: no workflow or UAT file changed, so CI's *UAT stack starts* job is unaffected.

**AC1 search** (`c1x.duffhome.net` outside `docs/requirements/`, `docs/adr/`, `CLAUDE.md`, `web/`; `c1x-uat.duffhome.net` ignored): only `deploy/HANDOFF-domain.md`, which names it to describe the redirect.
