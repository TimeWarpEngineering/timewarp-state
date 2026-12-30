#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
mode=${1:-state}
case "$mode" in
  state|diagnostics)
    if [[ ! -d bin/mediator/.git ]]; then
      git clone --depth 1 --branch v15.0.0-beta.13 https://github.com/TimeWarpEngineering/timewarp-mediator.git bin/mediator
    fi
    if [[ $(git -C bin/mediator rev-parse HEAD) != 291f2ebbcb366bf243ab95635891ababd85f357c ]]; then
      echo 'Expected Mediator v15.0.0-beta.13 in bin/mediator' >&2
      exit 1
    fi
    ;;
  baseline) ;;
  *) echo 'Usage: ./run.sh [state|baseline|diagnostics]' >&2; exit 2 ;;
esac
dotnet publish probe.csproj -c Release -p:Baseline="$([[ $mode == baseline ]] && echo true || echo false)" \
  -p:Diagnostics="$([[ $mode == diagnostics ]] && echo true || echo false)" -o "bin/site-$mode"
exec python3 -m http.server "${PORT:-8188}" --bind 127.0.0.1 --directory "bin/site-$mode"
