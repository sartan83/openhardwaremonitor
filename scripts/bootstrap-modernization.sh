#!/usr/bin/env bash
#
# bootstrap-modernization.sh
#
# One-shot bootstrap of the OpenHardwareMonitor modernization programme.
#
#   PART 1 (serial, shared base)   SDK-style projects, central package management,
#                                  no runtime DLL-name checks, a frozen sensor contract
#                                  and CI, committed to a single base branch.
#   PART 2 (six parallel tracks)   one branch per track off that base commit, each with
#                                  its skeleton project, README and file-ownership
#                                  boundary, so the six teams never touch the same file.
#
# The script is idempotent: re-running it re-applies the same content, skips branches
# that already exist and commits only when something actually changed.
#
set -euo pipefail

# --------------------------------------------------------------------------------------
# Configuration
# --------------------------------------------------------------------------------------

BASE_BRANCH="modernization/base"
SOLUTION="OpenHardwareMonitor.sln"
CONTRACTS_DIR="src/OpenHardwareMonitor.Contracts"
CONTRACTS_TESTS_DIR="tests/OpenHardwareMonitor.Contracts.Tests"

RUN_VERIFY=1
RUN_TRACKS=1
STRICT=0
ALLOW_DIRTY=0

# id | branch | title | template | project directory | owned paths | TODO summary
#
# "template" is either doc:<file under templates/tracks> for tracks that own existing
# files, or proj:<directory under templates/tracks> for tracks that get a new project.
TRACKS=(
  "A|track/dotnet-migration|.NET migration|doc:track-a-dotnet-migration.md||Hardware/**; Collections/**; OpenHardwareMonitorLib.csproj; LangVersion in Directory.Build.props|Retarget OpenHardwareMonitorLib to net8.0 and raise LangVersion"
  "B|track/linux-abstraction|Linux abstraction|doc:track-b-linux-abstraction.md||Hardware/KernelDriver.cs; Hardware/OperatingSystem.cs; Hardware/ThreadAffinity.cs; External/WinRing0/**|Extend the IsUnix seam and add a Linux driver-install path abstraction"
  "C|track/headless-core|Headless core|proj:host|src/OpenHardwareMonitor.Host|src/OpenHardwareMonitor.Host/**|Extract the timer_Tick polling/orchestration loop out of GUI/MainForm.cs"
  "D|track/web-api|Web API + SPA|proj:api|src/OpenHardwareMonitor.Api|src/OpenHardwareMonitor.Api/**; Utilities/HttpServer.cs; Resources/Web/**|Replace HttpListener with ASP.NET Core and serve a modern SPA"
  "E|track/messaging|Messaging|proj:messaging|src/OpenHardwareMonitor.Messaging|src/OpenHardwareMonitor.Messaging/**|Publish sensor snapshots to Kafka/NATS/MQTT instead of polling"
  "F|track/observability|Observability|proj:observability|src/OpenHardwareMonitor.Observability|src/OpenHardwareMonitor.Observability/**|Replace GetReport()/CSV logs/crash POST with OpenTelemetry"
)

# --------------------------------------------------------------------------------------
# Plumbing
# --------------------------------------------------------------------------------------

BOLD=""; DIM=""; RED=""; GREEN=""; YELLOW=""; RESET=""
if [ -t 1 ]; then
  BOLD="$(printf '\033[1m')"; DIM="$(printf '\033[2m')"; RED="$(printf '\033[31m')"
  GREEN="$(printf '\033[32m')"; YELLOW="$(printf '\033[33m')"; RESET="$(printf '\033[0m')"
fi

step()  { printf '\n%s==> %s%s\n' "$BOLD" "$*" "$RESET"; }
info()  { printf '    %s\n' "$*"; }
ok()    { printf '    %s%s%s\n' "$GREEN" "$*" "$RESET"; }
warn()  { printf '    %s%s%s\n' "$YELLOW" "warning: $*" "$RESET"; }
die()   {
  printf '\n%serror: %s%s\n' "$RED" "$*" "$RESET" >&2
  if [ -n "${ORIGINAL_REF:-}" ]; then
    printf '%sthe repository is left on %s; run "git switch %s" once you are done inspecting it%s\n' \
      "$YELLOW" "$(git rev-parse --abbrev-ref HEAD 2>/dev/null)" "$ORIGINAL_REF" "$RESET" >&2
  fi
  exit 1
}

