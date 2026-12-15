# Handoff: UAT stack, Phase B (for the homelab agent)

For: the homelab agent, which owns the C1X Proxmox VM, its Cloudflare Tunnels and the update timer.
From: the build agent, EP-Release-Pipeline/ST-03. Requirements: [ST-03](../docs/requirements/EP-Release-Pipeline/ST-03_UAT-stack-and-homelab-handoff.md), decisions RP-D14–RP-D19 and RP-D21 in [decisions.md](../docs/requirements/EP-Release-Pipeline/decisions.md).

**Phase A** (headroom, `/opt/c1x-uat`, the `c1x-uat` tunnel, the Access application, service token `c1x-qa-agent`, the `.env` secrets) came to you earlier in [handoffs/homelab-agent.md](../docs/requirements/EP-Release-Pipeline/handoffs/homelab-agent.md). This note is **Phase B**: bringing the stack up. Same names throughout: `/opt/c1x-uat`, tunnel `c1x-uat`, `UAT_TUNNEL_TOKEN`, `UAT_POSTGRES_PASSWORD`, service token `c1x-qa-agent`, compose project `c1x-uat`.

**Start only when Robert says so:** release 0.2.0 is live and he has clicked *Deploy to UAT* once, so the image `ghcr.io/r0bduff/c1x-app:uat` exists. Check: `docker pull ghcr.io/r0bduff/c1x-app:uat` succeeds.

**Rules:**
- Never expose UAT without Cloudflare Access in front of it.
- Never let the UAT stack join a production network or mount a production volume.
- Never write a secret into the repo, a log or chat output. Don't `cat` the `.env`.
- Production (`www.cutonce.build`, `/opt/c1x`) must keep working throughout. Don't change it, except where step B4 says so.

All commands run on the VM. Files come from the repo's `main` branch.

---

## B1. Where the stack lives (ST-03 Req 2.1)

```bash
cd /opt/c1x-uat
curl -fsSL https://raw.githubusercontent.com/r0bduff/c1x/main/deploy/docker-compose.uat.yml -o docker-compose.uat.yml
curl -fsSL https://raw.githubusercontent.com/r0bduff/c1x/main/deploy/reset-uat-db.sh -o reset-uat-db.sh
chmod 750 reset-uat-db.sh
ls -l /opt/c1x-uat          # docker-compose.uat.yml, reset-uat-db.sh, .env (mode 600, from Phase A)
docker compose -p c1x-uat -f docker-compose.uat.yml config --quiet && echo "config ok"
docker compose -p c1x-uat -f docker-compose.uat.yml up -d
docker compose -p c1x-uat -f docker-compose.uat.yml ps
```

The compose file defines its own network (`uat` → `c1x-uat_uat`) and volume (`uat-pgdata` → `c1x-uat_uat-pgdata`), publishes no ports, and limits the app to 512 MB and the database to 256 MB. Don't add `external:` networks or volumes, `ports:`, or `network_mode`.

| Check | Expected result |
|---|---|
| `docker compose -p c1x-uat -f docker-compose.uat.yml ps` | `app`, `db`, `cloudflared` running; `db` healthy. |
| `docker network ls --filter name=c1x` | `c1x-uat_uat` exists alongside production's network(s); no other new network. |
| `docker volume ls --filter name=c1x` | `c1x-uat_uat-pgdata` exists alongside production's `c1x_pgdata` (or whatever production's is called); they are different volumes. |
| `docker inspect -f '{{range $k, $v := .NetworkSettings.Networks}}{{$k}} {{end}}' c1x-uat-app-1 c1x-uat-db-1 c1x-uat-cloudflared-1` | Each prints only `c1x-uat_uat`. |
| `docker inspect -f '{{range .Mounts}}{{.Name}} {{end}}' c1x-uat-db-1` | Only `c1x-uat_uat-pgdata`. |
| `docker port c1x-uat-app-1; docker port c1x-uat-db-1` | Prints nothing (no host ports). |
| `docker compose -p c1x-uat -f docker-compose.uat.yml logs --tail 20 app` | Migrations applied, app listening on 8080, no errors. |

## B2. The tunnel (ST-03 Req 2.2; done in Phase A, step A6)

The `cloudflared` service runs the `c1x-uat` tunnel's connector with `UAT_TUNNEL_TOKEN` from `/opt/c1x-uat/.env`. Nothing more to set up.

