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

# Simulate head changes between the end of CI and the final merge lock.
pr_state() { echo "$state"; }
gh() { echo merged; }
check "behind PR needs catch-up" "$(state='abc behind' merge_checked 1 abc || echo blocked)" blocked
check "different head needs fresh checks" "$(state='def clean' merge_checked 1 abc || echo blocked)" blocked
check "unchanged clean head merges" "$(state='abc clean' merge_checked 1 abc && echo yes)" yes
