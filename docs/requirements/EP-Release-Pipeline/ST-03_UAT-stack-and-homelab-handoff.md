# ST-03: UAT stack and homelab handoff

| Field | Value |
|---|---|
| Epic | EP-Release-Pipeline |
| Type | Story |
| Agent | Back end (repo side); homelab agent (VM side, from the handoff) |
| Status | Tracked in [epic.md](epic.md) only |
| Depends on | ST-01 |
| Design refs | [decisions.md](decisions.md) RP-D14–RP-D17, RP-D19, RP-D21; CLAUDE.md §7 |

## Intent
To define the UAT stack and hand the VM work to the homelab agent in one clear note, so Robert gets a private, separate copy of the site to test releases on, because the homelab agent owns the VM and needs exact, self-contained instructions.

## Definition of done
This story is complete when the repo has a UAT compose file and a handoff note that the homelab agent can follow without asking questions, and (at Gate RP-G1) `c1x-uat.duffhome.net` serves the UAT image behind Cloudflare Access.

## Verified when
1. `deploy/docker-compose.uat.yml` starts an app and database that share nothing with the production stack.
2. The handoff note lists every VM, tunnel and Cloudflare step, with how to check each.
3. At RP-G1, opening the UAT address asks for an email code, and the health endpoint shows a `-rc.` version and environment `UAT`.

## Requirements
1. **`deploy/docker-compose.uat.yml`**, a separate compose project (`name: c1x-uat`):
   - app image `ghcr.io/r0bduff/c1x-app:uat`, `ASPNETCORE_ENVIRONMENT=UAT`;
   - its own Postgres service and named volume;
   - its own network;
   - its own `cloudflared` connector using a UAT tunnel token;
   - secrets from its own `.env` (`UAT_POSTGRES_PASSWORD`, `UAT_TUNNEL_TOKEN`), with `deploy/.env.uat.example`.
   - No ports published to the host. Resource limits: app 512 MB, database 256 MB.
2. **Handoff note** `deploy/HANDOFF-uat.md` for the homelab agent. Phase A of the homelab work (headroom, `/opt/c1x-uat`, the `c1x-uat` tunnel, the Access application and service token, the `.env` secrets) is handed off early from [handoffs/homelab-agent.md](handoffs/homelab-agent.md); this note is **Phase B** and must use the same names (`/opt/c1x-uat`, tunnel `c1x-uat`, `UAT_TUNNEL_TOKEN`, `UAT_POSTGRES_PASSWORD`, service token `c1x-qa-agent`). It covers:
   1. Where the UAT stack lives on the VM (alongside `/opt/c1x`, e.g. `/opt/c1x-uat`) and that it must not join the production network or mount its volume.
   2. A second Cloudflare Tunnel (or a second connector) routing `c1x-uat.duffhome.net` → the UAT app.
   3. A **Cloudflare Access** application for `c1x-uat.duffhome.net`: allow Robert's email by one-time code, and allow a service token named `c1x-qa-agent` (Service Auth). Hand the token's client id and secret to Robert directly; never write them in the repo or a log.
   4. Add the `uat` image to the existing update timer (same 5-minute pull), restarting only the UAT stack.
   5. A documented reset command that stops the UAT app, deletes the UAT database volume and starts the stack again (migrations reseed it), plus a guard so it can't touch the production volume.
   6. The VM's memory and disk headroom before and after (expect roughly +0.5 GB RAM), and what to do if it's tight.
   7. A checklist of checks, each with its expected result (including that the UAT app can't resolve or reach the production database host).
3. Update `HOMELAB-c1x-infra.md` references in CLAUDE.md §7 to mention the UAT stack and the handoff note.
4. Not in this story: changing the VM (the homelab agent does that from the note), the workflows (ST-02).

## Assumptions
- The VM, its update timer and the production tunnel exist as described in CLAUDE.md §7 and the releasing section of the requirements README.
- Cloudflare Access's free plan covers one user and one service token.
- ST-01 is done, so the UAT image reports environment `UAT`.

## Acceptance criteria
1. **ST-03.AC1** `docker compose -f deploy/docker-compose.uat.yml config` validates, and the resulting project shares no network or volume name with `deploy/docker-compose.yml`.
2. **ST-03.AC2** Locally, the UAT compose (with a local image and without `cloudflared`) starts, runs migrations into its own database and reports `environment: UAT` from the health endpoint.
3. **ST-03.AC3** The handoff note covers items 2.1–2.7 (for 2.2, 2.3 and 2.6, a check that Phase A was done is enough), each with a check and its expected result, and its names match the homelab brief.
4. **ST-03.AC4** No secret value appears in any committed file.
5. **ST-03.AC5** (Gate RP-G1, verified by Robert) An unsigned request to `https://c1x-uat.duffhome.net/api/v1/health` is redirected to Cloudflare's sign-in. With Robert's code, or with the service token headers, it returns 200 with a `-rc.` version.

## Questions
(none — build agents add questions here and set the story to Blocked)

## Implementation notes
- **`deploy/docker-compose.uat.yml`:** `name: c1x-uat`; services `app` (`${UAT_APP_IMAGE:-ghcr.io/r0bduff/c1x-app:uat}`, `ASPNETCORE_ENVIRONMENT=UAT`, 512 MB), `db` (`postgres:18-alpine`, 256 MB, healthcheck), `cloudflared` (`UAT_TUNNEL_TOKEN`); network `uat` (→ `c1x-uat_uat`) and volume `uat-pgdata` (→ `c1x-uat_uat-pgdata`), names production doesn't use; no `ports`. `UAT_APP_IMAGE` exists only so a locally built image can be run (AC2); the VM leaves it unset. Memory limits use `deploy.resources.limits`, which Compose v2 applies outside Swarm.
- **`deploy/.env.uat.example`:** placeholders only. `.gitignore` now also ignores `.env.*` (except `*.example`), so a local `deploy/.env.uat` can't be committed; `.dockerignore` likewise.
- **`deploy/reset-uat-db.sh`:** the reset command (RP-D19), versioned in the repo and copied to the VM. Guard: it only names `c1x-uat_uat-pgdata`, refuses unless that volume's compose project label is `c1x-uat`, and needs the typed confirmation `reset c1x-uat`. It pauses `c1x-update.timer` while it runs so the update can't bring UAT back up between `down` and `volume rm`.
- **AC1's command needs the env file:** the compose file requires `UAT_POSTGRES_PASSWORD` and `UAT_TUNNEL_TOKEN` (`:?`, so a VM missing them fails loudly), so from a clean checkout run `docker compose -f deploy/docker-compose.uat.yml --env-file deploy/.env.uat.example config`. On the VM the `.env` beside the file is read automatically.
- **`deploy/HANDOFF-uat.md`:** Phase B, steps B1–B8 covering Req 2.1–2.7, each with checks and expected results. Update timer (Req 2.4): the existing `c1x-update.service` gets a drop-in (or, if it runs a script, two lines at its end) that pulls `:uat` and runs `up -d` for the `c1x-uat` project only, after production's commands and with failures ignored, so UAT can't break production updates.
- **CI job *UAT stack starts*** (`ci.yml`): builds the image with build arguments, validates the UAT compose config, checks it shares no network or volume name with production (`-p c1x`) and publishes no ports, starts `app` and `db` with the local image, and checks health (`environment: UAT`, the build-arg version and commit), `/api/v1/plans` and the migrations history table. That proves AC1 and AC2 (and ST-01 AC5) on every PR, since the build agent's machine has no Docker.
- **CLAUDE.md §7** now points to the handoff note (Req 3).
