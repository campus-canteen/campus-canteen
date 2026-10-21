#!/usr/bin/env bash
# PostToolUse hook (Edit|Write|MultiEdit): rejects the system clock in production code.
# Rule: every time-dependent decision uses TimeProvider (README §5). CI runs the same check.
# Exit 2 sends the message back to Claude so it fixes the code (or the skill) right away.

input=$(cat)

# Pull "file_path":"..." out of the hook JSON without needing jq. JSON escapes a Windows "\" as "\\": turn each
# escaped pair into one "/" first, then any lone "\" that is left, so C:\\Users\\x becomes C:/Users/x.
file=$(printf '%s' "$input" \
  | grep -o '"file_path"[[:space:]]*:[[:space:]]*"[^"]*"' \
  | head -n 1 \
  | sed -e 's/^"file_path"[[:space:]]*:[[:space:]]*"//' -e 's/"$//' -e 's#\\\\#/#g' -e 's#\\#/#g')

case "$file" in
  */src/*.cs) ;;
  *) exit 0 ;;
esac

[ -f "$file" ] || exit 0

hits=$(grep -nE '\bDateTime(Offset)?\.(Now|UtcNow|Today)\b' "$file")
if [ -n "$hits" ]; then
  {
    echo "Forbidden system clock in $file:"
    echo "$hits"
    echo "Use the injected TimeProvider instead (README §5: time rules are always computed from TimeProvider)."
  } >&2
  exit 2
fi

exit 0
