"""Generate a Chromium-authored Local Storage fixture with synthetic data.

Playwright drives a headless Chromium with a persistent profile; Chromium itself writes
the Local Storage LevelDB, which is then copied into tests/fixtures/.

One-time setup (repo-local venv, gitignored):
  python -m venv D:/Projects/leveldb-managed/tools/.venv
  D:/Projects/leveldb-managed/tools/.venv/Scripts/pip install playwright
  D:/Projects/leveldb-managed/tools/.venv/Scripts/playwright install chromium

Usage: D:/Projects/leveldb-managed/tools/.venv/Scripts/python.exe tools/generate_fixtures.py
"""

import pathlib
import shutil
import tempfile

from playwright.sync_api import sync_playwright

REPO_ROOT = pathlib.Path(__file__).resolve().parent.parent
FIXTURE_DIR = REPO_ROOT / "tests" / "fixtures" / "chromium-localstorage"

SCRIPTS = {
    "https://alpha.fixture.example/": """() => {
        localStorage.setItem("theme", "dark");
        localStorage.setItem("count", "42");
        localStorage.setItem("emoji", "\\uD83D\\uDE00");
        localStorage.setItem("overwritten", "old");
        localStorage.setItem("overwritten", "new");
        localStorage.setItem("doomed", "temp");
        localStorage.removeItem("doomed");
    }""",
    "https://beta.fixture.example/": """() => {
        localStorage.setItem("key with spaces", "value with \\u00FCmlauts");
        localStorage.setItem("json", JSON.stringify({a: 1, b: [true, null]}));
    }""",
}

with tempfile.TemporaryDirectory() as profile_dir:
    with sync_playwright() as p:
        context = p.chromium.launch_persistent_context(profile_dir, headless=True)
        page = context.new_page()
        page.route("**/*", lambda route: route.fulfill(
            status=200, content_type="text/html", body="<html></html>"))
        for url, script in SCRIPTS.items():
            page.goto(url)
            page.evaluate(script)
        page.wait_for_timeout(2000)  # give the storage service time to flush
        context.close()

    source = pathlib.Path(profile_dir) / "Default" / "Local Storage" / "leveldb"
    if FIXTURE_DIR.exists():
        shutil.rmtree(FIXTURE_DIR)
    shutil.copytree(source, FIXTURE_DIR, ignore=shutil.ignore_patterns("LOCK", "LOG", "LOG.old"))

print(f"Fixture: {FIXTURE_DIR}")
print(sorted(path.name for path in FIXTURE_DIR.iterdir()))
