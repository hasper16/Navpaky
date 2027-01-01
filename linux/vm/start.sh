#!/usr/bin/env bash
# Starts a virtual machine that signs a user in to a GNOME or Plasma Wayland session.
# Usage: start.sh gnome|plasma DIR    (needs /dev/kvm; meant for a CI runner)
set -euo pipefail

desktop=$1
dir=$2
here=$(cd "$(dirname "$0")" && pwd)
image=https://cloud-images.ubuntu.com/resolute/current/resolute-server-cloudimg-amd64.img

mkdir -p "$dir"
cd "$dir"
curl --proto '=https' -sfL "$image" -o disk.img
qemu-img resize -q disk.img 16G
ssh-keygen -q -t ed25519 -N '' -f key
cat > user-data <<EOF
#cloud-config
users:
  - name: tester
    shell: /bin/bash
    sudo: ALL=(ALL) NOPASSWD:ALL
    ssh_authorized_keys: ["$(cat key.pub)"]
EOF
echo 'instance-id: navpaky' > meta-data
cloud-localds seed.img user-data meta-data

# The keyboard is a device of the machine, so the guest sees the keys of check.py as hardware.
qemu-system-x86_64 -enable-kvm -cpu host -smp 4 -m 8G -daemonize -display none \
  -drive file=disk.img,if=virtio -drive file=seed.img,if=virtio,format=raw \
  -device virtio-vga -device virtio-keyboard-pci \
  -netdev user,id=net,hostfwd=tcp:127.0.0.1:2222-:22 -device virtio-net-pci,netdev=net \
  -qmp unix:qmp.sock,server=on,wait=off -serial file:serial.log

cat > ssh_config <<EOF
Host guest
  HostName 127.0.0.1
  Port 2222
  User tester
  IdentityFile $PWD/key
  StrictHostKeyChecking no
  UserKnownHostsFile /dev/null
  LogLevel ERROR
  ConnectTimeout 5
  ControlMaster auto
  ControlPath $PWD/ssh.sock
  ControlPersist 60
EOF

wait_for() { # seconds, command in the guest
  local end=$((SECONDS + $1)) command=$2
  until ssh -F ssh_config guest "$command" > /dev/null 2>&1; do
    if ((SECONDS > end)); then
      echo "timed out waiting for: $command" >&2
      return 1
    fi
    sleep 1
  done
}

wait_for 120 true
scp -q -F ssh_config "$here/provision.sh" "$here/target.py" \
  "$here/../extension/extension.js" "$here/../extension/metadata.json" guest:
ssh -F ssh_config guest "sudo bash provision.sh $desktop"
ssh -F ssh_config guest 'sudo systemctl reboot' || true
ssh -F ssh_config -O exit guest 2> /dev/null || true
sleep 5
wait_for 120 'systemctl --user is-active graphical-session.target'
case $desktop in
  gnome) ssh -F ssh_config guest 'gnome-shell --version' ;;
  plasma) ssh -F ssh_config guest 'kwin_wayland --version' ;;
  *) ;; # provision.sh refused it already
esac
ssh -F ssh_config guest 'loginctl show-session $(loginctl list-sessions --no-legend | awk "/seat0/ {print \$1}") -p Type -p Desktop -p Class; uname -r'
