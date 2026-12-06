#!/usr/bin/env bash
# Puts a pretend team of agents on the pad for ~90 seconds so you can see every state and
# animation without running real agents. Cleans up after itself (Ctrl-C is fine too).
#   bash scripts/demo.sh
set -euo pipefail
DIR="$HOME/.agentboard/slots"
mkdir -p "$DIR"
KEYS=(demo-myapp demo-myapp--rev demo-billing demo-api demo-web demo-myapp--mig demo-docs demo-infra)
cleanup() { for k in "${KEYS[@]}"; do rm -f "$DIR/$k.json"; done; echo "demo agents removed"; }
trap cleanup EXIT

put() { # put key tool kind project agent_type state detail since [beats-json]
  printf '{"tool":"%s","kind":"%s","session":"%s","agent":"","agent_type":"%s","project":"%s","state":"%s","event":"%s","detail":"%s","tty":"","pid":0,"ts":%s,"since":%s,"beats":%s}\n' \
    "$2" "$3" "${1%%--*}" "$5" "$4" "$6" "$([ "$6" = needs_you ] && echo PermissionRequest)" "$7" "$(date +%s)" "$8" "${9:-[]}" > "$DIR/.$1.tmp"
  mv "$DIR/.$1.tmp" "$DIR/$1.json"
}

T0=$(date +%s)
put demo-billing claude session billing "" needs_you Bash $((T0 - 10))
put demo-myapp--mig claude subagent myapp migrator needs_you Write $((T0 - 150))
put demo-docs codex session docs "" idle "" $((T0 - 1200))
put demo-infra claude session infra "" error rate_limit $((T0 - 40))
echo "AgentPad demo running for 90 s: watch the keypad. Ctrl-C to stop."

for i in $(seq 0 89); do
  now=$(date +%s)
  busy="[$((now - 1)),$((now - 4)),$((now - 7)),$((now - 11))]"
  calm="[$((now - 14))]"
  put demo-myapp claude session myapp "" running Bash $((T0 - 130)) "$busy"
  put demo-myapp--rev claude subagent myapp code-reviewer running Grep $((T0 - 40)) "$( [ $((i % 6)) -lt 3 ] && echo "$busy" || echo "$calm")"
  put demo-web agy session web "" running edit_file $((T0 - 300)) "[]"
  if [ "$i" -lt 8 ]; then put demo-api codex session api "" running shell $((T0 - 60)) "$busy"
  elif [ "$i" -eq 8 ]; then put demo-api codex session api "" done "All tests pass" "$now"; fi
  sleep 1
done