| Check | Expected result |
|---|---|
| Zero Trust → Networks → Tunnels | `c1x-uat` is **Healthy** now (it was inactive after Phase A); its public hostname `c1x-uat.duffhome.net` → `http://app:8080`. The production tunnel is still Healthy and unchanged. |
| `docker compose -p c1x-uat -f docker-compose.uat.yml logs --tail 5 cloudflared` | "Registered tunnel connection" lines; no auth errors. |

## B3. Cloudflare Access (ST-03 Req 2.3; done in Phase A, steps A4 and A5)

| Check | Expected result |
|---|---|
| Zero Trust → Access → Applications | A self-hosted application for `c1x-uat.duffhome.net` (whole hostname, all paths) with two policies: "Robert" (Allow, his email, One-time PIN) and "QA agent" (Service Auth, token `c1x-qa-agent`). |
| Zero Trust → Access → Service Auth | `c1x-qa-agent` exists; its expiry date was reported to Robert. Robert has its client id and secret (they are never in a file, log or transcript). |
| `curl -sI https://c1x-uat.duffhome.net/api/v1/health` (no headers) | `302` (or `401`/`403`) with a `location:` on `*.cloudflareaccess.com`; never `200`. |

## B4. Update timer (ST-03 Req 2.4)

Production already pulls `:main` every 5 minutes with `c1x-update.service` / `c1x-update.timer`. Add the UAT stack to that **same** timer: after production's update, the same run pulls `:uat` and restarts only the UAT stack. Production's commands stay first and unchanged, and a UAT failure must not mark production's update failed or stop it.

First look at how the service runs its update:

```bash
systemctl cat c1x-update.service
```

**If it is `Type=oneshot` with `ExecStart=` lines** (most likely), add a drop-in; systemd appends drop-in `ExecStart=` lines to a oneshot service, after the existing ones. The leading `-` means a UAT failure doesn't fail the unit:

```bash
sudo systemctl edit c1x-update.service
```
```ini
[Service]
# EP-Release-Pipeline UAT stack (deploy/HANDOFF-uat.md B4): after production, pull :uat and
# restart only the c1x-uat project. "-" = a UAT failure doesn't fail production's update.
ExecStart=-/usr/bin/docker compose -p c1x-uat -f /opt/c1x-uat/docker-compose.uat.yml pull --quiet
ExecStart=-/usr/bin/docker compose -p c1x-uat -f /opt/c1x-uat/docker-compose.uat.yml up -d --remove-orphans
```

**If it runs a script instead**, append the same two commands at the end of that script, after production's commands, each followed by `|| true` (or inside a block whose failure is ignored), so a UAT failure can't abort production's part.

Then:

```bash
sudo systemctl daemon-reload
sudo systemctl start c1x-update.service      # run once now
```

| Check | Expected result |
|---|---|
| `systemctl cat c1x-update.service` | Production's original update commands, then the two `c1x-uat` commands. |
| `systemctl list-timers 'c1x*'` | `c1x-update.timer` still due within 5 minutes (no new timer). |
| `systemctl status c1x-update.service` | Last run succeeded (`status=0/SUCCESS`). |
| `journalctl -u c1x-update.service -n 40` | Production's pull, then the UAT pull and `up`; the UAT `up` mentions only `c1x-uat-*` containers. |
| After Robert's next *Deploy to UAT*, within ~5 minutes | `docker inspect -f '{{.Image}}' c1x-uat-app-1` changes, and the health check in B7 shows the new `-rc.` version. Production's app container was not recreated (`docker ps --filter name=c1x-app --format '{{.Names}} {{.RunningFor}}'`). |

## B5. Resetting the UAT database (ST-03 Req 2.5, RP-D19)

