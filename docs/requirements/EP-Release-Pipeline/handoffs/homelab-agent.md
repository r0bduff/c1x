# Handoff: UAT environment for the homelab agent

For: the homelab agent, which owns the C1X Proxmox VM, its Cloudflare Tunnel and the update timer.
From: Robert, 2026-12-07. Requirements: [EP-Release-Pipeline](../epic.md), decisions RP-D14–RP-D19 and RP-D21 in [decisions.md](../decisions.md).

## What and why
C1X is getting a **UAT environment**: a private second copy of the site at `uat.c1x.duffhome.net`, where Robert (and a QA agent) test a release before it goes live. It runs on the **same VM** as production, as a **fully separate stack**:
- its own compose project, network, Postgres database and volume, and Cloudflare Tunnel connector;
- nothing in it can reach the production database;
- it is private behind **Cloudflare Access**;
- it runs the image `ghcr.io/r0bduff/c1x-app:uat`. A GitHub Actions button pushes that tag, and the existing update timer pulls it.

Typical use is about **+0.5 GB RAM** (app ~250 MB, Postgres ~80 MB, cloudflared ~30 MB), but the stack's memory limits allow up to **~0.8 GB** (app 512 MB, database 256 MB, cloudflared ~30 MB), so plan for that and **under 1 GB of disk**. CPU use is negligible, since only Robert and an agent use it.

The work comes in two phases:
- **Phase A** (do now) gets everything outside the stack ready.
- **Phase B** (later) brings the stack up. It waits until release 0.2.0 is live and Robert has clicked *Deploy to UAT* once, because the `uat` image doesn't exist before then. Its exact steps arrive in the repo as `deploy/HANDOFF-uat.md`.

**Rules for both phases:**
- Never expose UAT without Access in front of it.
- Never let the UAT stack share a network or volume with production.
- Never write a secret into the repo, a log or chat output.
- Production `c1x.duffhome.net` must keep working throughout.

## Phase A: do now

| # | Step | Check (expected result) |
|---|---|---|
| A1 | **Headroom.** Record the VM's free RAM (`free -h`), free disk (`df -h` on the Docker data root) and the current `docker stats --no-stream`. If free RAM would fall below ~1 GB after adding 0.8 GB, raise the VM's memory by 1 GB in Proxmox, or tell Robert first if that isn't possible. | Numbers reported to Robert; enough room for +0.8 GB with ≥1 GB to spare. |
| A2 | **Folder.** Create `/opt/c1x-uat`, owned like `/opt/c1x`. | Folder exists; nothing from `/opt/c1x` is copied or linked into it. |
| A3 | **Secrets file.** Create `/opt/c1x-uat/.env` (mode `600`) with `UAT_POSTGRES_PASSWORD=` set to a fresh random value, e.g. `openssl rand -base64 32 \| tr -d '/+='`. It must differ from production's password. | `ls -l` shows `-rw-------`; the value doesn't match production's `.env`. |
| A4 | **Service token.** In Zero Trust → Access → Service Auth, create `c1x-qa-agent` first, so A5 can use it, with a 1-year duration. Give the **Client ID** and **Client Secret** to Robert directly. The secret is shown only once. Note the expiry date for Robert. | Robert confirms he has both values. Neither appears in any file, log or transcript you keep. |
| A5 | **Cloudflare Access first.** In Zero Trust → Access → Applications, add a **self-hosted** application for `uat.c1x.duffhome.net`, covering the whole hostname and all paths. Session duration 24 h. Two policies: **"Robert"**, action *Allow*, include Robert's email address, login method *One-time PIN* (ask Robert for the address; don't write it in the repo, which is public); **"QA agent"**, action *Service Auth*, include service token `c1x-qa-agent` (A4). Do this **before** A6, so the hostname is never public, even briefly. | The application is listed with both policies. |
| A6 | **Tunnel.** Create a **new** tunnel `c1x-uat`; don't reuse the production tunnel. Public hostname `uat.c1x.duffhome.net` → service `http://app:8080`. That name resolves inside the UAT compose network, where the `c1x-uat` connector runs. Add its token to `/opt/c1x-uat/.env` as `UAT_TUNNEL_TOKEN=`. Don't run a connector yet. | The tunnel shows in the dashboard as inactive; the DNS record exists; `.env` holds both variables. |
| A7 | **Report.** Tell Robert Phase A is done, with A1's numbers, the token expiry date, and anything that differs from this note. | – |

## Phase B: after release 0.2.0 and the first *Deploy to UAT*

Robert will tell you when it's time. Follow `deploy/HANDOFF-uat.md` from the repo's `main` branch; the build agent writes it, using the same names as above. In outline:

1. Copy `deploy/docker-compose.uat.yml` to `/opt/c1x-uat`, then run `docker compose -p c1x-uat -f docker-compose.uat.yml up -d`.
2. Confirm it's separate:
   - networks and volumes are prefixed `c1x-uat_`;
   - from the UAT app container, `db` resolves to the UAT database, and the production database container's name does not resolve or connect.
3. Add the UAT stack to the existing update timer: same 5-minute pull, `docker compose -p c1x-uat -f docker-compose.uat.yml pull` then `up -d` in `/opt/c1x-uat` only.
4. Install the documented **UAT database reset** script, with its guard: it refuses to run unless the target volume belongs to the `c1x-uat` project, and asks for typed confirmation.
5. Checks from outside:
   - an unsigned request to `https://uat.c1x.duffhome.net/api/v1/health` is redirected to Cloudflare sign-in;
   - with the `CF-Access-Client-Id` / `CF-Access-Client-Secret` headers it returns 200 with `"environment": "UAT"` and a `0.3.0-rc.N` version (normally `-rc.1`; higher if Robert redeployed);
   - production health is unchanged.
6. Record headroom again, as in A1, and report to Robert. That completes Gate RP-G1 on your side.

## Not yours
- App code, compose files in the repo, workflows: the build agents.
- Approving releases: Robert.
- Production changes beyond adding the UAT stack to the update timer.
