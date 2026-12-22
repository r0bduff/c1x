# End-to-end check of run-loop.sh with a fake GitHub (gh), board and Claude, and a real git origin.
#   bash .claude/scripts/run-loop.flow.test.sh
# Proves the loop itself claims, branches, pushes, opens the PR, moves cards and merges, and what it
# does when a build makes no commit, a review sends a card back, or CI is red.
set -u
SRC="$(cd "$(dirname "$0")/../.." && pwd)"
T="$(mktemp -d)"; trap 'rm -rf "$T"' EXIT
fail() { echo "FAIL: $*"; tail -n 30 "$S/out" 2>/dev/null; exit 1; }
ok() { echo "ok: $*"; }

# --- a repo with release/0.4.0 holding one spec, cloned as the loop's checkout ---
git init -q --bare "$T/origin.git"
git clone -q "$T/origin.git" "$T/repo" 2>/dev/null
cd "$T/repo"
git config user.email t@t; git config user.name t
mkdir -p .claude/scripts docs/requirements/EP-Demo
cp "$SRC/.claude/story-stick.json" .claude/
echo "# ST-01" > docs/requirements/EP-Demo/ST-01_Demo.md
echo "# ST-02" > docs/requirements/EP-Demo/ST-02_Demo.md
echo ".uat/" > .gitignore
git add -A; git commit -qm base; git push -q origin HEAD:refs/heads/release/0.4.0 HEAD:refs/heads/main
cp "$SRC/.claude/scripts/run-loop.sh" .claude/scripts/

