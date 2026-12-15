#!/usr/bin/env bash
# run-loop.sh - Story Stick build/review loop. Runs on Robert's PC (Git Bash on Windows).
# Workers, each in its own worktree; each step is a fresh headless Claude Code session:
#   review     In review card -> claude -p "/review <n> <tier>": sonnet/medium, or opus/high for tier full
#              sent-back card -> claude -p "/build <n>", only once no builder runs
#              waits while builders run, so their PRs get reviewed
#   build-<i>  sent-back card (In progress, no "Claimed by"), then the next Ready card no other
#              worker holds -> claude -p "/build <n>" on the card's Model, effort medium for XS/S
#              (loop.builders of them, default 2)
# Merges deploy UAT on their own (CR-06). Cards with the question label are skipped. A worker stops
# when it has nothing to do, on `stop`, or after loop.maxSteps steps. A card whose step comes up twice in a row without progress is parked (question
# label plus a comment) and the loop carries on with other cards; it stops only if parking fails.
# Usage limit: the loop waits for the reset (the time in Claude's message, else 15 minutes) and
# retries; the wait isn't a step. A build that ends with its card still In progress and claimed by
# that session (limit, crash) has the claim released, so the next step picks that card up again.
#
# Usage per step (tokens, cost, the card's Size) is logged to loop.log as "usage #<n> <kind> ...".
# Usage:
#   run-loop.sh start            start every worker not already running, in the background (log: .uat/loop/loop.log)
#   run-loop.sh run [<worker>]   run one worker in the foreground (default: review)
#   run-loop.sh stop             ask every worker to stop after its current step
#   run-loop.sh status           which workers run, on which card, and the last lines of the log
set -euo pipefail
# Bash reads a script while it runs, so a pull mid-run garbles a running worker ("d: command not
# found", 2026-12-15). Every run executes a private copy instead (workers copy the copy).
if [ -z "${STORY_STICK_COPY:-}" ]; then
  copy="$(mktemp)"; cp "$0" "$copy"
  STORY_STICK_COPY=1 exec bash "$copy" "$@"
fi
unset STORY_STICK_COPY   # so a run-loop.sh started inside a step's session copies itself too

ROOT="$(git rev-parse --show-toplevel)"
STATE="$ROOT/.uat/loop"
CONFIG="${STORY_STICK_CONFIG:-$ROOT/.claude/story-stick.json}"
# The default is built as an array, not split from a string, so a checkout path with spaces works
# (e.g. "C:/Users/me/Documents/Claude Projects/c1x"). STORY_STICK_BOARD is still split on spaces.
if [ -n "${STORY_STICK_BOARD:-}" ]; then read -ra BOARD <<< "$STORY_STICK_BOARD"; else BOARD=(bash "$ROOT/.claude/scripts/board.sh"); fi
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
# Diffs touching these always get the full review (opus, high). Security-check triggers are still
# judged by review-code on every tier; this only picks the model, effort and review depth.
FULL_PATHS='^src/Plans\.Api/|Program\.cs$|appsettings|^\.github/|^deploy/|^\.claude/|Dockerfile|docker-compose'
IN_PROGRESS="$(cfg statuses.inProgress "In progress")"
LIMIT_WAIT="${STORY_STICK_LIMIT_WAIT:-900}"    # seconds to wait when the limit message gives no reset time
LIMIT_SLACK="${STORY_STICK_LIMIT_SLACK:-60}"   # extra seconds after the reset time
TICK="${STORY_STICK_TICK:-60}"                 # how often a wait checks for `stop`
# Allowed tools for the headless sessions, one rule per line (rules can contain spaces).
mapfile -t TOOLS < <(printf '%s\n' "${STORY_STICK_TOOLS:-$(cfg loop.allowedTools "")}" | sed '/^$/d')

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

