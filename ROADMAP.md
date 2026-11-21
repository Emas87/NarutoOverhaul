# NarutoOverhaul — Roadmap

Produced 2026-07-15 from a full code audit (correctness pass + content census). This file is the
working backlog for the mod: bugs to fix, mechanics still missing, and a suggested order to tackle
them. Check items off as batches land. Every implementation batch still goes through the standard
`tools/build.sh` + `tools/smoke_test_server.sh` cycle before committing.

---

## 1. Bug fixes

### 1a. Netcode (multiplayer) — one root cause, many symptoms

The mod currently has **zero netcode**: no `SyncPlayer`, `NetSend`/`NetReceive`, `ModPacket`,
`SendExtraAI`, or `netUpdate` anywhere. Single-player is unaffected. Multiplayer breaks in layers,
worst first. One focused netcode pass closes almost all of it.

- [x] **Story flags never reach clients** (progression-breaking). `Common/Systems/StoryProgressSystem.cs`'s
  7 static `Downed*` flags are set in server-side `OnKill` and never sent to clients — on any
  non-host client, every jutsu `CanUseItem`, every transformation `IsUnlocked`, all 3 class-vendor
  shop conditions, the Sharingan dodge, and Kaguya's summon gate stay locked forever.
  *Fix:* `NetSend`/`NetReceive` on the ModSystem (a `BitsByte` of the 7 flags) for join-time sync,
  plus a push (e.g. `NetMessage.SendData(MessageID.WorldData)`) from each boss `OnKill`.
  *Done: `StoryProgressSystem.SyncToClients()` added, called from all 7 bosses' `OnKill`.*
- [x] **Genjutsu control is dead in MP** (class-breaking). `GenjutsuGlobalNPC.ControllingPlayerIndex`
  is set client-side in `GenjutsuIllusionProjectile.OnHitNPC` (line ~46), but NPC AI authority is
  the server, where the field stays `-1` — puppet and flee modes silently do nothing (only sleep
  works, since it ignores the index).
  *Fix:* set the field on the server path and sync via `GlobalNPC.SendExtraAI`/`ReceiveExtraAI` +
  `npc.netUpdate = true`.
  *Done: added `SendExtraAI`/`ReceiveExtraAI`; also fixed `GenjutsuNightmareItem.OnHitNPC` (fear
  debuff) which had the same missing `netUpdate` gap.*
- [x] **Boss AI spawns projectiles on every client.** All 7 bosses call `Projectile.NewProjectile`
  inside `AI()` with no `if (Main.netMode != NetmodeID.MultiplayerClient)` guard → phantom
  duplicate hostile projectiles on clients. 8 call sites: `HakuBoss.cs:169`,
  `OrochimaruBoss.cs:200`, `KakuzuBoss.cs:143`, `MadaraBoss.cs:166`, `PainBoss.cs:250,291`,
  `KaguyaBoss.cs:205,247`. *Done: all 8 guarded.*
- [x] **Per-player flags never reach the server.** `MoonLordBlessingPlayer.HasKaguyaBlessing` has no
  `SyncPlayer` → the server never learns a returning character's blessing → the Moon Lord weaken
  (`MoonLordWeakenGlobalNPC`, server-side `OnSpawn`) never fires in MP. Same gap:
  `TransformationPlayer.ActiveFormIndex`/`EightGatesLevel` (other players' transformations are
  invisible to everyone) and Chakra/Stamina (Pain's Preta chakra-drain, `PainBoss.cs:313`, hits a
  phantom server-side copy of the resource).
  *Done: `MoonLordBlessingPlayer` and `TransformationPlayer` both get the standard
  `SyncPlayer`/`SendClientChanges`/`CopyClientState` trio over a shared dispatcher
  (`Common/Systems/NetMessageType.cs` + `NarutoOverhaul.HandlePacket`). Chakra/Stamina got a
  narrower one-off correction packet on Pain's drain instead of continuous sync (which would spam
  every regen tick).*
