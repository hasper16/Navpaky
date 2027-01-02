#!/usr/bin/python3
"""A window with one field that writes what the field holds to a file.

Usage: target.py KIND OUT
KIND is a GTK 4 field: entry, view, password, pin, hidden (it only hides its text) or undescribed
(not on the accessibility bus). Or it is two fields, where the app moves the focus to the second
one after so many characters: moves1, moves3, or secret3, whose second one is a Password Field. Or
it is a page with 5,000 elements around the field: firefox-text, firefox-password, chromium-text,
chromium-password, or firefox-signin, which has a field for the name before the password and starts
there.
OUT gets the text, OUT.second that of the second field, OUT.enter the text at the moment Enter
arrived, OUT.active exists while the window has the keyboard. Only the invented words of check.py
are ever typed here.
"""

import http.server
import os
import pathlib
import subprocess
import sys

KIND, OUT = sys.argv[1], sys.argv[2]
PAGE = """<!doctype html><meta charset="utf-8"><title>target</title>
<body>%(filler)s%(name)s<input id="field" type="%(type)s" autofocus>%(filler)s<script>
const field = document.getElementById('field');
const first = document.querySelector('input');
let sent = '', active = false, busy = false;
async function post() {
  if (busy) return;
  busy = true;
  while (sent !== field.value) {
    sent = field.value;
    await fetch('/text', {method: 'POST', body: sent});
  }
  const now = document.hasFocus() && document.activeElement === first;
  if (now !== active) {
    active = now;
    await fetch('/active', {method: 'POST', body: active ? '1' : ''});
  }
  busy = false;
}
field.addEventListener('input', post);
setInterval(post, 50);
window.addEventListener('load', () => first.focus());
</script>"""
BROWSERS = {
    "firefox": ["firefox", "--kiosk"],
    "chromium": ["chromium", "--no-first-run", "--no-default-browser-check",
                 "--password-store=basic", "--start-maximized", "--new-window"],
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
        values = {
            "filler": "<p>filler</p>" * 2500,
            "name": "<input autofocus>" if KIND.endswith("signin") else "",
            "type": "text" if KIND.endswith("text") else "password",
        }
        page = PAGE % values if known else ""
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
    with subprocess.Popen([*BROWSERS[name], f"http://127.0.0.1:{server.server_port}/"]):
        server.serve_forever()


def two_fields(first):
    """The app moves the focus itself, as forms for codes do."""
    from gi.repository import Gtk

    length = int(KIND[-1])
    second = Gtk.PasswordEntry() if KIND.startswith("secret") else Gtk.Entry()
    second.connect("changed", lambda e: save(".second", e.get_text()))
    first.connect("changed", lambda e: len(e.get_text()) == length and second.grab_focus())
    box = Gtk.Box()
    box.append(first)
    box.append(second)
    return box


def gtk():
    if KIND == "undescribed":
        os.environ["GTK_A11Y"] = "none"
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
            if KIND in ("hidden", "pin"):
                field.set_visibility(False)
            if KIND == "pin":
                field.set_input_purpose(Gtk.InputPurpose.PIN)
            field.connect("changed", lambda e: save("", e.get_text()))
            field.connect("activate", lambda e: save(".enter", e.get_text()))
        window.set_child(two_fields(field) if KIND[-1].isdigit() else field)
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
