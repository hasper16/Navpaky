#!/usr/bin/env bash
# Puts the built prototype into the running virtual machine.
# Usage: install.sh DIR BINARIES
set -euo pipefail
config=$1/ssh_config
binaries=$2
here=$(cd "$(dirname "$0")" && pwd)

scp -q -F "$config" "$binaries/navpaky-keys" "$binaries/navpaky-session" \
  "$here/../systemd/navpaky-keys.service" guest:
ssh -F "$config" guest 'set -e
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
  sudo systemctl enable -q navpaky-keys'
