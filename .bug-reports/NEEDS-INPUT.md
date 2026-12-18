# Needs your input - NarutoOverhaul
✅ Nothing needs your input as of 2026-12-18.

## Decided (do not re-flag)

### `tools/generate_boss_sprites.py` layout mismatch (2026-10-09 report)
- Decision (2026-12-16): C) deleted the script. The shipped boss sheets and their `.cs` frame constants are the source of truth.

### Town NPC idle/blink/talk frames (2026-12-04 report)
- Decision (2026-12-16): A) idle holds the static frame 0, walk uses frames 8-19, and the blink (6-7) and talk (20-24) blocks stay unused. `npcFrameCount` is 25 to match the real 40x1400 sheet.

### Applied locally 2026-12-16 (previously discarded-unverified in the cloud)
- Town NPC `FindFrame()` frame counts (GuySensei/Itachi/Kakashi/ShinobiVendor), Genjutsu puppet/fear gravity for walking NPCs, `--` before filenames in `convert_gemini_sprite.sh`/`prepare_sprite.sh`, duplicate `--columns` guard in `generate_armor_sheet.py`, stale TaijutsuTestKitPlayer comment. Verified: `dotnet build --no-incremental` (0 warnings, 0 errors, .tmod built); the shell and Python tools run against real ImageMagick 7.1.2.
