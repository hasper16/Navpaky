// Measurement only, for the owner's decision about Firefox: which app has the keyboard.
// Any program of the user can call this, so it stays out of the product unless he decides so.

import Gio from 'gi://Gio';

const INTERFACE = `
<node>
  <interface name="io.github.hasper16.Navpaky.Measure">
    <method name="FocusedWindow">
      <arg name="app" type="s" direction="out"/>
      <arg name="process" type="i" direction="out"/>
    </method>
  </interface>
</node>`;

export function exportMeasure() {
    const bus = Gio.DBusExportedObject.wrapJSObject(INTERFACE, {
        FocusedWindow() {
            const window = global.display.focus_window;
            return window
                ? [window.get_sandboxed_app_id() ?? window.get_wm_class() ?? '', window.get_pid()]
                : ['', 0];
        },
    });
    bus.export(Gio.DBus.session, '/io/github/hasper16/Navpaky/Measure');
    return bus;
}
