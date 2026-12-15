# Handoff: the live site moves to www.cutonce.build (for Robert and the homelab agent)

For: Robert (Cloudflare dashboard) and the homelab agent (production VM `/opt/c1x`, the production tunnel).
From: the build agent, EP-Site-Shell/ST-01. Requirements: [ST-01](../docs/requirements/EP-Site-Shell/ST-01_Live-address-moves-to-www-cutonce-build.md), decisions SS-D2, SS-D9 and SS-D15 in [decisions.md](../docs/requirements/EP-Site-Shell/decisions.md).

## What changes and why

The brand is Cut Once, and `c1x.duffhome.net` was only a placeholder. The live site becomes **`www.cutonce.build`**. Old links keep working because the two other addresses forward to it.

| Hostname | After this handoff |
|---|---|
| `www.cutonce.build` | **Serves the site** (production tunnel → `http://app:8080`). |
| `cutonce.build` | Redirects (301) to `https://www.cutonce.build`, path and query kept. |
| `c1x.duffhome.net` | Redirects (301) to `https://www.cutonce.build`, path and query kept. |
| `c1x-uat.duffhome.net` | **Unchanged.** UAT, behind Cloudflare Access. |

Also: Privacy says server logs are kept 60 days, so step 5 makes the production VM do exactly that.

**Does not change:** the VM, the app image, the production tunnel itself, `/opt/c1x`, the UAT stack, and the app's code. The app never names its own address; every link in it is relative.

**Rules:**
- Add the new hostname first, check it, and add the redirects last. Until step 4, the old address keeps serving the site.
- Never write a secret into the repo, a log or chat output.
- Robert owns the `cutonce.build` zone in Cloudflare. Email Routing for it is already working: don't touch its MX or TXT records.

## Steps

### 1. DNS and the tunnel's public hostname (Robert, Cloudflare dashboard)

1. Zero Trust → Networks → Tunnels → the **production** tunnel (not `c1x-uat`) → Public hostnames → Add: hostname `www.cutonce.build`, service `http://app:8080`. Cloudflare creates the `www` CNAME to the tunnel in the `cutonce.build` zone itself; if it asks, let it.
2. Leave the existing `c1x.duffhome.net` hostname on the tunnel for now.

| Check | Expected result |
|---|---|
| Tunnel page | Production tunnel still **Healthy**, now listing both `c1x.duffhome.net` and `www.cutonce.build` → `http://app:8080`. |
| DNS → `cutonce.build` zone | `www` is a proxied CNAME to `<tunnel-id>.cfargotunnel.com`. The email records are untouched. |

### 2. Check the new hostname

Run from any machine:

| # | Command | Expected result |
|---|---|---|
| 1 | `curl -s https://www.cutonce.build/api/v1/health` | `200`, `"status":"ok"`, `"environment":"Production"`, and the live version (same as the old address). This is ST-01.AC3. |
| 2 | `curl -s https://c1x.duffhome.net/api/v1/health` | Same answer: the old address still serves. |
| 3 | `curl -sI https://www.cutonce.build/tote-wall?bays=3` | `200` with `content-type: text/html`. |

Do not go on until check 1 passes.

### 3. Keep the app's own address out of the VM config

On the VM:

```bash
grep -rn "duffhome" /opt/c1x/.env /opt/c1x/docker-compose.yml || echo "none"
```

| Check | Expected result |
|---|---|
| The command above | `none`, or only a comment. The app does not read its address from configuration, so there is nothing to change. If a setting does name `c1x.duffhome.net`, tell Robert before changing it. |

### 4. Add the redirects last (Robert, Cloudflare dashboard)

Both are 301s that keep the path and query. Use a **Redirect Rule** (Rules → Redirect Rules → Create rule, "Dynamic" redirect) in each zone:

**Zone `cutonce.build`:** when hostname equals `cutonce.build`, redirect to dynamic expression `concat("https://www.cutonce.build", http.request.uri.path)`, status 301, **preserve query string** on. The bare name also needs a DNS record so Cloudflare receives the request: an `A` record for `@` pointing at `192.0.2.1`, proxied (the redirect answers before it is ever used).

**Zone `duffhome.net`:** when hostname equals `c1x.duffhome.net`, the same redirect expression, status 301, preserve query string on. Then remove `c1x.duffhome.net` from the production tunnel's public hostnames, so the rule is the only thing that answers for it. (The `c1x.duffhome.net` DNS record stays, proxied, because the redirect needs it.)

