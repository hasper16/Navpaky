// Measurement only, for the owner's decision about Firefox: which process has the keyboard.
// Any program of the user can call this, so it stays out of the product unless he decides so.

import Gio from 'gi://Gio';

const INTERFACE = `
<node>
  <interface name="io.github.hasper16.Navpaky.Measure">
    <method name="FocusedWindow">
      <arg name="process" type="i" direction="out"/>
    </method>
  </interface>
</node>`;

export function exportMeasure() {
    const bus = Gio.DBusExportedObject.wrapJSObject(INTERFACE, {
        FocusedWindow() {
            return global.display.focus_window?.get_pid() ?? 0;
        },
    });
    bus.export(Gio.DBus.session, '/io/github/hasper16/Navpaky/Measure');
    return bus;
}
