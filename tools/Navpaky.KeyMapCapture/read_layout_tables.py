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
CAPS_LOCK, OWN_CAPS_ROW, CAPS_LOCK_ALTGR = 0x1, 0x2, 0x4
NORMAL, SHIFT, ALTGR = 0, 1, 6
INVALID_STATE, CHAINED = 0x0F, 0x1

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
    # Windows ignores this row with AltGr; many files have only zeros there.
    if caps_lock and not modifier & ALTGR and attributes & OWN_CAPS_ROW:
        values = following
    elif caps_lock and attributes & (CAPS_LOCK_ALTGR if modifier & ALTGR else CAPS_LOCK):
        modifier ^= SHIFT
    state = states[modifier] if modifier < len(states) else INVALID_STATE
    value = values[state] if state != INVALID_STATE and state < len(values) else NO_CHARACTER
    if value == LIGATURE:
        raise ValueError("A key types more than one character.")
    if value == DEAD_KEY:
        return chr(following[state]), True
    # A control character ends no Word, but it is no text either.
    return ("" if value == NO_CHARACTER or value < 0x20 or value == 0x7F else chr(value)), False


def caps_lock_texts(rows, states, key, layer):
    """Whether Caps Lock swaps Shift, and its texts where that does not describe them."""
    plain, shifted, locked, locked_shifted = [
        character(rows, states, key, layer | shift, caps_lock)
        for caps_lock in (False, True) for shift in (NORMAL, SHIFT)]
    swaps = locked[0] == shifted[0] and locked[0] != plain[0]
    own = []
    for actual, expected in ((locked, shifted if swaps else plain),
                             (locked_shifted, plain if swaps else shifted)):
        if actual != expected and actual[1]:
            raise ValueError("A key is a dead key only with Caps Lock.")
        own.append(None if actual == expected else actual[0])
    return plain, shifted, swaps, *own


def read_dead_keys(tables, accents):
    """The combinations of each accent; an empty text for one that waits for a third key."""
    dead_keys = {accent: {} for accent in sorted(accents)}
    entry = tables.dead_keys
    while entry and (word(entry) or word(entry + 2)):
        accent = chr(word(entry + 2))
        if accent in dead_keys:
            composed = "" if word(entry + 6) & CHAINED else chr(word(entry + 4))
            dead_keys[accent].setdefault(chr(word(entry)), composed)
        entry += 8
    return [{"accent": accent, "combinations": dict(sorted(combinations.items()))}
            for accent, combinations in dead_keys.items()]


def read_layout(klid):
    library = ctypes.WinDLL(os.path.join(os.environ["windir"], "System32", dll_of(klid)))
    library.KbdLayerDescriptor.restype = ctypes.c_void_p
    tables = KbdTables.from_address(library.KbdLayerDescriptor())
    states = [byte(tables.modifiers + 10 + i) for i in range(word(tables.modifiers + 8) + 1)]
    rows = read_rows(tables)
    keys, accents = [], set()
    for scan_code in SCAN_CODES:
        key = (word(tables.virtual_keys + 2 * scan_code) & 0xFF
               if scan_code < tables.virtual_key_count else 0)
        normal, shifted, swaps, locked, locked_shifted = caps_lock_texts(
            rows, states, key, NORMAL)
        altgr, shifted_altgr, swaps_altgr, locked_altgr, locked_shifted_altgr = caps_lock_texts(
            rows, states, key, ALTGR)
        accents |= {text for text, dead in (normal, shifted, altgr, shifted_altgr) if dead}
        entry = {
            "scanCode": scan_code, "normal": normal[0], "shifted": shifted[0],
            "capsLock": swaps, "deadNormal": normal[1], "deadShifted": shifted[1]}
        optional = {
            "altGr": altgr[0] or None, "shiftedAltGr": shifted_altgr[0] or None,
            "capsLockAltGr": swaps_altgr, "deadAltGr": altgr[1],
            "deadShiftedAltGr": shifted_altgr[1], "capsLocked": locked,
            "capsLockedShifted": locked_shifted, "capsLockedAltGr": locked_altgr,
            "capsLockedShiftedAltGr": locked_shifted_altgr}
        # As System.Text.Json writes them: a missing text or a false flag is left out.
        entry |= {name: value for name, value in optional.items()
                  if value is not None and value is not False}
        keys.append(entry)
    layout = {"layoutId": klid, "keys": keys}
    dead_keys = read_dead_keys(tables, accents)
    return layout | {"deadKeys": dead_keys} if dead_keys else layout


def main(folder, klids):
    for klid in klids:
        path = os.path.join(folder, f"{klid.upper()}.json")
        with open(path, "w", encoding="utf-8", newline="\n") as f:
            f.write(json.dumps(read_layout(klid.upper()), ensure_ascii=False, indent=2) + "\n")
        print(f"Wrote {path}")


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2:])
