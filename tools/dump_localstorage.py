"""Dump a Chromium Local Storage LevelDB as JSON via ccl_chromium_reader (the oracle).

Usage: python tools/dump_localstorage.py <leveldb-dir> [<out.json>]
Prints to stdout when no output path is given.
Run with the razerfix venv python: D:/Projects/Scripts/razerfix/.venv/Scripts/python.exe
"""

import json
import pathlib
import sys

from ccl_chromium_reader import ccl_chromium_localstorage


def dump(leveldb_dir: pathlib.Path) -> dict[str, dict[str, str]]:
    """Newest live value per script key, per storage key."""
    result: dict[str, dict[str, str]] = {}
    with ccl_chromium_localstorage.LocalStoreDb(leveldb_dir) as store:
        for storage_key in store.iter_storage_keys():
            newest = {}  # script_key -> LocalStorageRecord with highest leveldb_seq_number
            for record in store.iter_records_for_storage_key(
                    storage_key, include_deletions=True, raise_on_no_result=False):
                current = newest.get(record.script_key)
                if current is None or record.leveldb_seq_number > current.leveldb_seq_number:
                    newest[record.script_key] = record
            result[storage_key] = {
                script_key: record.value
                for script_key, record in newest.items()
                if record.value is not None
            }
    return result


if __name__ == "__main__":
    text = json.dumps(dump(pathlib.Path(sys.argv[1])), indent=2, sort_keys=True, ensure_ascii=False) + "\n"
    if len(sys.argv) > 2:
        pathlib.Path(sys.argv[2]).write_text(text, encoding="utf-8")
    else:
        sys.stdout.write(text)
