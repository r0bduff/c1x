#!/usr/bin/env bash
# run-loop.sh - Story Stick build/review loop. Runs on Robert's PC (Git Bash on Windows).
# Workers, each in its own worktree, each step a fresh headless Claude Code session:
#   review     In review card  -> claude -p "/review <pr> <tier>": sonnet/medium, or opus/high for tier full
#              sent-back card  -> claude -p "/build <n>" (only when no builder is running)
#              review queue empty and code merged since the last rc -> Deploy to UAT (no Claude session)
#              waits while builders run, so their PRs get reviewed
#   build-<i>  sent-back card, then next Ready card -> claude -p "/build <n>" on the card's Model,
#              effort medium for an XS/S card, high otherwise
#              (loop.builders of them, default 2; a card another worker holds is skipped)
# Cards with the question label are skipped. A worker stops when it has nothing to do, on `stop`,
# after loop.maxSteps steps, or when the same step on the same card comes up twice (no progress).
#
# Usage:
#   run-loop.sh start            start every worker not already running, in the background
#   run-loop.sh run [<worker>]   run one worker in the foreground (default: review)
#   run-loop.sh stop             ask every worker to stop after its current step
#   run-loop.sh status           which workers run, and the last lines of the log
set -euo pipefail

ROOT="$(git rev-parse --show-toplevel)"
STATE="$ROOT/.uat/loop"
CONFIG="${STORY_STICK_CONFIG:-$ROOT/.claude/story-stick.json}"
read -ra BOARD <<< "${STORY_STICK_BOARD:-bash $ROOT/.claude/scripts/board.sh}"
# The installer puts claude in ~/.local/bin; a shell started before that was on PATH won't see it.
[[ -z "${STORY_STICK_CLAUDE:-}" ]] && ! command -v claude >/dev/null 2>&1 && [[ -x "$HOME/.local/bin/claude" || -x "$HOME/.local/bin/claude.exe" ]]   && PATH="$HOME/.local/bin:$PATH"
read -ra CLAUDE <<< "${STORY_STICK_CLAUDE:-claude}"

mkdir -p "$STATE"
say() { echo "$(date '+%Y-%m-%d %H:%M:%S') [${WORKER:-loop}] $*"; }

cfg() {  # cfg <dotted.key> [default]
  python3 - "$CONFIG" "$1" "${2:-}" <<'PY' 2>/dev/null || echo "${2:-}"
import json, sys
try:
    data = json.load(open(sys.argv[1]))
    for k in sys.argv[2].split("."):
        data = data[k]
    print("\n".join(data) if isinstance(data, list) else data)
except Exception:
    print(sys.argv[3])
PY
}

MAX="${STORY_STICK_MAX_STEPS:-$(cfg loop.maxSteps 30)}"
BUILDERS="${STORY_STICK_BUILDERS:-$(cfg loop.builders 2)}"
DEPLOY_WF="$(cfg uat.deployWorkflow)"
# Allowed tools for the headless sessions, one rule per line (rules can contain spaces).
mapfile -t TOOLS < <(printf '%s\n' "${STORY_STICK_TOOLS:-$(cfg loop.allowedTools "")}" | sed '/^$/d')
# Paths whose changes always get the full review (opus, deep code review). Security-check triggers
# are still judged by review-code on every tier; this only picks the model and review depth.
FULL_PATHS='^src/Plans\.Api/|Program\.cs$|appsettings|^\.github/|^deploy/|^\.claude/|Dockerfile|docker-compose'

alive() { [ -n "$1" ] && kill -0 "$1" 2>/dev/null; }
worker_pid() { cat "$STATE/$1/lock/pid" 2>/dev/null || true; }
builders_alive() { local d; for d in "$STATE"/build-*/; do [ -d "$d" ] && alive "$(worker_pid "$(basename "$d")")" && return 0; done; return 1; }

lock() {
  mkdir -p "$STATE/$WORKER"
  if ! mkdir "$STATE/$WORKER/lock" 2>/dev/null; then
    local pid; pid="$(worker_pid "$WORKER")"
    if alive "$pid"; then say "already running (pid $pid)"; exit 0; fi
    say "clearing a stale lock (pid ${pid:-unknown} is gone)"
    rm -rf "$STATE/$WORKER/lock"; mkdir "$STATE/$WORKER/lock"
  fi
  echo $$ > "$STATE/$WORKER/lock/pid"
  trap 'rm -rf "$STATE/$WORKER/lock" "$STATE/$WORKER/card"' EXIT
}

in_list() { grep -qx "$1" <<< "$2"; }

