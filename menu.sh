#!/usr/bin/env bash
# Series Organizer - developer menu (Linux / macOS).
# Windows counterpart: menu.cmd

cd "$(dirname "$0")" || exit 1

if ! command -v dotnet >/dev/null 2>&1; then
    echo "The .NET SDK was not found. Install the .NET 10 SDK (see global.json)." >&2
    exit 1
fi

APP="SeriesOrganizer.App"

run_step() {
    echo
    echo ">>> $*"
    "$@"
    local code=$?
    echo
    if [ "$code" -eq 0 ]; then
        echo "Done."
    else
        echo "FAILED (exit code $code)."
    fi
}

while true; do
    echo
    echo "=============================="
    echo " Series Organizer"
    echo "=============================="
    echo " 1) Build   - Debug"
    echo " 2) Build   - Release"
    echo " 3) Run     - Debug"
    echo " 4) Run     - Release"
    echo " 5) Test    - Release"
    echo " 0) Quit"
    echo
    read -r -p "Choose an option: " choice || exit 0

    case "$choice" in
        1) run_step dotnet build SeriesOrganizer.sln -c Debug ;;
        2) run_step dotnet build SeriesOrganizer.sln -c Release ;;
        3) run_step dotnet run --project "$APP" -c Debug ;;
        4) run_step dotnet run --project "$APP" -c Release ;;
        5) run_step dotnet test -c Release ;;
        0|q|Q) exit 0 ;;
        *) echo "Invalid choice: $choice" ;;
    esac
done
