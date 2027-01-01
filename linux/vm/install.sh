#!/usr/bin/env bash
# Puts the built prototype into the running virtual machine.
# Usage: install.sh gnome|plasma DIR BINARIES
set -euo pipefail
here=$(cd "$(dirname "$0")" && pwd)
guest() { ssh -F "$2/ssh_config" guest "$1"; }

scp -q -F "$2/ssh_config" "$3/navpaky-keys" "$3/navpaky-session" "$here/navpaky-keys.service" \
  "$here/../extension/extension.js" "$here/../extension/metadata.json" guest:
guest 'set -e
  sudo install -m 755 navpaky-keys navpaky-session /usr/local/bin/
  sudo install -m 644 navpaky-keys.service /etc/systemd/system/
  # Its own account without a login: membership in "input" stays out of the user'\''s session.
  sudo useradd --system --shell /usr/sbin/nologin navpaky
  echo uinput | sudo tee /etc/modules-load.d/navpaky.conf > /dev/null
  echo "KERNEL==\"uinput\", OWNER=\"navpaky\", MODE=\"0600\"" \
    | sudo tee /etc/udev/rules.d/70-navpaky.rules > /dev/null
  sudo modprobe uinput
  sudo udevadm control --reload
  sudo udevadm trigger --settle --name-match=uinput
  sudo systemctl daemon-reload
  sudo systemctl enable -q navpaky-keys' "$2"

if [[ $1 == gnome ]]; then
  # GNOME Shell looks for new extensions only when it starts.
  guest 'dir=/usr/share/gnome-shell/extensions/navpaky@hasper16.github.io
    sudo mkdir -p "$dir"
    sudo install -m 644 extension.js metadata.json "$dir"
    sudo systemctl restart gdm3' "$2"
  for _ in $(seq 60); do
    sleep 1
    guest 'busctl --user call org.gnome.Shell /io/github/hasper16/Navpaky \
      io.github.hasper16.Navpaky Active' "$2" > /dev/null 2>&1 && exit 0
  done
  guest 'journalctl --user -b --no-pager | grep -i -A5 navpaky | tail -30' "$2"
  echo "the extension did not start" >&2
  exit 1
fi
