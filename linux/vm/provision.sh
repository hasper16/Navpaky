#!/usr/bin/env bash
# Runs as root inside the virtual machine: installs a desktop and signs "tester" in at start.
set -euo pipefail
export DEBIAN_FRONTEND=noninteractive

# The generic kernel has the graphics, input and uinput modules the cloud kernel lacks.
common=(linux-generic python3-gi gir1.2-gtk-4.0 at-spi2-core dbus-user-session)
case $1 in
  gnome) packages=(gnome-session gnome-shell gdm3 gnome-terminal ibus dconf-cli) ;;
  plasma) packages=(plasma-desktop plasma-session-wayland kwin-wayland sddm konsole kdialog libgl1-mesa-dri) ;;
  *) echo "unknown desktop: $1" >&2; exit 2 ;;
esac
# A mirror that stalls would otherwise use up the job's time.
printf 'Acquire::http::Timeout "20";\nAcquire::Retries "5";\n' > /etc/apt/apt.conf.d/90-navpaky
apt-get -q update > /dev/null
apt-get -q -y install --no-install-recommends "${common[@]}" "${packages[@]}" > apt.log 2>&1 \
  || { tail -40 apt.log; exit 1; }

case $1 in
  gnome)
    mkdir -p /etc/gdm3 /etc/dconf/profile /etc/dconf/db/local.d
    printf '[daemon]\nAutomaticLoginEnable=true\nAutomaticLogin=tester\n' > /etc/gdm3/custom.conf
    printf 'user-db:user\nsystem-db:local\n' > /etc/dconf/profile/user
    cat > /etc/dconf/db/local.d/00-navpaky <<'EOF'
[org/gnome/desktop/input-sources]
sources=[('xkb', 'us'), ('xkb', 'ua')]
[org/gnome/desktop/session]
idle-delay=uint32 0
[org/gnome/shell]
enabled-extensions=['navpaky@hasper16.github.io']
welcome-dialog-last-shown-version='999'
EOF
    dconf update
    # GNOME Shell looks for new extensions only when it starts.
    extension=/usr/share/gnome-shell/extensions/navpaky@hasper16.github.io
    mkdir -p "$extension"
    install -m 644 extension.js metadata.json "$extension"
    ;;
  plasma)
    mkdir -p /etc/sddm.conf.d ~tester/.config
    printf '[Autologin]\nUser=tester\nSession=plasma\n' > /etc/sddm.conf.d/autologin.conf
    printf '[Layout]\nUse=true\nLayoutList=us,ua\n' > ~tester/.config/kxkbrc
    printf '[Daemon]\nAutolock=false\nLockOnResume=false\n' > ~tester/.config/kscreenlockerrc
    chown -R tester: ~tester/.config
    ;;
  *) ;; # refused above
esac
systemctl set-default graphical.target > /dev/null 2>&1
install -m 755 target.py /usr/local/bin/navpaky-target
