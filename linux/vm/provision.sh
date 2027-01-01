#!/usr/bin/env bash
# Runs as root inside the virtual machine: installs a desktop and signs "tester" in at start.
set -euo pipefail
export DEBIAN_FRONTEND=noninteractive
desktop=$1
part=$2

# The generic kernel has the graphics, input and uinput modules the cloud kernel lacks.
packages=(linux-generic python3-gi gir1.2-gtk-4.0 at-spi2-core dbus-user-session)
case $desktop in
  gnome) packages+=(gnome-session gnome-shell gdm3 gnome-terminal ibus dconf-cli kdialog
      libqt6waylandclient6 libqt6wlshellintegration6) ;;
  plasma) packages+=(plasma-desktop plasma-session-wayland kwin-wayland sddm konsole kdialog libgl1-mesa-dri) ;;
  *) echo "unknown desktop: $desktop" >&2; exit 2 ;;
esac

retry() {
  local attempt
  for attempt in 1 2 3; do
    "$@" && return 0
    echo "attempt $attempt failed: $1 $2" >&2
    sleep 10
  done
  return 1
}

# A mirror that stalls would otherwise use up the job's time.
printf 'Acquire::http::Timeout "20";\nAcquire::Retries "5";\n' > /etc/apt/apt.conf.d/90-navpaky
retry apt-get -q update > /dev/null
retry apt-get -q -y install --no-install-recommends "${packages[@]}" > apt.log 2>&1 \
  || { tail -40 apt.log; exit 1; }

if [[ $part == browsers ]]; then
  # As Ubuntu ships them.
  snap wait system seed.loaded
  retry snap install firefox > /dev/null
  retry snap install chromium > /dev/null
  # The same Firefox under another name, as LibreWolf and Tor Browser are; outside of the snap it
  # needs the system's libraries.
  retry apt-get -q -y install --no-install-recommends libgtk-3-0t64 libasound2t64 >> apt.log 2>&1 \
    || { tail -40 apt.log; exit 1; }
  cp -r /snap/firefox/current/usr/lib/firefox /opt/otherfox
  cp /opt/otherfox/firefox /opt/otherfox/otherfox
fi
mkdir -p /etc/firefox/policies
cat > /etc/firefox/policies/policies.json <<'EOF'
{"policies": {"OverrideFirstRunPage": "", "SkipTermsOfUse": true, "DontCheckDefaultBrowser": true,
  "DisableTelemetry": true, "OfferToSaveLogins": false}}
EOF

case $desktop in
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
    install -m 644 extension.js measure.js metadata.json "$extension"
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