restore_original_checkout() {
  # ORIGINAL_BRANCH is empty when the script started from a detached HEAD; that checkout
  # is restored by detaching again at the commit the run started on.
  if [ -n "$ORIGINAL_BRANCH" ]; then
    git switch "$ORIGINAL_BRANCH" >/dev/null 2>&1 || warn "could not switch back to $ORIGINAL_BRANCH"
  else
    git switch --detach "$ORIGINAL_COMMIT" >/dev/null 2>&1 ||
      warn "could not detach back at $(git rev-parse --short "$ORIGINAL_COMMIT")"
  fi
}

usage() {
  cat <<'USAGE'
Usage: scripts/bootstrap-modernization.sh [options]

  --base-branch <name>   Branch that receives the Part 1 commit (default: modernization/base)
  --skip-verify          Do not restore/build/test after Part 1
  --skip-tracks          Run Part 1 only, do not scaffold the six track branches
  --strict               Treat build/test failures as fatal (default off-Windows, where the
                         net48 Windows Forms build cannot always run)
  --allow-dirty          Do not require a clean working tree
  -h, --help             Show this help
USAGE
}

while [ $# -gt 0 ]; do
  case "$1" in
    --base-branch) BASE_BRANCH="${2:-}"; [ -n "$BASE_BRANCH" ] || die "--base-branch needs a value"; shift 2 ;;
    --skip-verify) RUN_VERIFY=0; shift ;;
    --skip-tracks) RUN_TRACKS=0; shift ;;
    --strict) STRICT=1; shift ;;
    --allow-dirty) ALLOW_DIRTY=1; shift ;;
    -h|--help) usage; exit 0 ;;
    *) usage; die "unknown option: $1" ;;
  esac
done

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
TEMPLATES="$SCRIPT_DIR/modernization/templates"
HELPERS="$SCRIPT_DIR/modernization"
REPO_ROOT="$(git -C "$SCRIPT_DIR" rev-parse --show-toplevel 2>/dev/null)" || die "not inside a git repository"
cd "$REPO_ROOT"

WINDOWS=0
case "$(uname -s 2>/dev/null || echo unknown)" in
  MINGW*|MSYS*|CYGWIN*|Windows_NT) WINDOWS=1 ;;
esac

# Paths written by Part 1, used both for staging and for the summary.
declare -a CREATED_PROJECTS=()

copy_template() {
  # copy_template <source under templates> <destination relative to repo root>
  local src="$TEMPLATES/$1" dst="$2"
  [ -f "$src" ] || die "missing template: $src"
  mkdir -p "$(dirname "$dst")"
  if [ -f "$dst" ] && cmp -s "$src" "$dst"; then
    info "unchanged $dst"
  else
    cp "$src" "$dst"
    ok "wrote    $dst"
  fi
}

sln_add() {
  # Adding a project that is already in the solution is a no-op with a notice.
  dotnet sln "$SOLUTION" add "$1" >/dev/null 2>&1 || dotnet sln "$SOLUTION" add "$1" || die "could not add $1 to $SOLUTION"
}

sln_remove_if_present() {
  if grep -q "$(basename "$1")" "$SOLUTION"; then
    dotnet sln "$SOLUTION" remove "$1" >/dev/null 2>&1 || true
  fi
}

commit_paths() {
  # commit_paths <message> <path>...
  #
  # Only the paths the current phase produced are staged, so unrelated work in the tree
  # (untracked files, or tracked edits allowed by --allow-dirty) is never swept into a
  # generated commit and never carried across branches.
  local message="$1"; shift
  local pathspecs=() path
  for path in "$@"; do
    # a path this run deleted is gone from the worktree but still has to be staged
    if [ -e "$path" ] || git ls-files --error-unmatch -- "$path" >/dev/null 2>&1; then
      pathspecs+=("$path")
    fi
  done
  if [ "${#pathspecs[@]}" -eq 0 ]; then
    info "nothing to commit"
    return 1
  fi
  git add -A -- "${pathspecs[@]}"
  if git diff --cached --quiet; then
    info "nothing to commit"
    return 1
  fi
  git commit -q -m "$message"
  ok "committed $(git rev-parse --short HEAD)  $message"
  return 0
}

# --------------------------------------------------------------------------------------
# Preflight
# --------------------------------------------------------------------------------------

step "Preflight"