# --- fakes: state lives in $T/s ---
S="$T/s"; mkdir -p "$S/board" "$S/bin" "$S/pr" "$S/comments"
cat > "$S/board.sh" <<'EOF'
#!/usr/bin/env bash
S="$FAKE_S"; d() { mkdir -p "$S/board/$1"; echo "$S/board/$1"; }
key() { case "$1" in backlog) echo Backlog;; ready) echo Ready;; inProgress) echo "In progress";; inReview) echo "In review";; uat) echo "In UAT";; *) echo "$1";; esac; }
in_status() { for c in "$S"/board/*/; do n="$(basename "$c")"; [ "$(cat "$c/Status" 2>/dev/null)" = "$1" ] && echo "$n"; done | sort -n; }
case "$1" in
  release) echo 0.4.0 ;;
  questions) cat "$S/questions" 2>/dev/null || true ;;
  list) in_status "$(key "$2")" ;;
  ready) for n in $(in_status Ready); do grep -qx "$n" "$S/questions" 2>/dev/null || echo "$n"; done ;;
  get) cat "$(d "$2")/$3" 2>/dev/null || true ;;
  set) if [ "$3" = Model ] && [ "${FAKE_STALE_MODEL:-}" = "$2" ]; then exit 0; fi
       echo "$4" > "$(d "$2")/$3" ;;
  clear) rm -f "$(d "$2")/$3" ;;
  status) key "$3" > "$(d "$2")/Status" ;;
esac
EOF
cat > "$S/bin/gh" <<'EOF'
#!/usr/bin/env bash
S="$FAKE_S"; R=r0bduff/c1x
case "$OSTYPE" in msys*) jq() { command jq -b "$@"; } ;; esac
jqarg() { local a; while [ $# -gt 0 ]; do [ "$1" = --jq ] && { echo "$2"; return; }; shift; done; echo .; }
farg() { local k="$1"; shift; while [ $# -gt 0 ]; do case "$1" in -f|-F) case "$2" in "$k="*) v="${2#*=}"; [ "${v:0:1}" = @ ] && v="$(cat "${v:1}")"; printf '%s' "$v"; return;; esac;; esac; shift; done; }
sha() { git --git-dir="$FAKE_ORIGIN" rev-parse "refs/heads/$1" 2>/dev/null || echo 0000; }
prjson() { jq -n --arg b "$(cat "$S/pr/$1/body")" --arg h "$(cat "$S/pr/$1/head")" --arg s "$(sha "$(cat "$S/pr/$1/head")")" \
  --arg st "${FAKE_STATE:-clean}" --argjson n "$1" '{number:$n, body:$b, head:{ref:$h, sha:$s}, mergeable_state:$st}'; }
if [ "$1" = api ]; then
  shift; m=GET; [ "$1" = -X ] && { m="$2"; shift 2; }; path="$1"; shift; q="$(jqarg "$@")"; p="${path#repos/$R/}"
  [ "$m" = GET ] && printf '%s\n' "$@" | grep -qxE -- '-f|-F' && m=POST   # like gh: fields mean POST
  echo "$m $p" >> "$S/calls"
  case "$m $p" in
    "POST graphql") [ -f "$S/offline" ] && { rm "$S/offline"; exit 1; }; echo true ;;   # offline: fails once
    "GET issues/"*"/comments"*) n="${p#issues/}"; n="${n%%/*}"; cat "$S/comments/$n" 2>/dev/null | jq -rs "$q" ;;
    "POST issues/"*"/comments"|"GET issues/"*"/comments") n="${p#issues/}"; n="${n%%/*}"
       id=$(( $(cat "$S/comment-id" 2>/dev/null || echo 0) + 1 )); echo "$id" > "$S/comment-id"
       jq -n --arg b "$(farg body "$@")" --argjson id "$id" '{id:$id, body:$b}' >> "$S/comments/$n" ;;
    "GET issues/"*) n="${p#issues/}"; jq -n --arg n "$n" --argjson l "$(cat "$S/labels-$n" 2>/dev/null | jq -Rn '[inputs]')" \
       '{parent_issue_url:"parent", title:("EP-Demo/ST-01: Demo #"+$n), body:("Text\n\nSpec: [docs/requirements/EP-Demo/ST-01_Demo.md](https://x)\n"), labels:[$l[]|{name:.}]}' |
       { if [ "${STORY_STICK_PROVIDER:-}" = dual ] && [ "$n" = 2 ]; then sed s/ST-01/ST-02/g; else cat; fi; } | jq -r "$q" ;;
    "POST pulls") n=$(( $(ls "$S/pr" | wc -l) + 100 )); mkdir -p "$S/pr/$n"; farg head "$@" > "$S/pr/$n/head"; farg body "$@" > "$S/pr/$n/body"; echo open > "$S/pr/$n/state"; jq -n --argjson n "$n" '{number:$n}' | jq -r "$q" ;;
    "PATCH pulls/"*) n="${p#pulls/}"; farg body "$@" > "$S/pr/$n/body" ;;
    "PUT pulls/"*"/update-branch") : ;;
    "PUT pulls/"*"/merge") n="${p#pulls/}"; n="${n%%/*}"; [ "${FAKE_MERGE:-ok}" = ok ] || exit 1
       if [ "${STORY_STICK_PROVIDER:-}" = dual ]; then
         mkdir "$S/merging" || touch "$S/collision"
         sleep 2; rmdir "$S/merging"
       fi
       echo merged > "$S/pr/$n/state" ;;
    "GET pulls/"*) prjson "${p#pulls/}" | jq -r "$q" ;;
    "GET commits/"*"/check-runs"*) jq -n --arg c "${FAKE_CI:-success}" '{check_runs:[{id:1, name:"CI passed", status:"completed", conclusion:$c}]}' | jq -r "$q" ;;
    "DELETE git/refs/heads/"*) : ;;
    *) echo "fake gh: unhandled $m $p" >&2; exit 1 ;;
  esac
  exit 0
fi
case "$1 $2" in
  "pr list") for d in "$S"/pr/*/; do [ -d "$d" ] && [ "$(cat "$d/state")" = open ] && prjson "$(basename "$d")"; done | jq -rs "$(jqarg "$@")" ;;
  "pr view") prjson "$3" | jq -r "$(jqarg "$@")" ;;
  "pr diff") echo web/src/x.ts ;;
  "issue edit") echo "$3" >> "$S/questions"; echo "$3" >> "$S/labels-$3" ;;
  "issue comment") : ;;
  *) echo "fake gh: unhandled $*" >&2; exit 1 ;;
esac
EOF
cat > "$S/claude" <<'EOF'
#!/usr/bin/env bash
[ "$1" = --help ] && exit 0   # the loop asks which flags this CLI knows; not a session
[ "$1" = --version ] && { echo "${FAKE_CLI:-2.1.354} (Claude Code)"; exit 0; }
prompt="$2"; echo "$*" >> "$FAKE_S/claude-calls"
if [ -n "${FAKE_LIMIT_ONCE:-}" ] && [ ! -f "$FAKE_S/limited" ]; then   # stop mid-task, work half done
  touch "$FAKE_S/limited"; echo "half done" > half.txt
  echo "{\"result\":\"Claude AI usage limit reached|$(( $(date +%s) + 2 ))\",\"session_id\":\"sess-42\",\"modelUsage\":{}}"; exit 1