| # | Command | Expected result |
|---|---|---|
| 1 | `curl -sI "https://cutonce.build/tote-wall?bays=3"` | `301`, `location: https://www.cutonce.build/tote-wall?bays=3`. This is ST-01.AC4. |
| 2 | `curl -sI "https://c1x.duffhome.net/tote-wall?bays=3"` | `301`, `location: https://www.cutonce.build/tote-wall?bays=3`. |
| 3 | `curl -sI "https://c1x.duffhome.net/"` | `301`, `location: https://www.cutonce.build/`. |
| 4 | `curl -s https://www.cutonce.build/api/v1/health` | Still `200` and `Production`: the redirects did not touch the real address. |
| 5 | `curl -sI https://c1x-uat.duffhome.net/api/v1/health` | Still a redirect to `*.cloudflareaccess.com`, never `200`. UAT is unchanged. |

### 5. Log retention: 60 days (homelab agent; ST-01.AC7)

Privacy says logs are kept 60 days. Docker's default log files never expire and have no size limit, so set a limit. Time-based retention is cleanest with the journal driver: the system journal deletes anything older than the limit by itself.

On the VM:

```bash
sudo mkdir -p /etc/systemd/journald.conf.d
printf '[Journal]\nMaxRetentionSec=60day\n' | sudo tee /etc/systemd/journald.conf.d/c1x-retention.conf
sudo systemctl restart systemd-journald
# make journald the default log driver for new containers
if [ -e /etc/docker/daemon.json ]; then
  echo "daemon.json exists: back it up, merge \"log-driver\": \"journald\" into it by hand, then restart docker"
else
  echo '{ "log-driver": "journald" }' | sudo tee /etc/docker/daemon.json && sudo systemctl restart docker
fi
cd /opt/c1x && docker compose up -d --force-recreate app cloudflared    # the new driver applies to recreated containers; leave db alone
```

If `daemon.json` already exists, the block above leaves it alone: copy it to `daemon.json.bak`, merge the `log-driver` line into it by hand, run `sudo systemctl restart docker`, then the `docker compose` line. The `db` container keeps its old log file; it is not an app or cloudflared log, but if you want it covered too, recreate it in a quiet moment.

| Check | Expected result |
|---|---|
| `docker inspect -f '{{.HostConfig.LogConfig.Type}}' c1x-app-1 c1x-cloudflared-1` (use the real names from `docker ps`) | `journald` for both. |
| `cat /etc/systemd/journald.conf.d/c1x-retention.conf` | `MaxRetentionSec=60day`. |
| `journalctl --disk-usage` and `journalctl -u docker -n 3` | Works; the journal is not full. |
| `docker logs --tail 3 c1x-app-1` | Still shows recent app lines (journald supports `docker logs`). |
| `curl -s https://www.cutonce.build/api/v1/health` | Still `200` after the recreate. |

**Record in the PR or the release record:** the exact setting you used, quoted (copy the `MaxRetentionSec` line and the `docker inspect` output). If you used another method (for example the `json-file` driver with a size cap and a nightly delete job), say what it is, and make sure that nothing older than 60 days remains.

### 6. Final checks (Robert)

| # | Check | Expected result |
|---|---|---|
| 1 | Open `https://www.cutonce.build/` on a phone and on a desktop. | The site loads; the header, footer and a few links stay on `www.cutonce.build`; nothing is blocked. Screenshots go in the PR (ST-01.AC5). |
| 2 | Open an old shared link such as `https://c1x.duffhome.net/tote-wall?bays=3`. | You land on `https://www.cutonce.build/tote-wall?bays=3` with the same settings. |
| 3 | After the next merge into the release branch, the *UAT stack starts* job. | Still green (ST-01.AC6). |

## Roll back

If anything goes wrong, nothing is lost:

1. Cloudflare → Redirect Rules: turn off (or delete) the two rules. The old and bare addresses stop redirecting.
2. If you already removed `c1x.duffhome.net` from the production tunnel, add it back (`c1x.duffhome.net` → `http://app:8080`). It serves the site again straight away.
3. `www.cutonce.build` can stay on the tunnel: it is harmless. Remove it only if you want a full undo.
4. For logs, remove `/etc/systemd/journald.conf.d/c1x-retention.conf`, restore `daemon.json.bak` (or delete `daemon.json` if the block above created it), restart journald and docker, and recreate the containers.

The repo's address changes (README, scripts, docs) are plain text: revert the PR if the address move itself is called off.
