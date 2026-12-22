# Self-check for run-loop.sh batch_of with a stubbed gh: bash .claude/scripts/run-loop.test.sh .claude/scripts/run-loop.sh
set -u
eval "$(sed -n '/^BATCH_MAX=/,/^}/p' "$1")"
cfg() { echo r0bduff/c1x; }
gh() { case "$2" in */157) echo "batch:shell P1";; */158) echo "batch:shell P1";; */160) echo "batch:shell P1";; */161) echo "batch:shell P1";; */162) echo "batch:shell P2";; */163) echo "batch:other P1";; */170) echo " P1";; *) echo " ";; esac; }
check() { [ "$2" = "$3" ] && echo "ok: $1" || { echo "FAIL: $1 got '$2' want '$3'"; exit 1; }; }
check "groups same label and epic, max 3" "$(batch_of 157 " 157 158 162 163 160 161")" "157 158 160"
check "no label builds alone" "$(batch_of 170 " 170 157 158")" "170"
check "other epic or label left out" "$(batch_of 162 " 157 162 163")" "162"

# Test the actual scheduler with a fixed queue. No live board or model calls.
eval "$(sed -n '/^next_step() {/,/^}/p; /^merge_checked() (/,/^)/p; /^in_list()/p' "$1")"
STATE="$(mktemp -d)" || exit 1
trap 'rmdir "$STATE"' EXIT
MODE=dual; PROVIDER=claude; WORKER=claude-review; REPO=fixture
BOARD=(fake_board)
fake_board() {
  case "$1" in
    list) echo "11 12 13" ;;
    get) if [ "$2" = 11 ]; then echo Opus; else echo Sol; fi ;;
  esac
}
held() { printf '%s' "${reserved:-}"; }
pr_cards() { if [ "$1" = 11 ]; then echo 11; else echo '12 13'; fi; }
cooling() { [ "${paused:-}" = "$1" ]; }
check "Claude skips its own earlier card and reserves the whole Sol PR" "$(next_step demo)" "review 12 13"
reserved=$'12\n13'
check "leaves own PR for idle peer" "$(next_step demo)" "defer 11"
check "bounded fallback" "$(deferred=11 next_step demo)" "review 11"
check "no delay for a paused peer" "$(paused=codex next_step demo)" "review 11"
check "Codex prefers Opus PR" "$(PROVIDER=codex WORKER=codex-review next_step demo)" "review 11"

# A sent-back card waits for the builder that can resume it, unless that builder can't.
eval "$(sed -n '/^owner_will_resume() {/,/^}/p' "$1")"
alive() { [ -n "$1" ]; }; worker_pid() { echo "${up-1}"; }
echo "claude build-1 m s" > "$STATE/session-7"; echo why > "$STATE/why-7"
owns() { WORKER="${1:-build-2}" owner_will_resume 7 && echo yes || echo no; }
check "running owner keeps its card" "$(owns)" yes
check "owner does not skip itself" "$(owns build-1)" no
check "stopped owner releases it" "$(up='' owns)" no
check "paused provider releases it" "$(paused=claude owns)" no
rm "$STATE/why-7"; check "not sent back, nothing to wait for" "$(owns)" no
rm "$STATE/session-7"

# Simulate head changes between the end of CI and the final merge lock.
pr_state() { echo "$state"; }
gh() { echo merged; }
check "behind PR needs catch-up" "$(state='abc behind' merge_checked 1 abc || echo blocked)" blocked
check "different head needs fresh checks" "$(state='def clean' merge_checked 1 abc || echo blocked)" blocked
check "unchanged clean head merges" "$(state='abc clean' merge_checked 1 abc && echo yes)" yes

# Review effort: Opus never above medium, Codex reviews always low.
eval "$(sed -n '/^review_effort() {/,/^}/p; /^reset_in() {/,/^}/p' "$1")"
FULL_PATHS='^src/Plans\.Api/'; BOARD=(size_board)
size_board() { echo "$size"; }
model_for() { echo "$built"; }
gh() { echo "$file"; }
effort() { size="$1" built="$2" file="$3" PROVIDER="$4" review_effort 1 2; }
check "S card is low" "$(effort S sonnet web/a.ts claude)" low
check "S card touching the API is medium" "$(effort S sonnet src/Plans.Api/a.cs claude)" medium
check "XL card is medium" "$(effort XL sonnet src/Plans.Api/a.cs claude)" medium
check "card built on Opus is medium" "$(effort L opus web/a.ts claude)" medium
check "Codex review is low" "$(effort XL opus src/Plans.Api/a.cs codex)" low

# Codex's limit messages name the reset time; without it the loop retries every 15 minutes and gives up.
LIMIT_WAIT=900; LIMIT_SLACK=0; log="$STATE/limit.log"
trap 'rm -rf "$STATE"' EXIT
waits() { echo "You’ve hit your usage limit. Upgrade to Pro, visit https://x to purchase more credits or try again at $1." > "$log"; reset_in "$log"; }
near() { local got; got="$(waits "$1")"; [ "$got" -gt $(($2 - 90)) ] && [ "$got" -le "$2" ] && echo yes || echo "$got"; }
check "Codex reset later today or tomorrow" "$(near "$(date -d '+2 hours' '+%-I:%M %p')" 7200)" yes
check "Codex reset on another day" "$(near "$(LC_ALL=C date -d '+3 days' '+%b %-dth, %Y %-I:%M %p')" 259200)" yes
check "no reset time falls back" "$(waits soon)" 900