- [x] **Cosmetic desyncs.** Orochimaru/Kaguya `OnSpawn` scaling changes `lifeMax` server-side only →
  client HP bars read >100% when the soft difficulty scaling is active. Madara's Susanoo
  transition (`MadaraBoss.cs:130-137`) changes `NPC.scale` unsynced → small Madara on clients.
  `ElementalBoltProjectile.BoltElement` is assigned after `NewProjectile` without `netUpdate` →
  every bolt looks like Fire on clients (and Lightning's homing branch never runs there).
  *Fix:* pass the element through the `ai0` spawn parameter; sync lifeMax/scale via `SendExtraAI`.
  *Done: all 8 boss projectile spawns pass `ai0` at spawn time now (no post-spawn cast-and-set);
  Orochimaru/Kaguya sync `lifeMax` and Madara syncs `scale` via `SendExtraAI`/`ReceiveExtraAI`.*

### 1b. Save-data edge case (single-player too)

- [x] **Scroll bonus can be silently lost.** `ChakraPlayer`/`StaminaPlayer.LoadData`: if
  `baseMaxChakra` is missing/≤0 while `consumedChakraScrolls > 0` (legacy or partially corrupt
  save), `BaseMax` resets to 100 but the counter stays advanced — the +20/scroll bonus is gone
  forever, and the sequential gate (`CanUseItem` requires `counter == N-1`) blocks re-consuming.
  *Fix:* on reset, reconstruct `BaseMax = 100 + counter × 20` instead of a flat 100.
  *Done: both `ChakraPlayer.LoadData` and `StaminaPlayer.LoadData` reconstruct from the counter.*

### 1c. Unobtainable content (quick wins — shop/recipe wiring only)

- [x] **`ShadowCloneItem`** — Naruto's signature jutsu, fully implemented, obtainable nowhere.
  → Kakashi's shop, ungated (its own design comment says it's meant to be pre-boss).
- [x] **All 4 resource potions** (`ChakraPotionItem`, `ChakraRegenPotionItem`, `StaminaPotionItem`,
  `StaminaRegenPotionItem`) — no recipe, no shop, no drop, despite being the natural counter to
  running dry mid-fight. → Tenten's shop (or cheap recipes; shop is simpler).
- [x] **3 orphaned accessories**: `NinjutsuFocusSealItem` → Kakashi, `TaijutsuWrapsItem` → Guy,
  `GenjutsuVeilItem` → Itachi. Each class currently has only 1 obtainable accessory.
- [x] **`GenjutsuVeilItem` duplicates `IllusionCharmItem`** (both +10% dmg / +1s debuff duration) —
  differentiate the Veil (e.g. reduced aggro or chakra-cost reduction) when adding it to the shop.
  *Done: Veil now reduces `player.aggro` (stealth) instead of duplicating the Charm's effect.*
- [x] **Dead localization keys** `ChakraScrollItem`/`StaminaScrollItem` in
  `Localization/en-US_Mods.NarutoOverhaul.hjson` — leftovers from the numbered-scroll rename.
  *Done: also removed the `ShinobiDamageClass` dead key found during the pass.*

### Verified non-issues (checked during audit; don't re-investigate)

- Numbered scrolls can't be double-consumed: `CanUseItem` re-checks `counter == N-1` each use.
- Eight Gates' Gate-8 `KillMe` is correctly owner-local (armed only via `ProcessTriggers`).
- `NPC.value = Item.buyPrice(...)` on bosses: `buyPrice` and `sellPrice` compute the same copper
  value — a balance choice, not a unit bug.
- `Main.rand` in projectile `AI()` is dust-only (cosmetic), acceptable for MP.

---

## 2. Missing mechanics

Ranked by impact. Each entry has a sketch that reuses established patterns in this repo.