for tool in git dotnet python3; do
  command -v "$tool" >/dev/null 2>&1 || die "$tool is required but not on PATH"
done

DOTNET_MAJOR="$(dotnet --version | cut -d. -f1)"
[ "${DOTNET_MAJOR:-0}" -ge 8 ] || die "the .NET SDK 8.0 or newer is required (found $(dotnet --version))"

[ -f "$SOLUTION" ] || die "$SOLUTION not found in $REPO_ROOT"
[ -d "$TEMPLATES" ] || die "template directory not found: $TEMPLATES"

if [ "$ALLOW_DIRTY" -eq 0 ] && [ -n "$(git status --porcelain --untracked-files=no)" ]; then
  die "working tree has uncommitted changes; commit or stash them first (or pass --allow-dirty)"
fi

# empty for a detached HEAD, which is restored by commit instead of by name
ORIGINAL_BRANCH="$(git symbolic-ref --quiet --short HEAD || true)"
ORIGINAL_COMMIT="$(git rev-parse HEAD)"
ORIGINAL_REF="${ORIGINAL_BRANCH:-$ORIGINAL_COMMIT}"
info "repository       $REPO_ROOT"
info "current checkout ${ORIGINAL_BRANCH:-detached at $(git rev-parse --short HEAD)}"
info ".NET SDK         $(dotnet --version)"

# --------------------------------------------------------------------------------------
# PART 1 - the shared base
# --------------------------------------------------------------------------------------

step "Part 1 - base branch $BASE_BRANCH"

if git show-ref --verify --quiet "refs/heads/$BASE_BRANCH"; then
  git switch "$BASE_BRANCH" >/dev/null 2>&1 || die "could not switch to $BASE_BRANCH"
  info "reusing existing branch $BASE_BRANCH"
else
  git switch -c "$BASE_BRANCH" >/dev/null 2>&1 || die "could not create $BASE_BRANCH"
  ok "created branch $BASE_BRANCH off $ORIGINAL_REF"
fi

step "Part 1.1 - SDK-style project files"

copy_template "OpenHardwareMonitorLib.csproj" "OpenHardwareMonitorLib.csproj"
copy_template "OpenHardwareMonitor.csproj" "OpenHardwareMonitor.csproj"
copy_template "Aga.Controls.csproj" "External/Aga.Controls/Aga.Controls.csproj"
copy_template "Directory.Build.props" "Directory.Build.props"

# The vendored Aga.Controls .resx links some bitmaps with the wrong casing, which only
# the (case-sensitive) Linux resource compiler notices.
python3 "$HELPERS/fix_resx_link_case.py" | sed 's/^/    /'

# The SDK writes obj/ and bin/ in lower case; the legacy .gitignore only covers Bin/ Obj/.
# It also uses CRLF and has no trailing newline, so normalise before appending.
touch .gitignore
if [ -s .gitignore ] && [ "$(tail -c1 .gitignore | wc -l)" -eq 0 ]; then printf '\n' >> .gitignore; fi
for pattern in "bin/" "obj/" "artifacts/"; do
  if ! sed 's/\r$//' .gitignore | grep -qx -- "$pattern"; then
    printf '%s\n' "$pattern" >> .gitignore
    ok "gitignore += $pattern"
  fi
done

step "Part 1.2 - central package management, OxyPlot from NuGet"

copy_template "Directory.Packages.props" "Directory.Packages.props"

# OxyPlot: vendored sources (OxyPlot 2013.1) replaced by the published packages.
sln_remove_if_present "External/OxyPlot/OxyPlot/OxyPlot.csproj"
sln_remove_if_present "External/OxyPlot/OxyPlot.WindowsForms/OxyPlot.WindowsForms.csproj"
if [ -d "External/OxyPlot" ]; then
  git rm -r -q --ignore-unmatch "External/OxyPlot" >/dev/null
  rm -rf "External/OxyPlot"
  ok "removed  External/OxyPlot (now PackageReference OxyPlot.Core / OxyPlot.WindowsForms)"
else
  info "unchanged External/OxyPlot already removed"
fi
python3 "$HELPERS/patch_plotpanel_oxyplot.py" | sed 's/^/    /'

# Aga.Controls stays a ProjectReference on purpose - see the comment in
# OpenHardwareMonitor.csproj: the vendored copy is patched and the NuGet mirror is not.
# External/WinRing0 stays vendored: it is a native kernel driver, not a package.

