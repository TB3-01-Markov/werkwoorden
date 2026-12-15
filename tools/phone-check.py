# Checks every MVP page at 360 px: no horizontal scrolling, touch targets >= 44 px, no JS errors.
# Usage: run the site, then: python3 tools/phone-check.py [--base URL] [--chrome PATH] [--shots DIR]
# Needs: pip install playwright, and Chrome (or omit --chrome to use Playwright's own Chromium).
import argparse, os, sys, tempfile
from playwright.sync_api import sync_playwright
parser = argparse.ArgumentParser(description="Phone layout check for every MVP page.")
parser.add_argument("--base", default="http://localhost:5199", help="address of the running site")
parser.add_argument("--chrome", default="/usr/bin/google-chrome" if os.path.exists("/usr/bin/google-chrome") else None,
                    help="Chrome executable (default: /usr/bin/google-chrome if present)")
parser.add_argument("--shots", default=tempfile.gettempdir(), help="folder for screenshots")
args = parser.parse_args()
gha = os.environ.get("GITHUB_ACTIONS") == "true"   # in CI, problems also become annotations on the check
base = args.base.rstrip("/")
pages = ["/", "/oefenen", "/kaarten?thema=beweging", "/kiezen?thema=beweging&seed=3", "/invullen?thema=beweging",
         "/werkwoorden", "/werkwoorden/lopen", "/uitleg", "/uitleg/kofschip", "/over", "/nope"]
with sync_playwright() as p:
    b = p.chromium.launch(executable_path=args.chrome, args=["--no-sandbox"])
    ctx = b.new_context(viewport={"width": 360, "height": 740}, device_scale_factor=1, is_mobile=True, has_touch=True)
    pg = ctx.new_page()
    errors = []
    problems = 0
    pg.on("pageerror", lambda e: errors.append(str(e)))
    for path in pages:
        pg.goto(base + path, wait_until="networkidle")
        pg.wait_for_timeout(600)
        r = pg.evaluate("""() => {
          const over = document.documentElement.scrollWidth - document.documentElement.clientWidth;
          const small = [...document.querySelectorAll('button, a.btn, .option, .verb-card-face, .theme-tile, input[type=checkbox]')]
            .filter(e => e.offsetParent !== null)
            .map(e => {
              // The touch target: a checkbox counts with its <label>; a ::before with a negative inset enlarges it.
              const target = e.matches('input[type=checkbox]') && e.closest('label') ? e.closest('label') : e;
              const r = target.getBoundingClientRect();
              const before = getComputedStyle(target, '::before');
              const extra = before.position === 'absolute'
                ? Math.max(0, -parseFloat(before.top) || 0) + Math.max(0, -parseFloat(before.bottom) || 0) : 0;
              return {t: (e.textContent||e.id||e.className).trim().slice(0,30), w: Math.round(r.width), h: Math.round(r.height + extra)};
            })
            .filter(x => x.h < 44 && x.h > 0);
          return {over, small: small.slice(0,6)};
        }""")
        name = path.strip("/").replace("/", "_").replace("?", "_").replace("&", "_").replace("=", "-") or "home"
        pg.screenshot(path=os.path.join(args.shots, f"werkwoorden-shots-{name}.png"), full_page=False)
        print(path, "overflow:", r["over"], "small:", r["small"])
        problems += (r["over"] > 0) + len(r["small"])
        if gha and (r["over"] > 0 or r["small"]):
            print(f"::warning title=phone-check {path}::overflow {r['over']} px, small targets {r['small']}")
    print("js errors:", errors[:3])
    if gha:
        for error in errors[:5]:
            print(f"::warning title=phone-check script error::{error}")
    b.close()
# Exit code for CI: 1 when a page scrolls sideways, a touch target is too small, or a script failed.
sys.exit(1 if problems or errors else 0)