fi
case "$*" in *--resume*) [ "${FAKE_RESUME:-}" != fail ] || { echo "No conversation found" >&2; exit 1; } ;; esac
[ -f half.txt ] && case "$*" in *"--resume sess-42"*) git add half.txt; git commit -qm "Finish after the limit. Card: #4"; echo '{"result":"done","modelUsage":{}}'; exit 0 ;; esac
case "$prompt" in
  /review-code*) pr="${prompt#/review-code }"; pr="${pr%% *}"
     if [ "${FAKE_BARRIER:-}" = 1 ]; then
       echo "${FAKE_PROVIDER:-claude}" >> "$FAKE_S/reviewer-$pr"
       for i in {1..40}; do
         [ -f "$FAKE_S/reviewer-100" ] && [ -f "$FAKE_S/reviewer-101" ] && break
         sleep 1
       done
       [ "$i" -lt 40 ] || touch "$FAKE_S/serial"
     fi
     gh api "repos/r0bduff/c1x/issues/$pr/comments" -f body="REVIEW: ${FAKE_VERDICT:-PASS}" >/dev/null ;;
  *) if [ "${FAKE_BUILD:-commit}" = commit ]; then
       echo "built $(date +%s%N)" >> built.txt; git add built.txt; git commit -qm "Build. Card: #1"
       mkdir -p .uat; printf '## What changes\nIt works.\n' > .uat/pr-body.md
     fi ;;
esac
jq -nc --arg r "${FAKE_RESULT:-done}" --arg s "${FAKE_SESSION:-}" '{result:$r, modelUsage:{}} + (if $s == "" then {} else {session_id:$s} end)'
EOF
chmod +x "$S/board.sh" "$S/bin/gh" "$S/claude"
cat > "$S/codex" <<'EOF'
#!/usr/bin/env bash
[ "$1" = login ] && exit 0
echo "$*" >> "$FAKE_S/codex-calls"
prompt="$(cat)"; prompt="${prompt##*$'\n'}"
[[ "${FAKE_RESUME:-}" == fail && "$*" == *" resume "* ]] && { echo "$*" >> "$FAKE_S/claude-calls"; echo "no such session" >&2; exit 1; }
echo '{"type":"thread.started","thread_id":"sess-42"}'
args=()
[[ "$*" == *"resume sess-42"* ]] && args=(--resume sess-42)
if FAKE_PROVIDER=codex "$FAKE_S/claude" -p "$prompt" "${args[@]}" >/dev/null; then
  echo '{"type":"turn.completed","usage":{}}'
else
  echo '{"type":"turn.failed","error":{"message":"Usage limit reached"}}'
  exit 1
fi
EOF
chmod +x "$S/codex"
export STORY_STICK_CODEX="$S/codex"
normal=Sonnet; strong=Opus
if [ "${STORY_STICK_PROVIDER:-claude}" = codex ]; then normal=Sol; strong=Astra; fi
export FAKE_S="$S" FAKE_ORIGIN="$T/origin.git" PATH="$S/bin:$PATH" STORY_STICK_BOARD="bash $S/board.sh" \
  STORY_STICK_CLAUDE="$S/claude" STORY_STICK_POLL=0 STORY_STICK_TICK=0 STORY_STICK_LIMIT_WAIT=0
B() { bash "$S/board.sh" "$@"; }
loop() { bash .claude/scripts/run-loop.sh worker "$1" >> "$S/out" 2>&1; }
state() { cat "$S/pr/$1/state"; }

