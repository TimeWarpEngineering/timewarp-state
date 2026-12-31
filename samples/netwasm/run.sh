#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
mode=${1:-state}
case "$mode" in
  state|baseline|diagnostics) ;;
  *) echo 'Usage: ./run.sh [state|baseline|diagnostics]' >&2; exit 2 ;;
esac
dotnet publish probe.csproj -c Release -p:Baseline="$([[ $mode == baseline ]] && echo true || echo false)" \
  -p:Diagnostics="$([[ $mode == diagnostics ]] && echo true || echo false)" -o "bin/site-$mode"
exec python3 -m http.server "${PORT:-8188}" --bind 127.0.0.1 --directory "bin/site-$mode"
