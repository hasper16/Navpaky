#!/usr/bin/python3
"""A window with one field that writes what the field holds to a file.

Usage: target.py entry|view|password OUT
OUT gets the text, OUT.enter the text at the moment Enter arrived, OUT.active exists while the
field has the keyboard. Only the invented words of check.py are ever typed here.
"""

import pathlib
import sys

import gi

gi.require_version("Gtk", "4.0")
from gi.repository import Gtk  # noqa: E402

kind, out = sys.argv[1], sys.argv[2]


def save(suffix, text):
    path = pathlib.Path(out + suffix)
    part = path.with_suffix(".part")
    part.write_text(text, encoding="utf-8")
    part.rename(path)


def activate(app):
    window = Gtk.ApplicationWindow(application=app, title="target")
    window.set_default_size(600, 300)
    if kind == "view":
        field = Gtk.TextView()
        buffer = field.get_buffer()
        buffer.connect("changed", lambda b: save("", b.get_text(*b.get_bounds(), True)))
    else:
        field = Gtk.PasswordEntry() if kind == "password" else Gtk.Entry()
        field.connect("changed", lambda e: save("", e.get_text()))
        field.connect("activate", lambda e: save(".enter", e.get_text()))
    window.set_child(field)

    def on_active(*_):
        if window.is_active():
            save(".active", "")
        else:
            pathlib.Path(out + ".active").unlink(missing_ok=True)

    window.connect("notify::is-active", on_active)
    window.present()
    field.grab_focus()


app = Gtk.Application(application_id="io.github.hasper16.navpaky.target." + kind)
app.connect("activate", activate)
app.run([])
