#!/bin/bash
# Asks for the page's password without showing it, and saves it on the Pi where the other services can't read it.
set -euo pipefail
PI="${PI:-homepi}"

read -rsp "New password for the page (at least 16 characters, such as four random words): " password; echo
[ "${#password}" -ge 16 ] || { echo "That needs at least 16 characters: anyone can download the locked file and try to guess it."; exit 1; }
read -rsp "Same again: " again; echo
[ "$password" = "$again" ] || { echo "Those didn't match. Nothing was changed."; exit 1; }
printf '%s\n' "$password" | ssh -o BatchMode=yes "$PI" 'umask 077; mkdir -p ~/.ssh/pi-status && cat > ~/.ssh/pi-status/password'
echo "Saved on the Pi."
