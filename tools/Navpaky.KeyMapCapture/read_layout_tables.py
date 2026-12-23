"""Writes Key Map fixtures from the layout tables inside Windows' own kbd*.dll files.

Usage: python read_layout_tables.py <output folder> <KLID>...

Unlike Navpaky.KeyMapCapture, it never loads a Layout into the session: it reads the table that
KbdLayerDescriptor returns (KBDTABLES in kbd.h of the Windows Driver Kit), so it can capture a
Layout that is not installed. 64-bit Windows and Python only.
"""
import ctypes
import json
import os
import sys
import winreg

NO_CHARACTER, DEAD_KEY, LIGATURE = 0xF000, 0xF001, 0xF002
CAPS_LOCK, OWN_CAPS_ROW = 0x1, 0x2
NORMAL, SHIFT = 0, 1

# KeyMapReader.PrintableScanCodes, in the order of the fixtures.
SCAN_CODES = sorted([0x29, *range(0x02, 0x0E), *range(0x10, 0x1C), 0x2B, *range(0x1E, 0x29),
                     *range(0x2C, 0x36), 0x56])


class KbdTables(ctypes.Structure):
    _fields_ = [
        ("modifiers", ctypes.c_void_p), ("characters", ctypes.c_void_p),
        ("dead_keys", ctypes.c_void_p), ("key_names", ctypes.c_void_p),
        ("extended_key_names", ctypes.c_void_p), ("dead_key_names", ctypes.c_void_p),
        ("virtual_keys", ctypes.c_void_p), ("virtual_key_count", ctypes.c_ubyte)]


def byte(address):
    return ctypes.c_uint8.from_address(address).value


def word(address):
    return ctypes.c_uint16.from_address(address).value


def pointer(address):
    return ctypes.c_void_p.from_address(address).value


def dll_of(klid):
    path = rf"SYSTEM\CurrentControlSet\Control\Keyboard Layouts\{klid}"
    with winreg.OpenKey(winreg.HKEY_LOCAL_MACHINE, path) as key:
        return os.path.basename(winreg.QueryValueEx(key, "Layout File")[0])


def read_rows(tables):
    """Virtual key -> (attributes, characters per shift state, the row that follows)."""
    rows = {}
    table = tables.characters
    while row := pointer(table):
        states, size = byte(table + 8), byte(table + 9)
        while byte(row):
            attributes = byte(row + 1)
            values, following = ([word(start + 2 + 2 * i) for i in range(states)]
                                 for start in (row, row + size))
            if byte(row) != 0xFF:
                rows.setdefault(byte(row), (attributes, values, following))
            row += size
        table += 16
    return rows


def character(rows, states, key, modifier, caps_lock=False):
    """What a key types, and whether it is a dead key."""
    if key not in rows:
        return "", False
    attributes, values, following = rows[key]
    if caps_lock and attributes & OWN_CAPS_ROW:
        values = following
    elif caps_lock and attributes & CAPS_LOCK:
        modifier ^= SHIFT
    value = values[states[modifier]] if states[modifier] < len(values) else NO_CHARACTER
    if value == LIGATURE:
        raise ValueError("A key types more than one character.")
    if value == DEAD_KEY:
        return chr(following[states[modifier]]), True
    return ("" if value == NO_CHARACTER else chr(value)), False


def read_layout(klid):
    library = ctypes.WinDLL(os.path.join(os.environ["windir"], "System32", dll_of(klid)))
    library.KbdLayerDescriptor.restype = ctypes.c_void_p
    tables = KbdTables.from_address(library.KbdLayerDescriptor())
    states = [byte(tables.modifiers + 10 + i) for i in range(word(tables.modifiers + 8) + 1)]
    rows = read_rows(tables)
    keys = []
    for scan_code in SCAN_CODES:
        key = (word(tables.virtual_keys + 2 * scan_code) & 0xFF
               if scan_code < tables.virtual_key_count else 0)
        normal, dead_normal = character(rows, states, key, NORMAL)
        shifted, dead_shifted = character(rows, states, key, SHIFT)
        locked, _ = character(rows, states, key, NORMAL, caps_lock=True)
        keys.append({
            "scanCode": scan_code, "normal": normal, "shifted": shifted,
            "capsLock": locked == shifted and locked != normal,
            "deadNormal": dead_normal, "deadShifted": dead_shifted})
    return {"layoutId": klid, "keys": keys}


def main(folder, klids):
    for klid in klids:
        path = os.path.join(folder, f"{klid.upper()}.json")
        with open(path, "w", encoding="utf-8", newline="\n") as f:
            f.write(json.dumps(read_layout(klid.upper()), ensure_ascii=False, indent=2) + "\n")
        print(f"Wrote {path}")


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2:])
