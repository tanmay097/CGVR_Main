#!/usr/bin/env bash
# -----------------------------------------------------------------------------
# bootstrap_unity.sh — run ONCE after Unity Hub has created the AlgoXR project.
#
#   1. Checks that CGVR/AlgoXR is a Unity 6 project.
#   2. Copies Tools/ProjectSkeleton/Assets/_Project into AlgoXR/Assets/
#      (folders, assembly definitions, setup script, smoke test). Existing files
#      are never overwritten.
#   3. Points git's "unityyamlmerge" driver at this machine's UnityYAMLMerge.
#   4. Deletes the skeleton so there is only one copy of each file in the repo.
#
# Usage (from anywhere):   ./Tools/bootstrap_unity.sh
# Safe to re-run: every step checks whether it has already been done.
# -----------------------------------------------------------------------------
set -euo pipefail

REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
PROJECT="$REPO_ROOT/AlgoXR"
SKELETON="$REPO_ROOT/Tools/ProjectSkeleton"
VERSION_FILE="$PROJECT/ProjectSettings/ProjectVersion.txt"
HUB_EDITORS="/Applications/Unity/Hub/Editor"

say()  { printf '\033[1;36m[bootstrap]\033[0m %s\n' "$*"; }
fail() { printf '\033[1;31m[bootstrap] ERROR:\033[0m %s\n' "$*" >&2; exit 1; }

# ---- 1. Validate the Unity project ------------------------------------------
[[ -f "$VERSION_FILE" ]] || fail "No Unity project at $PROJECT.
  Create it first: Unity Hub ▸ New project ▸ 'Universal 3D' ▸ name 'AlgoXR' ▸ location '$REPO_ROOT'."

UNITY_VERSION="$(awk '/^m_EditorVersion:/ {print $2}' "$VERSION_FILE")"
say "Unity project found (editor $UNITY_VERSION)."
[[ "$UNITY_VERSION" == 6000.* ]] || fail "Expected a Unity 6 (6000.x) project, found $UNITY_VERSION."

# ---- 2. Copy the skeleton into Assets/ --------------------------------------
if [[ -d "$SKELETON/Assets/_Project" ]]; then
    say "Copying Assets/_Project skeleton (existing files kept)…"
    rsync -a --ignore-existing "$SKELETON/Assets/" "$PROJECT/Assets/"
    rm -rf "$SKELETON"
    say "Skeleton copied and removed from Tools/."
else
    say "Skeleton already applied — skipping copy."
fi

# ---- 3. Configure Unity Smart Merge for this clone --------------------------
# Location differs between Unity versions, so try the known spots in order.
YAML_MERGE=""
for candidate in Helpers Tools Resources; do
    path="$HUB_EDITORS/$UNITY_VERSION/Unity.app/Contents/$candidate/UnityYAMLMerge"
    if [[ -x "$path" ]]; then YAML_MERGE="$path"; break; fi
done
if [[ -n "$YAML_MERGE" ]]; then
    git -C "$REPO_ROOT" config merge.unityyamlmerge.name "Unity SmartMerge"
    git -C "$REPO_ROOT" config merge.unityyamlmerge.driver "'$YAML_MERGE' merge -h -p --force %O %B %A %A"
    git -C "$REPO_ROOT" config merge.unityyamlmerge.recursive binary
    say "git merge driver → $YAML_MERGE"
else
    say "WARNING: UnityYAMLMerge not found in $HUB_EDITORS/$UNITY_VERSION (editor installed elsewhere?)."
    say "         Scenes will still work; only automatic scene merging is disabled."
fi

# ---- 4. Make sure LFS hooks exist in this clone -----------------------------
if command -v git-lfs >/dev/null 2>&1; then
    git -C "$REPO_ROOT" lfs install --local >/dev/null
    say "Git LFS hooks installed for this repo."
else
    fail "git-lfs is not installed. Run: brew install git-lfs"
fi

cat <<EOF

$(say "Done. Next steps in Unity:")
  1. Switch back to Unity and wait for scripts to compile.
  2. Menu  AlgoXR ▸ Setup ▸ 1. Apply Project Settings (macOS)   (restart if asked)
  3. Menu  AlgoXR ▸ Setup ▸ 2. Install Packages                  (accept prompts)
  4. Menu  AlgoXR ▸ Setup ▸ 3. Import XRI Samples
  5. Menu  AlgoXR ▸ Setup ▸ Verify Setup                         (expect all ✔)
EOF
