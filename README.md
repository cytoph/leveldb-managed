# LevelDb.Managed

A pure managed .NET library for reading and writing LevelDB databases - no native binaries, no P/Invoke - with a Chromium layer on top for the stores Chromium-based apps (Chrome, Electron, CEF) keep on disk.

Two packages:

- **LevelDb.Managed** - the LevelDB format itself: reading live databases lock-free (log, sstables, MANIFEST, correct newest-wins merge semantics), append-only writing via `WriteBatch`, and a raw record layer that surfaces superseded and deleted records for forensic use.
- **LevelDb.Managed.Chromium** - Chromium's Local Storage on top of it: per-origin string key/value access, handling Chromium's key layout and value encodings.

## Status

Under development - not yet released.

## Safety model

- **Reading** never takes the LevelDB lock and is safe while the owning app has the store open; slightly stale data is possible.
- **Writing** appends to the active log and requires the owning app to be closed.