if [ "${STORY_STICK_PROVIDER:-}" = dual ]; then
  export STORY_STICK_MAX_STEPS=1 STORY_STICK_TICK=1
  STORY_STICK_MAX_STEPS=0 bash .claude/scripts/run-loop.sh --provider dual start > "$S/start" || fail "dual start"
  for w in claude-build-1 codex-build-1 claude-review codex-review; do
    grep -qx "started $w" "$S/start" || fail "missing $w"
  done
  for i in {1..30}; do
    [ "$(grep -c 'reached 0 steps' .uat/loop/loop.log)" = 4 ] && break
    sleep 1
  done
  [ "$(grep -c 'reached 0 steps' .uat/loop/loop.log)" = 4 ] || fail "dual workers failed to launch"
  ok "dual start launches one builder and reviewer per provider"
  for n in 1 2; do B set "$n" Size S; B status "$n" ready; done
  loop claude-build-1 & a=$!
  loop codex-build-1 & b=$!
  wait "$a" && wait "$b" || fail "dual builders"
  [ "$(B get 1 Model)" != "$(B get 2 Model)" ] && [ "$(state 101)" = open ] || fail "two distinct builds"
  ok "builders claimed different cards"
  FAKE_BARRIER=1 loop claude-review & a=$!
  FAKE_BARRIER=1 loop codex-review & b=$!
  wait "$a" && wait "$b" || fail "dual review workers"
  for pr in 100 101; do
    n="$(sed -n 's/^Card: #//p' "$S/pr/$pr/body")"
    case "$(B get "$n" Model):$(cat "$S/reviewer-$pr")" in Sonnet:codex|Sol:claude) ;; *) fail "wrong reviewer for $pr";; esac
    [ "$(state "$pr")" = merged ] && [ "$(B get "$n" Status)" = 'In UAT' ] || fail "merge $pr"
  done
  [ ! -f "$S/collision" ] && [ ! -f "$S/serial" ] || fail "review or merge concurrency"
  ok "parallel opposite-provider reviews and serialized merges"
  B set 1 Model Sonnet; B status 1 inReview
  echo "Card: #1" > "$S/pr/100/body"; echo open > "$S/pr/100/state"
  FAKE_LIMIT_ONCE=1 STORY_STICK_LIMIT_WAIT=120 loop codex-review & a=$!
  for i in {1..60}; do [ -f .uat/loop/codex-review/cooldown ] && break; sleep 1; done
  [ -f .uat/loop/codex-review/cooldown ] || fail "missing provider cooldown"
  B status 3 ready
  loop codex-build-1 & b=$!
  loop claude-review || fail "fallback review"
  touch .uat/loop/stop; wait "$a" && wait "$b" || fail "cooldown stop"
  [ "$(B get 3 Status)" = Ready ] || fail "builder ignored reviewer cooldown"
  [ "$(state 100)" = merged ] && [ "$(B get 1 Model)" = Sonnet ] || fail "fallback failed"
  ok "review limit releases PR for same-provider fallback without rewriting Model"
  echo 1 > .uat/loop/codex-review/cooldown
  rm -f .uat/loop/stop
  loop codex-build-1 || fail "expired pause"
  [ "$(B get 3 Model)" = Sol ] && [ "$(B get 3 Status)" = "In review" ] || fail "cooldown did not expire"
  ok "provider-wide cooldown expires and new work resumes"
  # Nobody runs: start clears a killed worker's locks. Both reviewers are gone, so a builder with only
  # an In review card left finishes instead of waiting for them forever.
  mkdir .uat/loop/pick.lock .uat/loop/merge.lock
  STORY_STICK_MAX_STEPS=0 bash .claude/scripts/run-loop.sh --provider dual start >/dev/null
  [ ! -e .uat/loop/pick.lock ] && [ ! -e .uat/loop/merge.lock ] || fail "stale locks survived start"
  for i in {1..30}; do [ "$(grep -c 'reached 0 steps' .uat/loop/loop.log)" = 8 ] && break; sleep 1; done
  timeout 60 bash .claude/scripts/run-loop.sh worker claude-build-1 >> "$S/out" 2>&1 || fail "builder waits with no reviewer left"
  ok "start clears stale locks; a builder doesn't wait for reviewers that are gone"
  exit 0
fi

# 1. Ready card: the loop claims, builds, pushes, opens the PR and moves it to In review.
B set 1 Size S; B status 1 ready
loop build-1
[ "$(B get 1 Model)" = "$normal" ] || fail "wrong implementation model"
if [ "$normal" = Sol ]; then grep -q -- '-m gpt-6.2-sol' "$S/codex-calls" || fail "expected Sol"; fi
[ "$(B get 1 Status)" = "In review" ] || fail "built card is '$(B get 1 Status)', want In review"; ok "build moves the card to In review"
git --git-dir="$T/origin.git" rev-parse -q --verify refs/heads/story/EP-Demo/ST-01 >/dev/null || fail "branch not pushed"; ok "branch story/EP-Demo/ST-01 pushed"
grep -q '^Card: #1$' "$S/pr/100/body" && grep -q 'It works.' "$S/pr/100/body" || fail "PR body: $(cat "$S/pr/100/body")"; ok "PR opened with the Card line and the session's description"