- [x] **Endgame weapons (biggest gameplay hole).** No weapon unlocks past boss 4 (Kakuzu); damage
  tops out at 45. Pain, Madara, and Kaguya — the whole Hardmode back half — award no weapons.
  *Done: 5 new weapons, all sold (not crafted, to match the existing jutsu-weapon convention)
  once the relevant `Downed*` flag is set — Chidori (Ninjutsu/Kakashi/DownedPain), Susanoo
  (Genjutsu/Itachi/DownedMadara), Shinra Tensei (Genjutsu/Itachi/DownedPain), All-Killing Ash
  Bones (Ninjutsu/Kakashi/DownedKaguya, the post-Kaguya capstone), and Front Lotus
  (Taijutsu/Guy/DownedKakuzu, Taijutsu's first Hardmode-tier weapon).*
- [x] **Localization pass.** 100% of player-facing text is auto-generated: every DisplayName ends in
  "Item/Boss/Buff/Projectile" (`Chakra Scroll1 Item`, `Shinobi Vendor N P C`), every tooltip is
  `""`, every buff description renders as a raw key, keybind names show double spaces. One
  hjson-editing pass fixes all of it; no code changes.
- [x] **Class armor sets.** No armor exists at all. One 3-piece set per class (Taijutsu/Ninjutsu/
  Genjutsu) with set bonuses tied to the class resource (e.g. Ninjutsu set: +max Chakra, set bonus
  reduces jutsu chakra costs). Standard `ModItem` armor + `IsArmorSet`/`UpdateArmorSet`.
  *Done: sold by each class vendor once `DownedKakuzu`. Equip textures are placeholder-sized
  (verified to load without exceptions, but real frame-accurate art is unverified visually -
  same standing deferral as everything else in this mod).*
- [x] **Keybind onboarding.** 5 keybinds exist (`.` `/` `,` `[` `]`) but nothing in-game reveals
  them. Cheapest fix: mention the keybind in each unlock's item tooltip and in vendor chat lines;
  optionally a "Shinobi Handbook" starter item whose tooltip lists all keybinds.
  *Done: `ShinobiHandbookItem` (lists all 5 keybinds) placed in every new character's starting
  inventory via `StarterItemPlayer.ModifyStartingInventory`.*
- [x] **Expert/Master support.** No boss bags, trophies, relics, or boss music. Boss bags first
  (`ItemDropRule` + `BossBag` items), trophies/relics after; music is optional/art-dependent.
  *Done (scoped): all 7 bosses now drop an Expert-mode `BossBag` (`Content/Items/Consumables/
  BossBagItem.cs` abstract base + 7 subclasses) containing bonus coins + extra crafting material
  - the priority sub-item, since it's the actual gameplay incentive layer. Trophies/relics/music
  explicitly descoped: they're decorative-only, and trophies specifically would need this mod's
  first `ModTile` (placement styles, `TileObjectData`, map icons - a new infrastructure surface
  with no way to visually verify placement/frames headlessly, similar risk profile to the armor
  equip-texture work but with no established precedent in this repo to lean on). Not worth the risk
  for wall-decoration value alone; revisit if/when real art + a real graphical client are both
  available to verify against.*
- [x] **Genjutsu intra-class progression.** All 3 Genjutsu weapons unlock at boss 1 with 6-8 damage.
  Spread the unlocks across bosses and add the Susanoo/Rinnegan items above so the class grows.
  *Done as part of the endgame-weapons batch: Shinra Tensei (DownedPain) and Susanoo
  (DownedMadara) give Genjutsu two more tiers beyond its original Haku-only unlock.*
- [x] **Mobility endgame.** No wings equivalent. "Chakra Wings" (Six Paths-themed, post-Madara,
  standard `wings` accessory stats) fits both canon and the vanilla progression expectation.
  *Done: `ChakraWingsItem`, sold by Tenten once `DownedMadara`. `[AutoloadEquip(EquipType.Wings)]`
  + `ArmorIDs.Wing.Sets.Stats[wingSlot]` registration verified via reflection before writing;
  loads without exceptions, actual flight feel unverified (see checklist below).*
- [x] **Smaller items:** ModConfig (toggle HUD positions, drain rates); Ramen healing food (potion-
  sickness food buff, sold by Tenten); headband vanity items per village; shuriken thrown-weapon
  variety; recipe-discoverability hints (vendor chat pointing at the anvil recipes).
  *Done, with two deliberate scope reductions: `NarutoOverhaulConfig` covers soft-boss-scaling and
  HUD-indicator toggles rather than raw HUD position/drain-rate numbers (more useful as on/off
  switches than numeric tuning knobs nobody asked for); one single `LeafVillageHeadbandItem`
  instead of a full per-village vanity set (same reduced-scope reasoning as trophies/relics -
  decorative-only, low value for the added art scope). `ShurikenItem`+`ShurikenProjectile` and
  `RamenItem` (vanilla `WellFed` buff, no custom mechanic needed) both landed as designed. Recipe
  discoverability: Tenten's `GetChat()` now alternates in a line pointing at anvil-crafted scrolls.*

---

## 3. Suggested batch order

1. **[DONE] Unobtainable-content quick wins + localization pass** — pure value, zero gameplay risk,
   makes everything already built actually reachable and readable (1c + localization from
   section 2). Landed 2026-07-15.
2. **[DONE] Endgame weapons for bosses 5-7** — fills the biggest gameplay hole; the materials and
   gates already exist, so it's mostly new `ModItem`s following `RasenganItem`'s shape. Landed
   2026-07-15.
3. **[DONE] Class armor sets** — the next-largest expectation gap; establishes the armor pattern for
   future tiers. Landed 2026-07-15 (also caught and fixed a real hjson parse bug from batch 1 along
   the way - see git history).
4. **[DONE] Netcode pass (1a)** — big and focused; MP-only so it doesn't block single-player content
   work, but should land before anyone actually hosts a server. Landed 2026-07-15. Needs two real
   clients to verify feel/correctness end-to-end - a headless single-server smoke test can only
   confirm content still loads cleanly, not that packets actually reach a second client correctly,
   so this stays on the first-playtest checklist below same as everything else unverified.
5. **[DONE, scoped] Boss polish** — bags/trophies/relics (Expert/Master incentive layer). Landed
   2026-07-15 as boss bags only; trophies/relics/music explicitly descoped (see section 2 entry).
6. **[DONE] Onboarding + ModConfig + small items** — polish once the content is in place. Landed
   2026-07-15.

---

## 4. Known-unverified (first-playtest checklist)

Things that compile and load cleanly but have never been seen running (a dedicated server can't
render or simulate them). Check these first when real playtesting starts:

1. **Shadow Clone player-appearance rendering** (`ShadowCloneProjectile.PreDraw` +
   `Main.PlayerRenderer.DrawPlayer` with a dummy `Player`) — the single most likely thing in the
   mod to need iteration; falls back to a placeholder texture if the dummy is null.
2. **Chakra Control wall-climb** (`ChakraControlForm.PreUpdateMovement`) — bespoke velocity/gravity
   override with no vanilla hook to lean on; feel and hook-ordering both unproven.
3. **Moon Lord weaken** (`MoonLordWeakenGlobalNPC`) — needs a real save at endgame progression.
4. **Soft boss difficulty scaling** (Orochimaru pre-Skeletron, Kaguya pre-Golem) — does +50%/+30%/
   +20% actually feel like a "nudge" rather than a wall?
5. **Genjutsu puppet/sleep/flee** on varied vanilla AI styles — only ever exercised in theory.
6. **Eight Gates full ladder** — gates 1-7 drain feel, and the Gate-8 windup death firing correctly.
7. **The entire netcode pass (batch 4)** — story-flag sync, Genjutsu control sync, boss projectile
   netmode guards, per-player flag sync, and lifeMax/scale sync all compile and pass a single-server
   headless smoke test, but none of it has been exercised with a second real client. This is the
   single biggest unverified surface added this session - actual multiplayer testing (two clients,
   at minimum: fight a boss together, have one player cast Genjutsu on an enemy, have one player
   join mid-session after another already downed a boss) is required before trusting it.
8. **Class armor set bonuses + equip texture frames** (batch 3) — `IsArmorSet`/`UpdateArmorSet`
   compile and load, but the actual visual frame alignment on `_Body`/`_Arms`/`_Legs` equip
   textures was never confirmed against a real player animation (no way to verify headlessly).
9. **Chakra Wings flight feel** (batch 6) — `WingStats`/`VerticalWingSpeeds`/`HorizontalWingSpeeds`
   values were chosen to sit between two vanilla wing tiers by eyeballing the numbers, not tuned
   against real flight; likely needs adjustment once someone actually flies with them.

---

## 5. Content expansion (planned 2026-11-16)

New backlog of anime content, written after sections 1-3 were finished. Covers four areas: enemies
and bosses, jutsu and weapons, new systems, world and companions. **Phases are ordered cheapest art
first**, because sprite generation through the Gemini pipeline is the slow part of every batch -
content that reuses existing sprites, bursts and projectiles ranks above content that needs new
sheets. Nothing here is specified to implementation depth yet; detail a phase when it is picked up.

Art cost labels: **icon** = one inventory icon via `tools/land_icon.sh`; **sheet** = an animated
sprite sheet; **heavy** = a boss-scale art set.

Census this was built on (2026-11-16): 7 bosses, 4 town NPCs, 16 jutsu, 8 transformations, 6
summons, 5 throwables, 1 armor set per class, 5 vanity headbands, and **zero regular enemies**. No
`ModBiome`, `ModMount`, `GenPass` or spawn-pool code exists anywhere yet. Bursts referenced by only
one file, so effectively free to build on: `HealingBurst`, `WoodBurst`, `WaterBurst`, `SmokeBurst`,
`SharinganBurst`.

### Phase 1 - Jutsu pack on existing VFX (art: icons only)

Each is a `ModItem` in `Content/Items/Weapons/Jutsu/` shaped like `RasenganItem`, sold by the class
vendor behind an existing `Downed*` condition, reusing an existing burst or projectile.

**Ninjutsu** - *7 of 8 built 2026-11-21 (all except Tailed Beast Bomb), sold by Kakashi. Build +
smoke test pass; not yet played. Icons are interim (composed from existing sprites by
`tools/make_interim_jutsu_icons.py` while no image generator was reachable) - regenerate with Gemini.*
- [x] **Mystical Palm** - heal self/ally, `HealingBurst`. First support jutsu in the mod.
- [x] **Earth Style: Mud Wall** - short-lived blocking wall projectile, `EarthBurst`.
- [x] **Water Shark Bomb** - `WaterBurst`.
- [x] **Hidden Mist** - `SmokeBurst`, drops `player.aggro` while inside (same lever as `GenjutsuVeilItem`).
- [x] **Rasenshuriken** - Rasengan upgrade + `WindBurst`, post-Pain.
- [x] **Wood Style: Deep Forest** - `WoodBurst`, post-Madara.
- [x] **Kirin** - strike from the sky, `LightningBurst`, post-Madara.
- [ ] **Tailed Beast Bomb** - usable only while `TailedBeastModeForm` is active.

**Genjutsu**
- [ ] **Amaterasu** - black-tinted `FireBurst`; burn that does not expire while the target is in sight.
- [ ] **Tsukuyomi** - `SharinganBurst`, long single-target stun.
- [ ] **Shadow Possession** - hold in place via `GenjutsuGlobalNPC`.
- [ ] **Chibaku Tensei** - post-Kaguya capstone (Genjutsu has none today); pulls enemies to a point.

**Taijutsu** (built on `TaijutsuKickItemBase<TBlast>`)
- [ ] **Prerequisite:** `totest.md` still lists Gentle Fist / Iron Leg / Leaf Hurricane / Front Lotus
  under "Known broken". Confirm they are fixed before adding more Taijutsu weapons.
- [ ] **Eight Trigrams Rotation** - defensive spin, `ImpactBurst`.
- [ ] **Night Guy** - post-Kaguya capstone (Taijutsu has none today); requires Eight Gates active.

### Phase 2 - Clan / bloodline system (art: one icon per clan, or one shared scroll)

One persisted `ClanPlayer` (pattern: `ClassMasteryPlayer`), chosen with a Clan Scroll granted on
first world entry (pattern: `StarterItemPlayer.OnEnterWorld` + saved flag - not
`ModifyStartingInventory`, which does not grant items to new characters), synced through the
`NetMessageType` dispatcher. Each clan hooks into existing code rather than adding a new mechanic.

- [ ] `ClanPlayer` + Clan Scroll + sync.
- [ ] **Uchiha** - Sharingan dodge without the Awakening item; Genjutsu damage (`SharinganPlayer`).
- [ ] **Hyuga** - cheaper Byakugan; Gentle Fist bonus (`TransformationForm.ActivationCost`).
- [ ] **Uzumaki** - higher max chakra and regen (`ChakraPlayer`).
- [ ] **Senju** - life regen; Wood Style bonus.
- [ ] **Nara** - longer Genjutsu control duration.
- [ ] **Akimichi** - max stamina and defense (`StaminaPlayer`).
- [ ] **Inuzuka / Aburame** - +1 minion slot for animal summons.
- [ ] **No clan (Rock Lee path)** - cheaper Eight Gates.
- [ ] *Open decision:* is the clan permanent per character, or re-pickable at a cost?

### Phase 3 - Regular enemies (art: one base sheet, palette-swapped)

The mod's first non-boss `ModNPC`s, using `SpawnChance`. One humanoid ninja sheet recolored per
faction keeps this near one sheet of art for four enemies.

- [ ] **Rogue Ninja** - surface night. Throws kunai; needs a hostile variant, since
  `KunaiProjectile` is friendly-only.
- [ ] **Mist Hunter-nin** - snow biome. Reuses `SenbonProjectile` (already hostile).
- [ ] **Sound Ninja** - after Shukaku.
- [ ] **Rain Ninja** - Hardmode, during rain.
- [ ] **Giant Snake** - jungle; reuses the Manda minion sheet.
- [ ] **White Zetsu** - Hardmode, after Pain. Needs its own sheet.
- [ ] **Reanimated Shinobi** - Hardmode night, after Madara. Recolor.
- [ ] **Chakra Thread** - one new common material dropped by these, so crafting stops depending
  only on boss drops.

Reuse wins that fit this phase (no new sheets):
- [ ] **Edo Tensei summon scroll** - minion versions of already-defeated bosses, using scaled-down
  boss sprites on `AnimalMinionProjectile`.
- [ ] **Akamaru and Pakkun pets** - reuse the hound minion sheets.

### Phase 4 - Events, missions and ranks (art: none beyond Phase 3)

- [ ] **Invasion framework** - tModLoader has no built-in mod invasion, so this is a custom
  `ModSystem` with its own wave logic and progress bar.
- [ ] **Konoha Crush** - Sound Ninja waves, after Shukaku.
- [ ] **Akatsuki Raid** - after Kakuzu.
- [ ] **Fourth Great Ninja War** - White Zetsu + Reanimated Shinobi, after Madara.
- [ ] **Mission board** - D-to-S rank kill/fetch missions from Kakashi or Tenten, paying coins and
  scrolls.
- [ ] **Ninja rank** - Genin to Kage title derived from the existing `StoryProgressSystem` flags.

### Phase 5 - Signature weapons from existing bosses (art: icon + one swing/projectile each)

No new bosses needed; these go into existing boss loot and bags (`BossBagItem` subclasses).

- [ ] *Open decision first:* swords scale with Taijutsu/stamina (recommended - no new class to
  balance, and Taijutsu has the thinnest weapon list) versus a fourth weapon damage class.
- [ ] **Kusanagi** - Orochimaru.
- [ ] **Kubikiribocho** - Haku's bag for now; moves to Zabuza if Phase 7 adds him.
- [ ] **Gunbai** - Madara.
- [ ] **Bone Sword** - Kaguya, `BoneBurst`.
- [ ] **Temari's Fan** - Shukaku, `WindBurst`.
- [ ] **Chakra Blades** - shop item.
- Samehada (drains enemy chakra into the player's bar) waits for Kisame in Phase 7.

### Phase 6 - World structures from vanilla tiles (art: none)

`ModSystem.ModifyWorldGenTasks` + a `GenPass`, built only from vanilla blocks so no tile art is
needed. Caveat: structures only appear in newly generated worlds.

- [ ] **Training Ground** - surface, starter loot chest.
- [ ] **Akatsuki Hideout** - underground, Hardmode-relevant loot.
- [ ] **Valley of the End** - two statues over a waterfall.
- [ ] **Orochimaru's Lair** - jungle underground.

### Phase 7 - New bosses, one at a time (art: heavy each)

Each needs a boss sheet, head icon, projectile, summon item (`BossSummonItem`), bag
(`BossBagItem`), material and a story flag. `StoryProgressSystem` already writes two `BitsByte`
with 9 spare bits, so all of these fit the existing wire format. Ordered by how much each adds per
sprite:

- [ ] **Zabuza** - pre-Hardmode, before Haku; takes over the Kubikiribocho drop.
- [ ] **Deidara** - early Hardmode flying boss; reuses `PaperBombProjectile` explosions.
- [ ] **Sasori** - puppet adds; unlocks puppet summons.
- [ ] **Kisame** - water arena; drops Samehada.
- [ ] **Obito** - between Pain and Madara; uses the phasing already built for `KamuiPhaseForm`.
- [ ] **Hidan** - joins the Kakuzu fight as a duo phase rather than a separate boss.
- [ ] **Ten-Tails** - between Madara and Kaguya.
- [ ] **Kurama** - optional superboss; variant of `TailedBeastBoss`.

### Phase 8 - Art-heavy extras (last)

- [ ] **Second armor tier** per class, post-Madara (use the `armor-body-sprite`,
  `armor-head-sprite` and `armor-legs-sprite` skills).
- [ ] **Vanity sets** - Akatsuki cloak, ANBU, flak jacket, Hokage robe.
- [ ] **Town NPCs** - Tsunade (healer + medical items), Jiraiya (summon scrolls, Sage Mode),
  Teuchi (takes over ramen from Tenten).
- [ ] **Mounts** - Gamabunta, clay bird, Kurama (the mod's first `ModMount`).
- [ ] **Custom biomes** - Forest of Death, Mount Myoboku. Needs tiles and backgrounds; the most
  expensive item in this section.

### Competing art debt (not new content, same pipeline)

Weigh these against Phase 7-8 art before starting either:

- ~~Per-form transformation aura art~~ and ~~Chakra/Stamina bar art~~ - filled 2026-11-16, pending
  an in-game look (`ART_NEEDED.md`). A full per-body-frame overlay per form is still optional.
- Walk cycles for Guy Sensei / Itachi / Tenten read as weak (`totest.md`).
- Trophies, relics and boss music, descoped in section 2.

---

## Status

Sections 1-3 were all addressed as of 2026-07-15 (some via explicit, documented scope reductions -
see the *Done* notes above for trophies/relics/music and the ModConfig/headband scope calls).
Section 4 remains the playtest checklist; `totest.md` tracks what has since been validated in-game.

**Open work is section 5**, added 2026-11-16: every item there is unstarted. Start at Phase 1 and
work down unless a later phase is deliberately pulled forward.