`/opt/c1x-uat/reset-uat-db.sh` (from the repo, copied in B1) pauses `c1x-update.timer` (so the 5-minute update can't restart UAT mid-reset; it is restarted when the script ends, so production updates pause for at most a minute), stops the UAT stack, deletes the UAT database volume and starts the stack again; the app's migrations reseed it. Its guard: it only ever names the volume `c1x-uat_uat-pgdata`, refuses unless Docker's `com.docker.compose.project` label on that volume is `c1x-uat`, and asks for the typed confirmation `reset c1x-uat`. Robert runs it when he wants a clean UAT; the app has no reset endpoint.

| Check | Expected result |
|---|---|
| `sudo /opt/c1x-uat/reset-uat-db.sh`, answer `no` | "Cancelled; nothing changed." Stack still running. |
| `sudo /opt/c1x-uat/reset-uat-db.sh`, answer `reset c1x-uat` | UAT stack goes down and up; `docker volume inspect c1x-uat_uat-pgdata` shows a new `CreatedAt`; health (B7) is 200 again within a minute. Production's volume `CreatedAt` is unchanged and production health stays 200 throughout. |
| Guard test, with a throwaway copy pointed at production's volume (use its real name from `docker volume ls`): `sed 's/^VOLUME=.*/VOLUME="c1x_pgdata"/' /opt/c1x-uat/reset-uat-db.sh > /tmp/guard-test.sh; sudo bash /tmp/guard-test.sh; rm /tmp/guard-test.sh` | "Refusing: volume c1x_pgdata … does not belong to compose project c1x-uat". Nothing stopped or deleted. |

## B6. Headroom (ST-03 Req 2.6; the "before" numbers are Phase A, step A1)

Record the same numbers as in A1 once the stack has run for ~10 minutes:

```bash
free -h
df -h "$(docker info -f '{{.DockerRootDir}}')"
docker stats --no-stream
```

| Check | Expected result |
|---|---|
| Phase A's A1 numbers | Reported to Robert before this phase (if not, record them now from `docker stats` minus the UAT containers). |
| `free -h` after | Used memory up by roughly 0.3–0.5 GB; at least ~1 GB still available. |
| `docker stats --no-stream` | `c1x-uat-app-1` under 512 MiB limit, `c1x-uat-db-1` under 256 MiB limit. |
| `df -h` on the Docker root | Under 1 GB more used. |

**If it's tight** (less than ~1 GB available, or swap in use): stop the UAT stack (`docker compose -p c1x-uat -f docker-compose.uat.yml stop`; production is unaffected), tell Robert, and raise the VM's memory by 1 GB in Proxmox when he agrees. Don't lower the limits in the compose file on the VM: change requests go through the repo.

## B7. Final checks (ST-03 Req 2.7)

| # | Check | Expected result |
|---|---|---|
| 1 | `docker compose -p c1x-uat -f docker-compose.uat.yml exec app getent hosts db` | One address: the UAT database's (compare `docker inspect -f '{{range .NetworkSettings.Networks}}{{.IPAddress}}{{end}}' c1x-uat-db-1`). |
| 2 | `docker compose -p c1x-uat -f docker-compose.uat.yml exec app getent hosts c1x-db-1` (production's database container; check its name with `docker ps --filter ancestor=postgres:18-alpine`) | Prints nothing, exit code 2: the UAT app **can't resolve** the production database. |
| 3 | `PROD_DB_IP=$(docker inspect -f '{{range .NetworkSettings.Networks}}{{.IPAddress}}{{end}}' c1x-db-1); docker run --rm --network c1x-uat_uat postgres:18-alpine pg_isready -h "$PROD_DB_IP" -t 3` | `no response` (exit code 2): from the UAT network the production database **can't be reached** even by address. |
| 4 | `curl -sI https://c1x-uat.duffhome.net/api/v1/health` | Redirect to Cloudflare Access sign-in (B3). Never `200`. |
| 5 | Robert runs, with the service token he holds (typed in, not stored): `read -rs CF_ID; read -rs CF_SECRET; curl -s -H "CF-Access-Client-Id: $CF_ID" -H "CF-Access-Client-Secret: $CF_SECRET" https://c1x-uat.duffhome.net/api/v1/health` | `200` with `"status":"ok"`, `"environment":"UAT"` and a `0.3.0-rc.N` version (normally `rc.1`). |
| 6 | Robert opens `https://c1x-uat.duffhome.net` in a browser | Email one-time-code sign-in; after it, the site with the charcoal UAT banner `UAT · 0.3.0-rc.N · <commit>`. |
| 7 | `curl -s https://www.cutonce.build/api/v1/health` | Production unchanged: `200`, `"environment":"Production"`. |
| 8 | `grep -c -e 'UAT_POSTGRES_PASSWORD=' -e 'UAT_TUNNEL_TOKEN=' /opt/c1x/.env` | `0`: the UAT secrets live only in `/opt/c1x-uat/.env`. |

## B8. Report to Robert

Tell Robert Phase B is done, with: the B6 numbers (before and after), the B7 results 1–4 and 7, and anything that differed from this note. He does checks 5 and 6 himself; that completes Gate RP-G1 on your side.