# Cards other running workers are on right now.
held() {
  local f w
  for f in "$STATE"/*/card; do
    [ -f "$f" ] || continue
    w="$(basename "$(dirname "$f")")"
    [ "$w" != "$WORKER" ] && alive "$(worker_pid "$w")" && cat "$f"
  done
  return 0
}

model_for() {
  case "$("${BOARD[@]}" get "$1" Model | tr '[:upper:]' '[:lower:]')" in
    *opus*) echo opus ;;
    *) echo sonnet ;;
  esac
}

pr_for() {  # open PR into the release whose body carries "Card: #<n>"
  gh pr list --state open --base "release/$2" --json number,body \
    --jq ".[] | select(.body | test(\"Card: #$1\\\\b\")) | .number" | head -1
}

# light: XS/S card whose diff stays in web/ or docs. full: Opus card, L/XL, or FULL_PATHS touched.
review_tier() {
  local n="$1" pr="$2" files size
  files="$(gh pr diff "$pr" --name-only)"
  grep -qE "$FULL_PATHS" <<< "$files" && { echo full; return; }
  [ "$(model_for "$n")" = opus ] && { echo full; return; }
  size="$("${BOARD[@]}" get "$n" Size | tr '[:lower:]' '[:upper:]')"
  case "$size" in
    L|XL) echo full ;;
    XS|S) if grep -qvE '^web/|^docs/|\.md$' <<< "$files"; then echo standard; else echo light; fi ;;
    *) echo standard ;;
  esac
}

# Code (not docs) merged into the release since its last rc tag (or since main, before the first rc).
deploy_pending() {
  local v="$1" base files
  [ -n "${STORY_STICK_SKIP_GIT:-}" ] && return 1
  git -C "$ROOT" fetch -q --tags origin 2>/dev/null || true
  # Once CR-06 ships, each merge deploys itself (a push: trigger); don't press the button too.
  git -C "$ROOT" show "origin/release/$v:.github/workflows/$DEPLOY_WF" 2>/dev/null | grep -qE '^\s+push:' && return 1
  base="$(git -C "$ROOT" tag --list "v$v-rc.*" --sort=-v:refname | head -1)"
  files="$(git -C "$ROOT" diff --name-only "${base:-origin/main}...origin/release/$v")" || return 1
  grep -qvE '^(docs|prototypes)/|\.md$' <<< "$files"
}

deploy() {  # press Deploy to UAT once for everything merged since the last rc; no Claude session
  local v="$1" id
  [ -n "$DEPLOY_WF" ] || { say "uat.deployWorkflow not configured; not deploying"; return 1; }
  say "deploying release/$v to UAT"
  gh workflow run "$DEPLOY_WF" --ref "release/$v" || { say "couldn't start $DEPLOY_WF"; return 1; }
  sleep 15  # shortcut: takes the newest dispatch run; wrong if someone presses the button in these 15 s
  id="$(gh run list --workflow "$DEPLOY_WF" --branch "release/$v" --event workflow_dispatch --limit 1 --json databaseId --jq '.[0].databaseId')"
  if ! gh run watch "$id" --exit-status > "$STATE/$WORKER/deploy-$id.log" 2>&1; then
    say "UAT deploy failed (run $id): gh run view $id --log-failed"; return 1
  fi
  git -C "$ROOT" fetch -q --tags origin
  say "deployed $(git -C "$ROOT" tag --list "v$v-rc.*" --sort=-v:refname | head -1); the VM pulls it within ~5 minutes"
}

sent_back() {  # In progress, no "Claimed by", not held, no question
  local n
  for n in $("${BOARD[@]}" list inProgress "$1"); do
    in_list "$n" "$2" && continue
    in_list "$n" "$3" && continue
    [ -z "$("${BOARD[@]}" get "$n" "Claimed by")" ] && { echo "$n"; return; }
  done
}

# Prints "review <n>", "build <n>", "deploy <version>", "wait" or "idle".
next_step() {
  local version="$1" questions busy n
  questions="$("${BOARD[@]}" questions)"
  busy="$(held)"
  if [ "$WORKER" = review ]; then
    for n in $("${BOARD[@]}" list inReview "$version"); do
      in_list "$n" "$questions" || { echo "review $n"; return; }
    done
    if ! builders_alive; then
      n="$(sent_back "$version" "$questions" "$busy")"; [ -n "$n" ] && { echo "build $n"; return; }
    fi
    deploy_pending "$version" && { echo "deploy $version"; return; }
    builders_alive && { echo wait; return; }
    echo idle; return
  fi
  n="$(sent_back "$version" "$questions" "$busy")"; [ -n "$n" ] && { echo "build $n"; return; }
  for n in $("${BOARD[@]}" ready "$version"); do
    in_list "$n" "$busy" || { echo "build $n"; return; }
  done
  echo idle
}

prepare_worktree() {  # a clean checkout of the release branch, apart from Robert's own
  local version="$1"
  [ -n "${STORY_STICK_SKIP_GIT:-}" ] && return 0
  # Workers share one repo; a fetch can collide with another worker's, so try twice.
  git -C "$ROOT" fetch -q origin || { sleep 5; git -C "$ROOT" fetch -q origin; }
  if [ ! -e "$WORK/.git" ]; then
    git -C "$ROOT" worktree add -q --detach "$WORK" "origin/release/$version"
  fi
  if [ -n "$(git -C "$WORK" status --porcelain)" ]; then
    say "stopping: this worker's worktree has uncommitted changes ($WORK); look at them, then clean it"
    exit 1
  fi
  git -C "$WORK" switch -q --detach "origin/release/$version"
}

cost_of() {  # "$1.23, 14 min" from the session's JSON result (the log's last JSON line)
  python3 - "$1" <<'PY' 2>/dev/null || echo "cost unknown"
import json, sys
r = json.loads([l for l in open(sys.argv[1], encoding="utf-8", errors="replace") if l.startswith("{")][-1])
print(f"${r.get('total_cost_usd', 0):.2f}, {r.get('duration_ms', 0) / 60000:.0f} min")
PY
}

run_step() {
  local kind="$1" n="$2" version="$3" model prompt stamp log pr tier effort=high
  if [ "$kind" = review ]; then
    pr="$(pr_for "$n" "$version")"
    if [ -n "$pr" ]; then tier="$(review_tier "$n" "$pr")"; prompt="/review $pr $tier"; else tier=full; prompt="/review"; fi
    if [ "$tier" = full ]; then model=opus; else model=sonnet; effort=medium; fi
  else
    model="$(model_for "$n")"; prompt="/build $n"
    case "$("${BOARD[@]}" get "$n" Size | tr '[:lower:]' '[:upper:]')" in XS|S) effort=medium ;; esac
  fi
  stamp="$(date +%Y%m%d-%H%M%S)"
  log="$STATE/$stamp-$kind-$n.log"
  say "$kind #$n on $model, effort $effort${tier:+ ($tier review)} (log: $log)"
  ( cd "$WORK" && STORY_STICK_AGENT="loop-$stamp-$kind-$n" \
      "${CLAUDE[@]}" -p "$prompt" --model "$model" --effort "$effort" --permission-mode acceptEdits --output-format json --allowedTools "${TOOLS[@]}" ) \
    > "$log" 2>&1 || say "$kind #$n: session ended with exit $? (see its log)"
  say "$kind #$n${tier:+ ($tier)} on $model: $(cost_of "$log")"
  rm -f "$STATE/$WORKER/card"
}

loop() {
  WORKER="${1:-review}"
  WORK="${STORY_STICK_WORKTREE:-$STATE/$WORKER/worktree}"
  if ! command -v "${CLAUDE[0]}" >/dev/null 2>&1; then
    say "can't find the Claude Code CLI ('${CLAUDE[0]}'). Install it (see docs/story-stick/workflow.md, One-time setup), open a new terminal, and start the loop again."
    return 1
  fi
  lock
  local steps=0 last="" repeats=0 version step
  while :; do
    if [ -f "$STATE/stop" ]; then say "stopped on request"; return 0; fi
    version="$("${BOARD[@]}" release)"
    if [ -z "$version" ]; then say "no open release; nothing to build"; return 0; fi
    step="$(next_step "$version")"
    case "$step" in
      idle) say "nothing to do in $version; worker finished"; return 0 ;;
      wait) sleep 60; continue ;;
      deploy*) deploy "$version" || return 1; continue ;;
    esac
    if [ "$steps" -ge "$MAX" ]; then say "reached $MAX steps; stopping (run it again to continue)"; return 0; fi
    if [ "$step" = "$last" ]; then
      repeats=$((repeats + 1))
      if [ "$repeats" -ge 2 ]; then say "no progress on #${step#* } ($step twice); stopping. Check its card and log."; return 1; fi
    else
      repeats=0
    fi
    echo "${step#* }" > "$STATE/$WORKER/card"  # before the fetch, so other builders skip it sooner
    prepare_worktree "$version"
    run_step ${step} "$version"
    last="$step"; steps=$((steps + 1))
  done
}

case "${1:-}" in
  run) rm -f "$STATE/stop"; loop "${2:-review}" ;;
  start)
    rm -f "$STATE/stop"
    for w in $(seq -f "build-%g" 1 "$BUILDERS") review; do  # builders first, so review sees them and waits
      alive "$(worker_pid "$w")" && { echo "$w already running"; continue; }
      nohup bash "$0" run "$w" >> "$STATE/loop.log" 2>&1 < /dev/null &
      disown || true
      echo "started $w"
      sleep 2  # stagger, so two builders don't read the board at the same instant
    done
    echo "Story Stick loop log: $STATE/loop.log" ;;
  stop)
    touch "$STATE/stop"; echo "Every worker will stop after its current step." ;;
  status)
    any=""
    for d in "$STATE"/*/; do
      w="$(basename "$d")"; alive "$(worker_pid "$w")" || continue
      any=1; echo "$w: running$([ -f "$d/card" ] && echo " on #$(cat "$d/card")")"
    done
    [ -n "$any" ] || echo "not running"
    [ -f "$STATE/loop.log" ] && tail -n 8 "$STATE/loop.log" || true ;;
  *) sed -n '2,18p' "$0"; exit 1 ;;
esac
