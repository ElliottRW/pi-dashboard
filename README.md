# Pi dashboard

A private web page showing how the Raspberry Pi (`homepi`) is doing, from anywhere: temperature, power, load,
memory, storage, every service with its latest log, and recent errors.

Page: <https://elliottrw.github.io/pi-dashboard/>

    Pi: every 10 minutes, a timer runs pi-status
      -> reads the sensors, services and logs
      -> locks it all with your password (AES-256)
      -> pushes the locked file to this repository's data branch
    Phone: the page downloads the locked file and opens it with the same password

Readings are usually 5 to 15 minutes old: up to 10 for the timer, and GitHub can hold a file for about 5 more.
There is no VPN, and no port is opened to the Pi.

## What to know

- **The repository is public, so anyone can download the locked file.** Only the password protects it. Use four or
  more random words that you use nowhere else.
- **Power is a guide.** The Pi can only measure its own supply rails, not USB devices or losses in the plug, so the
  wall figure is higher.
- **If the Pi, your internet or GitHub goes down**, the page keeps the last reading and warns you after 30 minutes.
- New services appear by themselves if their files are in `~/.config/systemd/user` or `/etc/systemd/system`.
- Each run takes a second or two at the lowest priority, and starts at 3, 13, 23... minutes past, clear of jobs on the hour.

## Setting it up

You need the .NET 11 SDK and Node 26 on the Mac. Nothing extra is installed on the Pi. From this folder:

1. Send the app:
   ```bash
   pi/deploy.sh
   ```
2. Choose the password. It is saved in `~/.ssh/pi-status`, away from the Pi's other services:
   ```bash
   pi/set-password.sh
   ```
3. Make a key that can write to this repository only:
   ```bash
   ssh homepi "ssh-keygen -q -t ed25519 -N '' -C 'homepi pi-status' -f ~/.ssh/pi-status/id_ed25519 && cat ~/.ssh/pi-status/id_ed25519.pub"
   ```
   Add the line it prints on GitHub under **Settings → Deploy keys**, with write access.
4. On GitHub, under **Settings → Pages**, publish the `main` branch's `/docs` folder.
5. Switch it on:
   ```bash
   ssh homepi systemctl --user enable --now pi-status.timer
   ```

## Everyday use

- Update the app: `pi/deploy.sh`. Update the page: push `docs/` to `main`.
- Change the password: `pi/set-password.sh`. Every device asks for it again after the next run.
- Is it working? `ssh homepi systemctl --user list-timers pi-status.timer`
- What went wrong? `ssh homepi journalctl USER_UNIT=pi-status.service + _SYSTEMD_USER_UNIT=pi-status.service -n 30`
- See a snapshot unlocked: `ssh homepi pi-status/bin/pi-status print pi-status/data`
- Pause it: `ssh homepi systemctl --user disable --now pi-status.timer`

## Tests

```bash
dotnet build -warnaserror && dotnet test --collect:"XPlat Code Coverage"
```

```bash
node --test --experimental-test-coverage --test-coverage-include='docs/js/*.js' tests/site/*.test.mjs
```

## Files

`src/PiStatus/` the app (C#, no packages) · `docs/` the web page (plain JavaScript, no packages) · `pi/` the Pi's
scripts and timer · `tests/`
