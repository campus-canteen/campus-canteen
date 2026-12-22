#!/usr/bin/env bash
# Runs a command with the shared development secrets in its environment (D76, README §17). Nothing decrypted is
# written to disk. Example, from the repository root:
#   tools/with-secrets.sh dotnet run --project src/CampusCanteen.Api --launch-profile http-live-mail
# sops hands the command to the system's shell as one line, so an argument with a space in it is not supported.
set -euo pipefail

file="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)/secrets/dev.enc.env"

if [ $# -eq 0 ]; then
  echo "Usage: tools/with-secrets.sh <command> [arguments]" >&2
  exit 2
fi
if ! command -v sops >/dev/null; then
  echo "sops is not installed, or this terminal is older than its install: see README §17." >&2
  exit 1
fi
if ! sops decrypt "$file" >/dev/null 2>&1; then
  echo "Your age key cannot decrypt secrets/dev.enc.env. Check that your key is where README §17 says, and that M1 added its public half to .sops.yaml." >&2
  exit 1
fi

exec sops exec-env "$file" "$*"