# 2. Review PASS with CI green: merged, card In UAT.
loop review
[ "$(B get 1 Model)" = "$normal" ] || fail "review overwrote builder"
if [ "$normal" = Sol ]; then grep -q -- '-m gpt-6.3-astra' "$S/codex-calls" || fail "expected Astra review"; fi
[ "$(state 100)" = merged ] || fail "PR not merged"; [ "$(B get 1 Status)" = "In UAT" ] || fail "card is '$(B get 1 Status)'"; ok "PASS + green CI merges and moves the card to In UAT"

# 3. Review PASS but CI red: not merged, card back to In progress, unclaimed, with a note.
B set 2 Size S; B status 2 ready; rm -rf "$S/pr/100"
git --git-dir="$T/origin.git" update-ref -d refs/heads/story/EP-Demo/ST-01
loop build-1; pr=$(ls "$S/pr" | sort -n | tail -1)
FAKE_CI=failure STORY_STICK_MAX_STEPS=1 loop review
[ "$(state "$pr")" = open ] || fail "red CI merged"; [ "$(B get 2 Status)" = "In progress" ] && [ -z "$(B get 2 "Claimed by")" ] || fail "red CI left card '$(B get 2 Status)' claimed '$(B get 2 "Claimed by")'"
grep -q 'CI passed.*failed' "$S/comments/$pr" || fail "no send-back note"; ok "red CI sends the card back to a builder with the failing check"

# 4. The sent-back card is rebuilt on the same branch and PR; then SENT BACK by review.
FAKE_VERDICT="SENT BACK fix the thing" loop review   # review worker builds sent-back cards when no builder runs
[ "$(B get 2 Status)" = "In progress" ] || fail "SENT BACK left '$(B get 2 Status)'"
[ "$(ls "$S/pr" | wc -l)" = 1 ] || fail "a rebuild opened a second PR"; ok "rebuild reuses the PR; SENT BACK returns the card"

# 5. A build that makes no commit: no PR change, claim released, card waits for the next builder.
FAKE_BUILD=none STORY_STICK_MAX_STEPS=1 loop build-1
[ "$(B get 2 Status)" = "In progress" ] && [ -z "$(B get 2 "Claimed by")" ] || fail "no-commit build left '$(B get 2 Status)' / '$(B get 2 "Claimed by")'"; ok "a build with no commit releases its claim"

# 6. A card that keeps bouncing (red CI after every rebuild) is parked after 3 send-backs, not looped on.
B status 2 inReview; FAKE_CI=failure loop review
grep -qx 2 "$S/questions" || fail "bouncing card never parked"; ok "a card sent back 3 times is parked for Robert"

# 7. A card with no spec file on the release is asked about, not built.
cat > "$S/bin/specless" <<'EOF'
EOF
B set 3 Size S; B status 3 ready; rm -f "$S/board/2/Status"
sed -i 's#ST-01_Demo.md#ST-09_Missing.md#' "$S/bin/gh"
STORY_STICK_MAX_STEPS=1 loop build-1
grep -qx 3 "$S/questions" || fail "specless card not asked about"; [ "$(B get 3 Status)" = Ready ] || fail "specless card moved"; ok "a card without a spec gets a question, not a build"

# 8. The usage limit stops a build mid-task: the loop waits, resumes the same session, and the
#    half-done work is finished and shipped, not thrown away or rebuilt from scratch.
sed -i 's#ST-09_Missing.md#ST-01_Demo.md#' "$S/bin/gh"; rm -f "$S/board/3/Status"
B set 4 Size S; B set 4 Model Opus; B status 4 ready
FAKE_LIMIT_ONCE=1 STORY_STICK_LIMIT_SLACK=0 loop build-1
[ "$(B get 4 Model)" = "$strong" ] || fail "wrong strong builder"
grep -q -- '--resume sess-42' "$S/claude-calls" || fail "limit didn't resume the same session"
[ "$(B get 4 Status)" = "In review" ] || fail "card after limit is '$(B get 4 Status)'"
git --git-dir="$T/origin.git" show "refs/heads/story/EP-Demo/ST-01:half.txt" >/dev/null 2>&1 || fail "half-done work lost"
ok "a build stopped by the usage limit resumes its own session and ships the half-done work"

