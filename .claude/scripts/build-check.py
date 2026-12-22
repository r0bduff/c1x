#!/usr/bin/env python3
"""build-check.py - the build skill's step 7 self-check, as a script (adapted from DevStride's gate scripts, MIT).

Usage: python3 .claude/scripts/build-check.py <spec path> "<Agent>" [<base ref>]
  <spec path>  the card's requirement file, e.g. docs/requirements/EP-Tote-Wall/CR-08_Tote-wall-width-limit.md
  <Agent>      the card's Agent field: "Back end" or "Front end"
  <base ref>   default origin/release/<board.sh release>
       python3 .claude/scripts/build-check.py --self-test

Checks the branch's diff against the base:
  - lane: Back end stays out of web/ except web/src/app/api/ and web/ files the spec names;
    Front end stays in web/ (plus its own spec's notes);
  - requirements: nothing under docs/requirements/ or docs/adr/ changes except the spec's own
    `## Implementation notes` / `## Fix notes` section and below.
Prints `BUILD-CHECK: PASS` or `BUILD-CHECK: FAIL` with one line per problem. Exit 0 / 1; 2 = can't run.
"""
import re, subprocess, sys

NOTES = re.compile(r"^## (Implementation notes|Fix notes)\s*$", re.M)
REQ_DIRS = ("docs/requirements/", "docs/adr/")


def above_notes(text):
    m = NOTES.search(text)
    return text[: m.start()] if m else text


def problems(files, spec, agent, spec_text, old_spec, new_spec):
    out = []
    named = set(re.findall(r"web/[\w./-]+", spec_text))
    for f in files:
        if f.startswith(REQ_DIRS):
            if f != spec:
                out.append(f"{f}: requirement files other than the card's own spec never change in a build")
            continue
        if agent == "Back end" and f.startswith("web/") and not f.startswith("web/src/app/api/") and f not in named:
            out.append(f"{f}: back-end card outside its lane (web/ only for the generated client or a file the spec names)")
        if agent == "Front end" and not f.startswith("web/"):
            out.append(f"{f}: front-end card outside its lane (web/ only)")
    if spec in files and above_notes(old_spec) != above_notes(new_spec):
        out.append(f"{spec}: only its '## Implementation notes' / '## Fix notes' section may change")
    return out


def git(*args):
    return subprocess.run(["git", *args], capture_output=True, text=True, check=True).stdout


def self_test():
    spec = "docs/requirements/EP-X/ST-01_A.md"
    old = "# ST-01\nAC1 do it, see web/src/app/x.ts\n## Implementation notes\n"
    assert problems(["src/Plans.Core/A.cs", spec], spec, "Back end", old, old, old + "built it\n") == []
    assert problems(["web/src/app/x.ts", "web/src/app/api/c.ts"], spec, "Back end", old, old, old) == []
    assert len(problems(["web/src/app/y.ts"], spec, "Back end", old, old, old)) == 1
    assert len(problems(["src/Plans.Api/B.cs"], spec, "Front end", old, old, old)) == 1
    assert len(problems(["docs/requirements/EP-X/golden-cases.json"], spec, "Back end", old, old, old)) == 1
    assert len(problems([spec], spec, "Back end", old, old, old.replace("do it", "do less"))) == 1
    print("build-check self-test: ok")


def main(argv):
    if argv[:1] == ["--self-test"]:
        return self_test() or 0
    if len(argv) < 2 or argv[1] not in ("Back end", "Front end"):
        print(__doc__.split("\n\n")[1]); return 2
    spec, agent = argv[0], argv[1]
    try:
        base = argv[2] if len(argv) > 2 else "origin/release/" + subprocess.run(
            ["bash", ".claude/scripts/board.sh", "release"], capture_output=True, text=True, check=True).stdout.strip()
        files = [f for f in git("diff", "--name-only", f"{base}...HEAD").splitlines() if f]
        new_spec = git("show", f"HEAD:{spec}")
        old_spec = git("show", f"{git('merge-base', base, 'HEAD').strip()}:{spec}")
    except subprocess.CalledProcessError as e:
        print(f"BUILD-CHECK: NOT RUN ({(e.stderr or str(e)).strip().splitlines()[-1]})"); return 2
    found = problems(files, spec, agent, new_spec, old_spec, new_spec)
    print("BUILD-CHECK: " + ("FAIL" if found else f"PASS ({len(files)} files in lane, requirements untouched)"))
    for p in found:
        print("- " + p)
    return 1 if found else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
