#!/bin/bash
# Asks for the ntfy topic that alerts go to, without showing it, and gives it to GitHub and the Pi.
set -euo pipefail
PI="${PI:-homepi}"

read -rsp "ntfy topic (as it is in the app on your phone): " topic; echo
[[ "$topic" =~ ^[A-Za-z0-9_-]{16,64}$ ]] || { echo "Use 16 to 64 letters, numbers, dashes or underscores: anyone who guesses the topic can read your alerts."; exit 1; }
read -rsp "Same again: " again; echo
[ "$topic" = "$again" ] || { echo "Those didn't match. Nothing was changed."; exit 1; }
printf '%s' "$topic" | gh secret set NTFY_TOPIC --repo ElliottRW/pi-dashboard
echo "Saved on GitHub."
if printf '%s\n' "$topic" | ssh -o BatchMode=yes -o ConnectTimeout=8 "$PI" 'umask 077; mkdir -p ~/.ssh/pi-status && cat > ~/.ssh/pi-status/ntfy-topic' 2>/dev/null; then
  echo "Saved on the Pi."
else
  echo "Couldn't reach the Pi, so run this again at home to give it the topic too."
fi
