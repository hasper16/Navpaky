#!/usr/bin/python3
"""A window with one field that writes what the field holds to a file.

Usage: target.py KIND OUT
KIND is entry, view or password (GTK 4), or firefox-text, firefox-password, chromium-text or
chromium-password: a page with 5,000 elements around the field.
OUT gets the text, OUT.enter the text at the moment Enter arrived, OUT.active exists while the
field has the keyboard. Only the invented words of check.py are ever typed here.
"""

import http.server
import os
import pathlib
import subprocess
import sys

KIND, OUT = sys.argv[1], sys.argv[2]
PAGE = """<!doctype html><meta charset="utf-8"><title>target</title>
<body>%(filler)s<input id="field" type="%(type)s" autofocus>%(filler)s<script>
const field = document.getElementById('field');
let sent = '', active = false, busy = false;
async function post() {
  if (busy) return;
  busy = true;
  while (sent !== field.value) {
    sent = field.value;
    await fetch('/text', {method: 'POST', body: sent});
  }
  const now = document.hasFocus() && document.activeElement === field;
  if (now !== active) {
    active = now;
    await fetch('/active', {method: 'POST', body: active ? '1' : ''});
  }
  busy = false;
}
field.addEventListener('input', post);
setInterval(post, 50);
window.addEventListener('load', () => field.focus());
// Temporary: the way through a sign-in form, first the name and then the password.
const name = document.body.insertBefore(document.createElement('input'), document.body.firstChild);
setTimeout(() => name.focus(), 2000);
setTimeout(() => field.focus(), 3000);
</script>"""
BROWSERS = {
    "firefox": ["firefox", "--kiosk"],
    "chromium": ["chromium", "--no-first-run", "--no-default-browser-check",
                 "--password-store=basic", "--start-maximized"],
}


def save(suffix, text):
    path = pathlib.Path(OUT + suffix)
    part = pathlib.Path(OUT + suffix + ".part")
    part.write_text(text, encoding="utf-8")
    part.rename(path)


def set_active(active):
    if active:
        save(".active", "")
    else:
        pathlib.Path(OUT + ".active").unlink(missing_ok=True)


class Handler(http.server.BaseHTTPRequestHandler):
    def do_GET(self):
        known = self.path == "/"
        kind = "password" if KIND.endswith("password") else "text"
        page = PAGE % {"filler": "<p>filler</p>" * 2500, "type": kind} if known else ""
        self.answer(200 if known else 404, page.encode())

    def do_POST(self):
        text = self.rfile.read(int(self.headers["Content-Length"])).decode()
        if self.path == "/active":
            set_active(bool(text))
        else:
            save("", text)
        self.answer(200, b"")

    def answer(self, status, body):
        self.send_response(status)
        self.send_header("Content-Type", "text/html; charset=utf-8")
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def log_message(self, *_):
        """The log stays free of what the page sends."""


def browser(name):
    server = http.server.ThreadingHTTPServer(("127.0.0.1", 0), Handler)
    # Temporary: only the calls that carry no text.
    calls = r"zwp_text_input_v3[@#][0-9]+\.(enable|disable|set_content_type|enter|leave|commit|done)\("
    command = ["sh", "-c", f"\"$@\" 2>&1 | grep --line-buffered -oE '{calls}[^\"]*'", "sh"]
    with subprocess.Popen([*command, *BROWSERS[name], f"http://127.0.0.1:{server.server_port}/"],
                          env={**os.environ, "WAYLAND_DEBUG": "client"}):
        server.serve_forever()


def gtk():
    import gi

    gi.require_version("Gtk", "4.0")
    from gi.repository import Gtk

    def activate(app):
        window = Gtk.ApplicationWindow(application=app, title="target")
        window.set_default_size(600, 300)
        if KIND == "view":
            field = Gtk.TextView()
            buffer = field.get_buffer()
            buffer.connect("changed", lambda b: save("", b.get_text(*b.get_bounds(), True)))
        else:
            field = Gtk.PasswordEntry() if KIND == "password" else Gtk.Entry()
            field.connect("changed", lambda e: save("", e.get_text()))
            field.connect("activate", lambda e: save(".enter", e.get_text()))
        window.set_child(field)
        window.connect("notify::is-active", lambda *_: set_active(window.is_active()))
        window.present()
        field.grab_focus()

    app = Gtk.Application(application_id="io.github.hasper16.navpaky.target." + KIND)
    app.connect("activate", activate)
    app.run([])


if "-" in KIND:
    browser(KIND.split("-")[0])
else:
    gtk()
