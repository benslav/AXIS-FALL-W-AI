#!/usr/bin/env bash
# Makes the Windows + Linux test build in Builds/syncthing-builds (see SyncthingBuild.cs).
# Builds from a copy of the project, so it works while the Unity Editor is open and leaves the
# working tree alone. It includes uncommitted changes, but not unsaved ones in the Editor.
# Set UNITY to the Editor's path if Unity Hub keeps it somewhere unusual.
set -euo pipefail

repo=$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)
copy="$repo/Builds/.syncthing-project"
log="$repo/Builds/syncthing-build.log"
version=$(sed -n 's/^m_EditorVersion: //p' "$repo/ProjectSettings/ProjectVersion.txt" | tr -d '\r')
unity="${UNITY:-$HOME/Unity/Hub/Editor/$version/Editor/Unity}"
[[ -x "$unity" ]] || { echo "Unity $version not found at $unity" >&2; exit 1; }

# The copy imports the project itself the first time. Don't fill its Library from another project's:
# that loses the links to the game's scripts, and the build starts to a black screen.
mkdir -p "$copy"
exec 9>"$repo/Builds/.syncthing-build.lock"
flock -n 9 || { echo "A test build is already running." >&2; exit 1; }

for dir in Assets Packages ProjectSettings; do
    rsync -a --delete "$repo/$dir/" "$copy/$dir/"
done

# The map builders remember what they have built in Unity's per-user preferences. Use a copy of
# those, or this run would mark a changed map as rebuilt and the real Editor would skip it.
prefs="$copy/.data"
mkdir -p "$prefs/unity3d"
if [[ -f "$HOME/.local/share/unity3d/prefs" ]]; then
    cp "$HOME/.local/share/unity3d/prefs" "$prefs/unity3d/prefs"
fi

echo "Building $(git -C "$repo" rev-parse --abbrev-ref HEAD)... (log: $log)"
if XDG_DATA_HOME="$prefs" AXISFALL_REPO="$repo" AXISFALL_SYNC_DIR="$repo/Builds/syncthing-builds" \
    "$unity" -batchmode -projectPath "$copy" -executeMethod SyncthingBuild.Build -logFile "$log" 9>&-; then
    cat "$repo/Builds/syncthing-builds/Linux/BUILD.txt"
else
    echo "Build failed:" >&2
    grep -E 'error CS|\[Build\]|\[Syncthing\]|Shader error|No valid Unity|another Unity instance' "$log" | sort -u | head -30 >&2 || true
    exit 1
fi
