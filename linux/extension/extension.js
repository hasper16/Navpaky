// Lets the session part switch the Layout: GNOME Shell offers other programs no way to do it.
// Any program of the user can call this. It tells the active Layout and nothing about the text.

import Gio from 'gi://Gio';
import GLib from 'gi://GLib';
import IBus from 'gi://IBus';

import * as Main from 'resource:///org/gnome/shell/ui/main.js';
import {getInputSourceManager} from 'resource:///org/gnome/shell/ui/status/keyboard.js';
import {getKeyboardManager} from 'resource:///org/gnome/shell/misc/keyboardManager.js';

const INTERFACE = `
<node>
  <interface name="io.github.hasper16.Navpaky">
    <method name="Active"><arg type="u" direction="out"/></method>
    <method name="Switch">
      <arg name="from" type="u" direction="in"/>
      <arg name="to" type="u" direction="in"/>
      <arg name="switched" type="b" direction="out"/>
    </method>
  </interface>
</node>`;

const KEYMAP_LIMIT_MS = 400;

export default class NavpakyExtension {
    enable() {
        this._bus = Gio.DBusExportedObject.wrapJSObject(INTERFACE, this);
        this._bus.export(Gio.DBus.session, '/io/github/hasper16/Navpaky');
    }

    disable() {
        this._bus.unexport();
        this._bus = null;
    }

    Active() {
        return getInputSourceManager().currentSource.index;
    }

    async SwitchAsync([from, to], invocation) {
        const switched = await this._switch(from, to).catch(() => false);
        invocation.return_value(new GLib.Variant('(b)', [switched]));
    }

    async _switch(from, to) {
        const manager = getInputSourceManager();
        const source = manager.inputSources[to];
        if (!source || from === to || manager.currentSource.index !== from || inPasswordField())
            return false;

        // activate() returns before the compositor uses the new keymap.
        const applied = keymapChanged();
        source.activate(true);
        return await applied && manager.currentSource === source;
    }
}

function inPasswordField() {
    // Not a public interface: the purpose GNOME Shell passes on to IBus.
    const purpose = Main.inputMethod._purpose;
    return purpose === IBus.InputPurpose.PASSWORD || purpose === IBus.InputPurpose.PIN;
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