# 9. A worker killed mid-build leaves its card In progress, claimed by the loop, with a commit it never
#    pushed. Another worker picks the card up and carries on from that commit instead of resetting it.
#    (git branch -f also fails if a finished step left the branch checked out in its worktree.)
git --git-dir="$T/origin.git" update-ref -d refs/heads/story/EP-Demo/ST-01; git fetch -q origin
c=$(git commit-tree -p origin/release/0.4.0 -m "Unpushed. Card: #5" "origin/release/0.4.0^{tree}")
git branch -f story/EP-Demo/ST-01 "$c" || fail "a finished step left the branch checked out"
B set 5 Size S; B status 5 inProgress; B set 5 "Claimed by" loop-build-2
STORY_STICK_MAX_STEPS=1 loop build-1
[ "$(B get 5 Status)" = "In review" ] || fail "stranded card is '$(B get 5 Status)'"
git --git-dir="$T/origin.git" merge-base --is-ancestor "$c" refs/heads/story/EP-Demo/ST-01 || fail "unpushed commit reset away"
ok "a card stranded by a dead worker is rebuilt on top of its unpushed commit"

# 10. A review whose answer only mentions the usage limit is not a limit stop. GitHub refuses the
#     merge 3 times, so the card stays In review; the next pass merges without a second review.
resumes="$(grep -c -- '--resume' "$S/claude-calls")"
STORY_STICK_MAX_STEPS=1 FAKE_MERGE=no FAKE_RESULT=$'Fixed it.\nThe old code missed "usage limit reached" lines.' loop review
[ "$(grep -c -- '--resume' "$S/claude-calls")" = "$resumes" ] || fail "a review mentioning the usage limit was treated as a limit stop"
pr=101; [ "$(state $pr)" = open ] && [ "$(B get 4 Status)" = "In review" ] || fail "refused merge left #4 $(B get 4 Status)"  # #4 reviews first (lowest number)
reviews=$(grep -c '^-p /review-code' "$S/claude-calls")
STORY_STICK_MAX_STEPS=1 loop review
[ "$(state "$pr")" = merged ] || fail "approved PR not merged on the next pass"
[ "$(grep -c '^-p /review-code' "$S/claude-calls")" = "$reviews" ] || fail "an approved PR was reviewed again"
ok "an approved PR the merge refused is merged next time without a second review; limit words in an answer are not a limit"

# 11. GitHub can't be read for a moment: the worker says so, waits and carries on instead of finishing early.
B set 6 Size S; B status 6 ready; touch "$S/offline"
B set 7 Size M; B set 7 Model Astra; B status 7 ready
for n in 6 7; do echo batch:demo > "$S/labels-$n"; done
STORY_STICK_MAX_STEPS=1 STORY_STICK_TICK=1 loop build-1
grep -q "GitHub can't be read" "$S/out" || fail "worker didn't report that GitHub can't be read"
[ "$(B get 6 Status)" = "In review" ] || fail "card after the outage is '$(B get 6 Status)'"
ok "a worker waits out a GitHub outage or an empty allowance, then builds"

for n in 6 7; do
  [ "$(B get "$n" Model)" = "$strong" ] && [ "$(B get "$n" Status)" = "In review" ] || fail "batch model or status on #$n"
done
ok "mixed batch records the same strong builder on both cards"
B status 8 ready
before="$(wc -l < "$S/claude-calls")"
FAKE_STALE_MODEL=8 STORY_STICK_MAX_STEPS=1 loop build-1 && fail "stale model did not stop worker"
[ -z "$(B get 8 'Claimed by')" ] && [ "$before" = "$(wc -l < "$S/claude-calls")" ] || fail "unverified build started or held claim"
ok "unverified Model releases the claim before invoking the builder"
if [ "$normal" = Sonnet ]; then
  FAKE_CLI=2.1.200 loop build-1 && fail "an old CLI was allowed to run"
  grep -q "older than 2.1.354" "$S/out" || fail "no message about the old CLI"
  grep -q -- '--model claude-sonnet-5-6' "$S/claude-calls" && grep -q -- '--model claude-opus-5-6' "$S/claude-calls" || fail "expected the 5.6 models"
  grep -- '--model claude-opus' "$S/claude-calls" | grep -qE -- '--effort (high|xhigh|max)' && fail "Opus ran above medium"
  ok "sessions run on the 5.6 models, Opus never above medium, and an old CLI is refused"