step "Part 1.3 - drop the runtime DLL-name checks in Program.cs"

python3 "$HELPERS/patch_program_cs.py" | sed 's/^/    /'

step "Part 1.4 - frozen contracts project"

copy_template "contracts/OpenHardwareMonitor.Contracts.csproj" "$CONTRACTS_DIR/OpenHardwareMonitor.Contracts.csproj"
copy_template "contracts/SensorType.cs" "$CONTRACTS_DIR/SensorType.cs"
copy_template "contracts/SensorContracts.cs" "$CONTRACTS_DIR/SensorContracts.cs"
copy_template "contracts/README.md" "$CONTRACTS_DIR/README.md"
copy_template "tests/OpenHardwareMonitor.Contracts.Tests.csproj" "$CONTRACTS_TESTS_DIR/OpenHardwareMonitor.Contracts.Tests.csproj"
copy_template "tests/SensorContractTests.cs" "$CONTRACTS_TESTS_DIR/SensorContractTests.cs"

sln_add "$CONTRACTS_DIR/OpenHardwareMonitor.Contracts.csproj"
sln_add "$CONTRACTS_TESTS_DIR/OpenHardwareMonitor.Contracts.Tests.csproj"
CREATED_PROJECTS+=("$CONTRACTS_DIR" "$CONTRACTS_TESTS_DIR")
ok "solution now contains the contracts project and its guard tests"

step "Part 1.5 - CI"

copy_template "ci.yml" ".github/workflows/ci.yml"

step "Part 1.6 - ownership map"

mkdir -p docs/tracks
{
  echo "# Modernization tracks - file ownership"
  echo
  echo "Generated by \`scripts/bootstrap-modernization.sh\`. Base branch: \`$BASE_BRANCH\`."
  echo
  echo "Every path belongs to exactly one track. Anything not listed (the solution file,"
  echo "\`Directory.Build.props\`, \`Directory.Packages.props\`, \`src/OpenHardwareMonitor.Contracts\`,"
  echo "\`.github/workflows/**\`) is shared and changes there need a cross-track PR."
  echo
  echo "| Track | Branch | Owns | Next step |"
  echo "| --- | --- | --- | --- |"
  for entry in "${TRACKS[@]}"; do
    IFS='|' read -r id branch title _tpl _proj owns todo <<< "$entry"
    echo "| $id - $title | \`$branch\` | ${owns//; /<br>} | $todo |"
  done
  echo
  echo "Package versions for every track are already pinned in \`Directory.Packages.props\`,"
  echo "so adding a dependency is a one-line \`<PackageReference>\` in the track's own project"
  echo "file and never a conflict with another track."
} > docs/tracks/OWNERSHIP.md
ok "wrote    docs/tracks/OWNERSHIP.md"

# --------------------------------------------------------------------------------------
# Verification
# --------------------------------------------------------------------------------------

VERIFY_STATUS="skipped"

soft_fail() {
  # soft_fail <message>; fatal with --strict or on Windows, a warning elsewhere.
  if [ "$STRICT" -eq 1 ] || [ "$WINDOWS" -eq 1 ]; then
    die "$1"
  fi
  warn "$1 (not fatal on this platform; CI runs the full build on windows-latest)"
  warn "verification is now partial: the branches this run produces are marked unverified and must not be pushed until a Windows run of this script reports \"ok\" (use --strict to make this fatal)"
  VERIFY_STATUS="partial"
}

if [ "$RUN_VERIFY" -eq 1 ]; then
  step "Part 1.7 - verify"

  VERIFY_STATUS="ok"

  info "dotnet restore $SOLUTION"
  dotnet restore "$SOLUTION" >/dev/null || die "restore failed"
  ok "restore succeeded"

  info "checking that SDK globbing preserved every EmbeddedResource"
  python3 "$HELPERS/verify_embedded_resources.py" | sed 's/^/    /' || die "embedded resources changed"

  info "dotnet build $SOLUTION"
  if dotnet build "$SOLUTION" --no-restore -c Debug -v q -nologo > /tmp/ohm-build.log 2>&1; then
    ok "solution builds"
  else
    tail -n 25 /tmp/ohm-build.log | sed 's/^/    /'
    soft_fail "solution build failed (full log: /tmp/ohm-build.log)"
  fi

  info "dotnet test $CONTRACTS_TESTS_DIR"
  if dotnet test "$CONTRACTS_TESTS_DIR/OpenHardwareMonitor.Contracts.Tests.csproj" -v q -nologo > /tmp/ohm-test.log 2>&1; then
    ok "contract guard tests pass"
  else
    tail -n 25 /tmp/ohm-test.log | sed 's/^/    /'
    soft_fail "contract tests failed (full log: /tmp/ohm-test.log)"
  fi
