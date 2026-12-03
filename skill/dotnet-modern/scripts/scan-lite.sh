#!/bin/sh
# POSIX Lite scanner for dotnet-modern (rules SK038-R01 to SK038-R03)
set -eu

if [ "$#" -ne 1 ]; then
    echo "Usage: scan-lite.sh <path>" >&2
    exit 2
fi

target="$1"
if [ ! -e "$target" ]; then
    echo "Error: path does not exist: $target" >&2
    exit 2
fi

script_dir=$(dirname "$0")
awk_file="$script_dir/scan-lite.awk"

found=0
if [ -f "$target" ]; then
    case "$target" in
        *.cs)
            if ! awk -f "$awk_file" "$target"; then
                found=1
            fi
            ;;
    esac
else
    file_list=$(find "$target" -type f -name '*.cs' | LC_ALL=C sort)
    for file in $file_list; do
        if ! awk -f "$awk_file" "$file"; then
            found=1
        fi
    done
fi

if [ "$found" -ne 0 ]; then
    exit 1
fi
exit 0