fi
# 12. A sent-back card goes back into the session that built it.
rm -rf "$S/board"/* "$S/questions" "$S"/labels-* "$S"/pr/* .uat/loop/sent-back-* .uat/loop/session-* .uat/loop/why-*
export FAKE_SESSION=sess-7 STORY_STICK_MAX_STEPS=1
id=sess-7; [ "$normal" = Sol ] && id=sess-42
calls() { tail -n +$((mark + 1)) "$S/claude-calls"; }
mark_calls() { mark="$(wc -l < "$S/claude-calls")"; }
bounce() { rm -f .uat/loop/sent-back-20; FAKE_CI=failure loop review; [ "$(B get 20 Status)" = "In progress" ] || fail "not sent back"; mark_calls; }
B set 20 Size S; B status 20 ready; loop build-1
grep -qx "${STORY_STICK_PROVIDER:-claude} build-1 [^ ]* $id" .uat/loop/session-20 || fail "session not saved: $(cat .uat/loop/session-20 2>&1)"
bounce
mkdir -p .uat/loop/build-1/lock; echo $$ > .uat/loop/build-1/lock/pid
loop build-2; rm -rf .uat/loop/build-1/lock
[ -z "$(calls)" ] && [ "$(B get 20 Status)" = "In progress" ] || fail "another builder took a card its running owner can resume"
loop build-1
calls | grep -q -- "resume $id" && calls | grep -q 'was sent back' || fail "sent-back card didn't resume: $(calls)"
[ "$(B get 20 Status)" = "In review" ] && [ ! -f .uat/loop/why-20 ] || fail "resumed build left '$(B get 20 Status)'"
ok "a sent-back card resumes its builder's session"
bounce; FAKE_RESUME=fail loop build-1
grep -q "couldn't resume session $id" "$S/out" && calls | grep -q 'Build card' && [ "$(B get 20 Status)" = "In review" ] || fail "failed resume didn't fall back"
ok "a session that can't be resumed is replaced by a fresh one"
bounce; loop build-2
calls | grep -q 'Build card' && ! calls | grep -q -- "resume $id" || fail "another worker resumed the session"
ok "only the worker that built a card resumes it"
bounce; B set 20 Model Opus; B set 20 Model Astra; loop build-2
! calls | grep -q -- "resume $id" || fail "resumed across a model change"
ok "a changed model starts a fresh session"
loop review
[ "$(B get 20 Status)" = "In UAT" ] && [ ! -f .uat/loop/session-20 ] || fail "session kept after the merge"
B set 21 Size S; B status 21 ready; loop build-1; [ -f .uat/loop/session-21 ] || fail "no session for #21"
FAKE_CI=failure STORY_STICK_SEND_BACKS=1 loop review
grep -qx 21 "$S/questions" && [ ! -f .uat/loop/session-21 ] && [ ! -f .uat/loop/why-21 ] || fail "session kept after parking"
ok "merge and park delete the saved session"
# 13. Paused: a card already started still finishes, a Ready card waits until resume.
rm -rf "$S/board"/* "$S/questions" "$S"/labels-* "$S"/pr/*
lp() { bash .claude/scripts/run-loop.sh "$@" > /dev/null; }
B set 30 Size S; B status 30 ready; loop build-1
B set 31 Size S; B status 31 ready; lp pause
STORY_STICK_TICK=1 loop build-1 & a=$!
loop review
[ "$(B get 30 Status)" = "In UAT" ] || fail "a pause held back a started card: $(B get 30 Status)"
sleep 3
kill -0 "$a" 2>/dev/null && [ "$(B get 31 Status)" = Ready ] || fail "paused builder ended or took #31: $(B get 31 Status)"
lp resume; wait "$a"
[ "$(B get 31 Status)" = "In review" ] || fail "resume didn't take #31: $(B get 31 Status)"
lp pause; lp stop; [ ! -f .uat/loop/pause ] && [ -f .uat/loop/stop ] || fail "stop left the pause"
ok "pause finishes started cards and takes no new one; resume carries on; stop clears it"
echo "all flow checks passed"
