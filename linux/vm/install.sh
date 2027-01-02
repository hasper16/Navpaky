#!/usr/bin/env bash
# Puts the built prototype into the running virtual machine.
# Usage: install.sh DIR BINARIES LIBRARY
set -euo pipefail
config=$1/ssh_config
binaries=$2
library=$3
here=$(cd "$(dirname "$0")" && pwd)

scp -q -F "$config" "$binaries/navpaky-keys" "$binaries/navpaky-session" \
  "$binaries/navpaky-engine-test" "$library" "$here/../systemd/navpaky-keys.service" guest:
ssh -F "$config" guest 'set -e
  sudo install -m 755 navpaky-keys navpaky-session /usr/local/bin/
  # Only for the test program, which check.py puts in the helper'\''s place for one row.
  sudo install -D -m 644 -t /usr/local/lib/navpaky libnavpaky_engine.so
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