held() {  # cards other running workers are on right now
  local f w
  for f in "$STATE"/*/card; do
    [ -f "$f" ] || continue
    w="$(basename "$(dirname "$f")")"
    [ "$w" != "$WORKER" ] && alive "$(worker_pid "$w")" && cat "$f"
  done
  return 0
}

in_list() { grep -qx "$1" <<< "$2"; }

model_for() {
  case "$("${BOARD[@]}" get "$1" Model | tr '[:upper:]' '[:lower:]')" in
    *opus*) echo opus ;;
    *) echo sonnet ;;
  esac
}

pr_for() {  # pr_for <card> <version>: the open PR into the release carrying "Card: #<card>"
  gh pr list --state open --base "release/$2" --limit 500 --json number,body \
    --jq ".[] | select(.body | test(\"Card: #$1\\\\b\")) | .number" | head -1
}

# light: XS/S card whose diff stays in web/ or docs. full: Opus card, L/XL, or FULL_PATHS touched.
review_tier() {  # review_tier <card> <pr>
  local files size
  files="$(gh pr diff "$2" --name-only)"
  grep -qE "$FULL_PATHS" <<< "$files" && { echo full; return; }
  [ "$(model_for "$1")" = opus ] && { echo full; return; }
  size="$("${BOARD[@]}" get "$1" Size | tr '[:lower:]' '[:upper:]')"
  case "$size" in
    L|XL) echo full ;;
    XS|S) if grep -qvE '^web/|^docs/|\.md$' <<< "$files"; then echo standard; else echo light; fi ;;
    *) echo standard ;;
  esac
}

# Review effort by size (Robert, 2026-12-15): XS/S low, M medium, L/XL and cards built on Opus high.
# A diff touching FULL_PATHS (API, config, deploy, .claude) goes one step up: low->medium, medium->high.
review_effort() {  # review_effort <card> <pr>
  local size e
  size="$("${BOARD[@]}" get "$1" Size | tr '[:lower:]' '[:upper:]')"
  case "$size" in XS|S) e=low ;; M) e=medium ;; *) e=high ;; esac
  [ "$(model_for "$1")" = opus ] && e=high
  if [ -n "$2" ] && gh pr diff "$2" --name-only | grep -qE "$FULL_PATHS"; then
    case "$e" in low) e=medium ;; medium) e=high ;; esac
  fi
  echo "$e"
}

sent_back() {  # sent_back <version> <questions> <held>: In progress, no "Claimed by"
  local n
  for n in $("${BOARD[@]}" list inProgress "$1"); do
    in_list "$n" "$2" && continue
    in_list "$n" "$3" && continue
    [ -z "$("${BOARD[@]}" get "$n" "Claimed by")" ] && { echo "$n"; return; }
  done
  return 0
}

# A batch: Ready cards with the same "batch:<name>" label and the same parent epic, built as one PR
# (one commit per card, one "Card:" line each). Robert or the senior-dev review sets the label.
BATCH_MAX=3
batch_of() {  # batch_of <n> <candidates>: n, then up to BATCH_MAX-1 candidates in its batch
  local key m out="$1" count=1 repo; repo="$(cfg repo)"
  card_key() { gh api "repos/$repo/issues/$1" --jq '([.labels[].name | select(startswith("batch:"))][0] // "") + " " + (.parent_issue_url // "")'; }
  key="$(card_key "$1")"
  case "$key" in "batch:"*" "?*) ;; *) echo "$1"; return ;; esac   # no batch label, or no parent epic
  for m in $2; do
    [ "$count" -ge "$BATCH_MAX" ] && break
    [ "$m" != "$1" ] && [ "$(card_key "$m")" = "$key" ] && { out="$out $m"; count=$((count + 1)); }
  done
  echo "$out"
}

pr_cards() {  # pr_cards <card> <version>: every card on the open PR that carries this card (just <card> if none)
  local pr; pr="$(pr_for "$1" "$2")"
  [ -n "$pr" ] || { echo "$1"; return; }
  gh pr view "$pr" --json body --jq '[.body | scan("(?im)^[ \\t]*card:[ \\t]*#([0-9]+)") | .[0]] | join(" ")'
}

# Prints "review <n>", "build <n> [<n>...]", "wait" or "idle".
next_step() {
  local version="$1" questions busy n
  questions="$("${BOARD[@]}" questions)"
  busy="$(held)"
  if [ "$WORKER" = review ]; then
    for n in $("${BOARD[@]}" list inReview "$version"); do
      in_list "$n" "$questions" || { echo "review $n"; return; }
    done
    if builders_alive; then echo wait; return; fi
    n="$(sent_back "$version" "$questions" "$busy")"; [ -n "$n" ] && { echo "build $(pr_cards "$n" "$version")"; return; }
    echo idle; return
  fi
  n="$(sent_back "$version" "$questions" "$busy")"; [ -n "$n" ] && { echo "build $(pr_cards "$n" "$version")"; return; }
  local ready free=""; ready="$("${BOARD[@]}" ready "$version")"
  # Read the held cards again: `ready` takes minutes, and builders that started it together all
  # get the same list, so the one that wrote its card file first wins and the rest move on.
  for n in $ready; do in_list "$n" "$questions" || in_list "$n" "$(held)" || free="$free $n"; done
  for n in $free; do echo "build $(batch_of "$n" "$free")"; return; done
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

# Claude Code's usage-limit message, at the end of a session's log.
hit_limit() { tail -n 5 "$1" 2>/dev/null | grep -qiE '(usage|session|weekly|5-hour|opus) limit|hit your limit|limit reached'; }

reset_in() {  # reset_in <log>: seconds to wait before trying again
  local text now t
  text="$(tail -n 5 "$1" 2>/dev/null || true)"; now="$(date +%s)"
  # "Claude AI usage limit reached|<epoch>", or "... resets 12:50pm (America/Chicago)" (local time).
  t="$(grep -oE '\|[0-9]{10}' <<< "$text" | tail -n 1 | tr -d '|' || true)"
  if [ -z "$t" ]; then
    t="$(grep -oiE 'resets? (at )?[0-9]{1,2}(:[0-9]{2})? ?[ap]m' <<< "$text" | tail -n 1 | sed -E 's/^[Rr]esets? (at )?//' || true)"
    [ -n "$t" ] && t="$(date -d "$t" +%s 2>/dev/null || true)"
  fi
  if [ -n "$t" ] && [ "$t" -gt "$now" ]; then echo $(( t - now + LIMIT_SLACK )); else echo "$LIMIT_WAIT"; fi
}

wait_for_reset() {  # wait_for_reset <seconds>, checking for `stop` every TICK seconds
  local until=$(( $(date +%s) + $1 ))
  say "usage limit reached; waiting until $(date -d "@$until" '+%H:%M' 2>/dev/null || echo "$1 s from now"), then carrying on"
  while [ "$(date +%s)" -lt "$until" ]; do
    [ -f "$STATE/stop" ] && return 0
    sleep "$TICK"
  done
}

release_stranded() {  # release_stranded <n> <claim before the step>: the build ended without handing the card on
  # A claim that appeared during this step is this session's, whatever name it chose: the session
  # can't read STORY_STICK_AGENT (no allowed command prints it), so `claim` makes up agent-<time>-<xxxx>.
  local now; now="$("${BOARD[@]}" get "$1" "Claimed by")"
  [ -n "$now" ] && [ -z "$2" ] || return 0                             # not claimed now, or held before
  [ "$("${BOARD[@]}" get "$1" Status)" = "$IN_PROGRESS" ] || return 0  # In review keeps its claim
  "${BOARD[@]}" clear "$1" "Claimed by" >/dev/null &&
    say "#$1: the session ended before handing it on; released its claim so the next step picks it up again"
}

LIMIT_LOG=""   # set by run_step when the session hit the usage limit

# The session's reply goes into <log> as before; its usage report (<log>.json) becomes one line in
# loop.log per step, with the card's Size, for comparing cost against the estimate.
log_usage() {  # log_usage <log> <kind> <n> <model>
  local line
  line="$(python3 - "$1.json" "$1" <<'PY'
import json, sys
src, log = sys.argv[1], sys.argv[2]
raw = open(src, encoding='utf-8', errors='replace').read()
try:
    d = json.loads(raw)
except ValueError:
    open(log, 'a', encoding='utf-8').write(raw)   # not a usage report (crash): keep whatever it printed
    sys.exit(0)
open(log, 'a', encoding='utf-8').write(str(d.get('result') or '') + '\n')
mu = d.get('modelUsage') or {}
keys = ('inputTokens', 'outputTokens', 'cacheReadInputTokens', 'cacheCreationInputTokens')
t = [sum(m.get(k, 0) for m in mu.values()) for k in keys]
cost = d.get('total_cost_usd') or sum(m.get('costUSD', 0) for m in mu.values())
print(f"tokens={sum(t)} (in {t[0]}, out {t[1]}, cache read {t[2]}, cache write {t[3]}) "
      f"cost=${cost:.2f} turns={d.get('num_turns')} minutes={d.get('duration_ms', 0) / 60000:.0f} "
      f"models={'+'.join(mu) or '-'}")
PY
)" || return 0
  [ -n "$line" ] && say "usage #$3 $2 size=$("${BOARD[@]}" get "$3" Size 2>/dev/null || echo ?) model=$4 $line"
  return 0
}

run_step() {  # run_step <kind> "<n> [<n>...]" <version>: several cards only for a batch build
  local kind="$1" cards="$2" n="${2%% *}" model prompt stamp log agent pr tier="" effort=high c extra=()
  if [ "$kind" = review ]; then
    pr="$(pr_for "$n" "$3")"
    if [ -n "$pr" ]; then tier="$(review_tier "$n" "$pr")"; else tier=full; fi  # no open PR: the skill finds a merged one
    prompt="/review $n $tier"
    model=opus; effort="$(review_effort "$n" "$pr")"   # Opus at every size; the effort follows the card's size
  else
    model=sonnet; effort=medium; prompt="/build $cards"
    # Headless builds used to stop after the claim step's report, or lose board.sh after a `cd web`.
    extra=(--append-system-prompt "Do every step of the build skill in this one session, through the open PR and the card move to In review; a step's report is not your final answer. Keep the shell in $WORK: run commands elsewhere in a subshell, like (cd web && npx ng test), and cd back to $WORK before any board.sh call.")
    for c in $cards; do   # the batch gets the strongest model and effort any of its cards asks for
      [ "$(model_for "$c")" = opus ] && model=opus
      case "$("${BOARD[@]}" get "$c" Size | tr '[:lower:]' '[:upper:]')" in XS|S) ;; *) effort=high ;; esac
    done
  fi
  stamp="$(date +%Y%m%d-%H%M%S)"
  log="$STATE/$stamp-$kind-$n.log"
  say "$kind #$n on $model, effort $effort${tier:+, $tier review} (log: $log)"
  # Git Bash rewrites an argument like "/build 39" into "C:/Program Files/Git/build 39" before it
  # reaches claude.exe; MSYS2_ARG_CONV_EXCL leaves arguments starting /build or /review alone.
  agent="loop-$stamp-$kind-$n"; LIMIT_LOG=""
  local before=""; [ "$kind" = build ] && for c in $cards; do before="$before $c=$("${BOARD[@]}" get "$c" "Claimed by")"; done
  ( cd "$WORK" && STORY_STICK_AGENT="$agent" MSYS2_ARG_CONV_EXCL="/build;/review" \
      "${CLAUDE[@]}" -p "$prompt" ${extra[@]+"${extra[@]}"} --model "$model" --effort "$effort" --permission-mode acceptEdits --allowedTools "${TOOLS[@]}" \
      --output-format json < /dev/null ) > "$log.json" 2> "$log" || say "$kind #$n: session ended with exit $? (see its log)"
  log_usage "$log" "$kind" "$n" "$model/$effort${tier:+/$tier}"
  hit_limit "$log" && LIMIT_LOG="$log"
  if [ "$kind" = build ]; then
    for c in $cards; do release_stranded "$c" "$(tr ' ' '\n' <<< "$before" | sed -n "s/^$c=//p")"; done
  fi
  return 0
}

park() {  # park <n> <step>: label the card so next_step skips it until Robert removes the label
  local repo label; repo="$(cfg repo)"; label="$(cfg questionLabel question)"
  gh issue edit "$1" --repo "$repo" --add-label "$label" >/dev/null || return 1
  gh issue comment "$1" --repo "$repo" --body "Parked by the build/review loop: \`$2\` ran twice without moving this card on, so the loop set it aside and carried on with other cards. The step logs are in \`.uat/loop/\` on the loop's machine (\`*-${2% *}-$1.log\`). Remove the \`$label\` label to let the loop try it again." >/dev/null || true
  say "#$1: no progress ($2 twice); parked it with the $label label and carrying on with other cards"
}

loop() {  # loop <worker>
  WORKER="$1"
  WORK="${STORY_STICK_WORKTREE:-$STATE/$WORKER/worktree}"
  if ! command -v "${CLAUDE[0]}" >/dev/null 2>&1; then
    say "can't find the Claude Code CLI ('${CLAUDE[0]}'). Install it (see docs/story-stick/workflow.md, One-time setup), open a new terminal, and start the loop again."
    return 1
  fi
  lock
  local steps=0 last="" repeats=0 version step first taken c
  while :; do
    if [ -f "$STATE/stop" ]; then say "stopped on request"; return 0; fi  # left for the other workers; start clears it
    version="$("${BOARD[@]}" release)"
    if [ -z "$version" ]; then say "no open release; nothing to build"; return 0; fi
    step="$(next_step "$version")"
    if [ "$step" = idle ]; then say "nothing to do in $version; worker finished"; return 0; fi
    if [ "$step" = wait ]; then sleep "$TICK"; continue; fi
    if [ "$steps" -ge "$MAX" ]; then say "reached $MAX steps; stopping (run it again to continue)"; return 0; fi
    if [ "$step" = "$last" ]; then
      repeats=$((repeats + 1))
      if [ "$repeats" -ge 2 ]; then   # stuck: set this card aside for Robert and build what else we can
        first="${step#* }"; first="${first%% *}"   # a batch is parked by its first card
        park "$first" "$step" || { say "no progress on #$first ($step twice) and couldn't park it; stopping. Check its card and log."; return 1; }
        last=""; repeats=0; continue
      fi
    else
      repeats=0
    fi
    # Pick under a lock: two builders can choose the same card in the same second (sent-back or Ready).
    # shortcut: a worker killed while holding pick.lock leaves it behind; delete $STATE/pick.lock by hand.
    until mkdir "$STATE/pick.lock" 2>/dev/null; do sleep 1; done
    taken=""; for c in ${step#* }; do in_list "$c" "$(held)" && taken=1; done
    if [ -n "$taken" ]; then rmdir "$STATE/pick.lock"; sleep 5; continue; fi
    tr ' ' '\n' <<< "${step#* }" > "$STATE/$WORKER/card"   # before the fetch, so other builders skip them sooner
    rmdir "$STATE/pick.lock"
    prepare_worktree "$version"
    run_step "${step%% *}" "${step#* }" "$version"
    rm -f "$STATE/$WORKER/card"
    if [ -n "$LIMIT_LOG" ]; then wait_for_reset "$(reset_in "$LIMIT_LOG")"; continue; fi   # not a step
    last="$step"; steps=$((steps + 1))
  done
}

case "${1:-}" in
  run) rm -f "$STATE/stop"; loop "${2:-review}" ;;
  worker) loop "$2" ;;   # what start launches; unlike run, it doesn't clear a pending stop
  start)
    rm -f "$STATE/stop"
    for w in $(seq -f "build-%g" 1 "$BUILDERS") review; do   # builders first, so review sees them and waits
      alive "$(worker_pid "$w")" && { echo "$w already running"; continue; }
      nohup bash "$0" worker "$w" >> "$STATE/loop.log" 2>&1 < /dev/null &
      disown || true
      echo "started $w"
      sleep 2   # stagger, so two builders don't read the board at the same instant
    done
    echo "Story Stick loop log: $STATE/loop.log" ;;
  stop)
    touch "$STATE/stop"; echo "Every worker will stop after its current step." ;;
  reset-in) reset_in "$2" ;;   # for tests: how long a limit message in log $2 makes the loop wait
  status)
    any=""
    for d in "$STATE"/*/; do
      w="$(basename "$d")"; alive "$(worker_pid "$w")" || continue
      any=1; echo "$w: running$([ -f "$d/card" ] && echo " on #$(cat "$d/card")")"
    done
    [ -n "$any" ] || echo "not running"
    [ -f "$STATE/loop.log" ] && tail -n 8 "$STATE/loop.log" || true ;;
  *) sed -n '2,22p' "$0"; exit 1 ;;
esac
