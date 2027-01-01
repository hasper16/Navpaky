// Lets the session part switch the Layout and learn whether the focus is in a Password Field:
// GNOME Shell offers other programs no way to do either.
//
// Any program of the user can call this. It learns the active Layout and when the focus moves,
// and nothing about the text.

import Clutter from 'gi://Clutter';
import Gio from 'gi://Gio';
import GLib from 'gi://GLib';

import * as Main from 'resource:///org/gnome/shell/ui/main.js';
import {getInputSourceManager} from 'resource:///org/gnome/shell/ui/status/keyboard.js';
import {getKeyboardManager} from 'resource:///org/gnome/shell/misc/keyboardManager.js';

import {exportMeasure} from './measure.js';

// Focus and Moved give the number of the focused control, or 0 for a Password Field or none.
const INTERFACE = `
<node>
  <interface name="io.github.hasper16.Navpaky">
    <method name="Active"><arg type="u" direction="out"/></method>
    <method name="Focus"><arg type="u" direction="out"/></method>
    <method name="Switch">
      <arg name="from" type="u" direction="in"/>
      <arg name="to" type="u" direction="in"/>
      <arg name="switched" type="b" direction="out"/>
    </method>
    <signal name="Moved"><arg type="u"/></signal>
  </interface>
</node>`;

// Qt sends only these for a Password Field and leaves the purpose "normal".
const SECRET_HINTS = Clutter.InputContentHintFlags.HIDDEN_TEXT |
    Clutter.InputContentHintFlags.SENSITIVE_DATA;

// Less than the helper waits for a Layout Switch.
const KEYMAP_LIMIT_MS = 400;

export default class NavpakyExtension {
    enable() {
        this._focusChanges = 1;
        this._bus = Gio.DBusExportedObject.wrapJSObject(INTERFACE, this);
        this._bus.export(Gio.DBus.session, '/io/github/hasper16/Navpaky');
        this._measure = exportMeasure();
        this._stopWatching = watchFocus(() => {
            this._focusChanges++;
            this._bus.emit_signal('Moved', new GLib.Variant('(u)', [this.Focus()]));
        });
    }

    disable() {
        this._stopWatching();
        this._measure.unexport();
        this._measure = null;
        this._bus.unexport();
        this._bus = null;
    }

    Active() {
        return getInputSourceManager().currentSource.index;
    }

    Focus() {
        const method = Main.inputMethod;
        const secret = method.content_purpose === Clutter.InputContentPurpose.PASSWORD ||
            (method.content_hints & SECRET_HINTS) !== 0;
        return method._currentFocus && !secret ? this._focusChanges : 0;
    }

    async SwitchAsync([from, to], invocation) {
        const switched = await switchLayout(from, to).catch(() => false);
        invocation.return_value(new GLib.Variant('(b)', [switched]));
    }
}

// GNOME Shell does not announce the focused text field. It keeps it in a private field of its input
// method object, so the assignments are watched.
function watchFocus(onChange) {
    const method = Main.inputMethod;
    let focus = method._currentFocus;
    const forgetContent = () => {
        // Clutter would pass the purpose and the hints on to the next field, and Qt sends none for
        // an ordinary one.
        if (!focus) {
            method.content_purpose = Clutter.InputContentPurpose.NORMAL;
            method.content_hints = 0;
        }
    };
    forgetContent();
    const handlers = ['notify::content-purpose', 'notify::content-hints'].map(
        signal => method.connect(signal, onChange));
    Object.defineProperty(method, '_currentFocus', {
        configurable: true,
        enumerable: true,
        get: () => focus,
        set: next => {
            // The same focus object serves every field of an app, so each assignment counts.
            focus = next;
            forgetContent();
            onChange();
        },
    });
    return () => {
        handlers.forEach(handler => method.disconnect(handler));
        Object.defineProperty(method, '_currentFocus', {
            configurable: true,
            enumerable: true,
            writable: true,
            value: focus,
        });
    };
}

async function switchLayout(from, to) {
    const manager = getInputSourceManager();
    const source = manager.inputSources[to];
    if (!source || from === to || manager.currentSource.index !== from)
        return false;

    // activate() returns before the compositor uses the new keymap.
    const applied = keymapChanged();
    source.activate(true);
    return await applied && manager.currentSource === source;
}

function keymapChanged() {
    return new Promise(resolve => {
        const keyboard = getKeyboardManager();
        let limit = 0;
        const finish = changed => {
            keyboard.disconnect(handler);
            if (changed)
                GLib.source_remove(limit);
            resolve(changed);
        };
        const handler = keyboard.connect('keymap-changed', () => finish(true));
        limit = GLib.timeout_add(GLib.PRIORITY_DEFAULT, KEYMAP_LIMIT_MS, () => {
            finish(false);
            return GLib.SOURCE_REMOVE;
        });
    });
}