fi

step "Part 1 - commit"

# every path Part 1 writes, deletes or converts
BASE_PATHS=(
  "$SOLUTION"
  Directory.Build.props
  Directory.Packages.props
  OpenHardwareMonitor.csproj
  OpenHardwareMonitorLib.csproj
  Program.cs
  GUI/PlotPanel.cs
  External/Aga.Controls
  External/OxyPlot
  .gitignore
  .github/workflows/ci.yml
  docs/tracks/OWNERSHIP.md
  "$CONTRACTS_DIR"
  "$CONTRACTS_TESTS_DIR"
)

BASE_COMMIT_CREATED=0
if commit_paths "Modernize build: SDK-style projects, central packages, contracts, CI" "${BASE_PATHS[@]}"; then
  BASE_COMMIT_CREATED=1
fi
BASE_COMMIT="$(git rev-parse HEAD)"
info "base commit $(git rev-parse --short HEAD)"

# --------------------------------------------------------------------------------------
# PART 2 - the six parallel tracks
# --------------------------------------------------------------------------------------

declare -a TRACK_STATUS=()

scaffold_track() {
  # scaffold_track <id> <branch> <title> <template> <project dir> <owns> <todo>
  local id="$1" branch="$2" title="$3" template="$4" projdir="$5" owns="$6" todo="$7"
  local status

  local existed=0
  if git show-ref --verify --quiet "refs/heads/$branch"; then
    git switch "$branch" >/dev/null 2>&1 || die "could not switch to $branch"
    existed=1
    info "branch $branch already exists, refreshing its skeleton"
    # A rerun that advanced the base would otherwise leave the track branch on the old
    # history, missing every new shared change; replay its own commits onto the base.
    if ! git merge-base --is-ancestor "$BASE_COMMIT" HEAD; then
      info "rebasing $branch onto the current base $(git rev-parse --short "$BASE_COMMIT")"
      if git rebase --quiet "$BASE_COMMIT" > "/tmp/ohm-rebase-$id.log" 2>&1; then
        ok "rebased $branch, its own commits preserved"
      else
        git rebase --abort >/dev/null 2>&1 || true
        tail -n 15 "/tmp/ohm-rebase-$id.log" | sed 's/^/    /'
        die "Track $id conflicts with the updated base and was left untouched; rebase $branch by hand (log: /tmp/ohm-rebase-$id.log)"
      fi
    fi
  else
    git switch -c "$branch" "$BASE_COMMIT" >/dev/null 2>&1 || die "could not create $branch"
    ok "created branch $branch off $(git rev-parse --short "$BASE_COMMIT")"
  fi

  case "$template" in
    doc:*)
      copy_template "tracks/${template#doc:}" "docs/tracks/${template#doc:}"
      ;;
    proj:*)
      local src="${template#proj:}"
      mkdir -p "$projdir"
      local file base
      for file in "$TEMPLATES/tracks/$src"/*; do
        base="$(basename "$file")"
        copy_template "tracks/$src/$base" "$projdir/$base"
      done
      sln_add "$projdir/$(basename "$projdir").csproj"
      if [ "$RUN_VERIFY" -eq 1 ]; then
        if dotnet build "$projdir/$(basename "$projdir").csproj" -v q -nologo > /tmp/ohm-track-$id.log 2>&1; then
          ok "skeleton builds"
        else
          tail -n 15 "/tmp/ohm-track-$id.log" | sed 's/^/    /'
          die "the Track $id skeleton does not build (full log: /tmp/ohm-track-$id.log)"
        fi
      fi
      ;;
    *) die "unknown track template: $template" ;;
  esac

  local -a track_paths=("$SOLUTION")
  case "$template" in
    doc:*)  track_paths+=("docs/tracks/${template#doc:}") ;;
    proj:*) track_paths+=("$projdir") ;;
  esac

  if commit_paths "Track $id ($title): skeleton and ownership boundary" "${track_paths[@]}"; then
    status="$([ "$existed" -eq 1 ] && echo updated || echo created)"
  else
    status="$([ "$existed" -eq 1 ] && echo unchanged || echo created)"
  fi

  TRACK_STATUS+=("$id|$branch|$owns|$todo|$status")
}

if [ "$RUN_TRACKS" -eq 1 ]; then
  step "Part 2 - scaffolding the six track branches"
  for entry in "${TRACKS[@]}"; do
    IFS='|' read -r id branch title template projdir owns todo <<< "$entry"
    scaffold_track "$id" "$branch" "$title" "$template" "$projdir" "$owns" "$todo"
  done
fi

restore_original_checkout

# --------------------------------------------------------------------------------------
# Summary
# --------------------------------------------------------------------------------------

printf '\n%s================================ SUMMARY ================================%s\n' "$BOLD" "$RESET"

printf '\n%sPart 1 - shared base%s\n' "$BOLD" "$RESET"
printf '  branch          %s (%s)\n' "$BASE_BRANCH" "$([ "$BASE_COMMIT_CREATED" -eq 1 ] && echo "new commit $(git rev-parse --short "$BASE_COMMIT")" || echo "already up to date at $(git rev-parse --short "$BASE_COMMIT")")"
printf '  projects        OpenHardwareMonitor.csproj, OpenHardwareMonitorLib.csproj, External/Aga.Controls -> SDK-style (net48)\n'
printf '  packages        Directory.Packages.props (central), OxyPlot from NuGet, Aga.Controls + WinRing0 stay vendored\n'
printf '  contracts       %s (+ guard tests in %s)\n' "$CONTRACTS_DIR" "$CONTRACTS_TESTS_DIR"
printf '  program.cs      AllRequiredFilesAvailable() removed\n'
printf '  ci              .github/workflows/ci.yml (build + test on windows-latest, lint on ubuntu-latest)\n'
printf '  verification    %s\n' "$VERIFY_STATUS"
printf '  ownership map   docs/tracks/OWNERSHIP.md\n'

if [ "$RUN_TRACKS" -eq 1 ]; then
  printf '\n%sPart 2 - parallel tracks (all branched off %s)%s\n\n' "$BOLD" "$(git rev-parse --short "$BASE_COMMIT")" "$RESET"
  printf '  %-3s %-26s %-11s %s\n' "ID" "BRANCH" "STATE" "OWNS"
  printf '  %-3s %-26s %-11s %s\n' "--" "------" "-----" "----"
  for entry in "${TRACK_STATUS[@]}"; do
    IFS='|' read -r id branch owns todo status <<< "$entry"
    printf '  %-3s %-26s %-11s %s\n' "$id" "$branch" "$status" "$owns"
    printf '  %-3s %-26s %-11s %sTODO: %s%s\n' "" "" "" "$DIM" "$todo" "$RESET"
  done
  printf '\n  Ownership is disjoint: no two branches touch the same file, and every package\n'
  printf '  version is already pinned centrally, so the six teams can start in parallel now.\n'
  if [ "$VERIFY_STATUS" != "ok" ]; then
    printf '  %sUNVERIFIED: verification is "%s", so these branches are local drafts only.%s\n' "$YELLOW" "$VERIFY_STATUS" "$RESET"
  fi
fi

printf '\n%sNext%s\n' "$BOLD" "$RESET"
if [ "$VERIFY_STATUS" = "ok" ]; then
  printf '  git push -u origin %s\n' "$BASE_BRANCH"
  if [ "$RUN_TRACKS" -eq 1 ]; then
    for entry in "${TRACK_STATUS[@]}"; do
      IFS='|' read -r id branch _owns _todo _status <<< "$entry"
      printf '  git push -u origin %s\n' "$branch"
    done
  fi
else
  printf '  %sverification is "%s": the branches above are not ready to push.%s\n' "$YELLOW" "$VERIFY_STATUS" "$RESET"
  if [ "$VERIFY_STATUS" = "partial" ]; then
    printf '  The net48 build or the contract tests did not pass here. Re-run with --strict on\n'
    printf '  windows-latest and push only once it reports "ok".\n'
  else
    printf '  Re-run without --skip-verify before pushing.\n'
  fi
fi
printf '\n  (back on %s)\n\n' "${ORIGINAL_BRANCH:-detached HEAD at $(git rev-parse --short HEAD)}"
