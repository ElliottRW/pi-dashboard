#!/bin/bash
# Builds the app on the Mac and sends it to the Pi. Safe to run again for each update.
set -euo pipefail
cd "$(dirname "$0")/.."
PI="${PI:-homepi}"

dotnet publish src/PiStatus -c Release -r linux-arm64 --self-contained -p:PublishSingleFile=true -o publish --nologo -v quiet
ssh -n -o BatchMode=yes "$PI" 'mkdir -p -m 700 ~/pi-status/bin ~/pi-status/data && mkdir -p ~/.config/systemd/user'
rsync -az publish/pi-status "$PI:pi-status/bin/"
rsync -az pi/pi-status.service pi/pi-status.timer "$PI:.config/systemd/user/"
ssh -n -o BatchMode=yes "$PI" 'systemctl --user daemon-reload'
echo "Sent. If it's new, switch it on with: ssh homepi systemctl --user enable --now pi-status.timer"
