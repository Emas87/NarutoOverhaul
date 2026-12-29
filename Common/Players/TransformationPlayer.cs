using System.IO;
using Microsoft.Xna.Framework;
using NarutoOverhaul.Common.Systems;
using NarutoOverhaul.Common.VFX;
using NarutoOverhaul.Content.Buffs;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using NarutoOverhaul.Content.Projectiles.Bursts;

namespace NarutoOverhaul.Common.Players
{
	public class TransformationPlayer : ModPlayer
	{
		public static ModKeybind ToggleSageModeKeybind;
		public static ModKeybind ToggleTailedBeastModeKeybind;
		public static ModKeybind ToggleSixPathsSageModeKeybind;
		public static ModKeybind ToggleEightGatesKeybind;
		public static ModKeybind ToggleChakraControlKeybind;
		public static ModKeybind ToggleKamuiPhaseKeybind;
		public static ModKeybind ToggleByakuganKeybind;
		public static ModKeybind ToggleCurseMarkKeybind;
		public static ModKeybind HiraishinWarpKeybind;

		// Resolved by type, not hardcoded position - see TransformationSystem.IndexOfForm. Looked up
		// fresh each call rather than cached: RegisteredForms only has 8 entries and never changes
		// after PostSetupContent, so the lookup cost is negligible next to the safety of never
		// going stale.
		private static int SageModeFormIndex => TransformationSystem.IndexOfForm<SageModeForm>();
		private static int TailedBeastModeFormIndex => TransformationSystem.IndexOfForm<TailedBeastModeForm>();
		private static int SixPathsSageModeFormIndex => TransformationSystem.IndexOfForm<SixPathsSageModeForm>();
		private static int EightGatesFormIndex => TransformationSystem.IndexOfForm<EightGatesForm>();
		private static int ChakraControlFormIndex => TransformationSystem.IndexOfForm<ChakraControlForm>();
		private static int KamuiPhaseFormIndex => TransformationSystem.IndexOfForm<KamuiPhaseForm>();
		private static int ByakuganFormIndex => TransformationSystem.IndexOfForm<ByakuganForm>();
		private static int CurseMarkFormIndex => TransformationSystem.IndexOfForm<CurseMarkForm>();
		private const float EightGatesAdvanceStaminaCost = 10f;
		private const int EightGatesWindupTicks = 180; // ~3 seconds at 60 ticks/sec
		private const float HiraishinWarpChakraCost = 15f;

		// Local cycling cursor into HiraishinMarkerSystem.MarkedTiles - deliberately not synced;
		// it's just which mark *this client* will warp to next, not shared state.
		private int hiraishinMarkIndex = -1;

		// -1 = no active form. Only one form active at a time for now; the registry design in
		// TransformationSystem means supporting simultaneous/stacked forms later is additive, not a rewrite.
		public int ActiveFormIndex = -1;

		// 0 = gates closed, 1-8 = current gate. Only meaningful while ActiveFormIndex == EightGatesFormIndex.
		public int EightGatesLevel;

		// -1 = not dying. Once gate 8 opens this counts up to EightGatesWindupTicks, then kills the player.
		// There is deliberately no cancel/safety-net once this starts - reaching gate 8 is meant to be fatal.
		private int eightGatesWindupTimer = -1;

		// Sub-1 HP left over from LifeDrainPerTick, carried to the next tick. Player.statLife is an
		// int, so truncating each tick on its own lost 0.5 HP/tick at every odd gate (1.5 per level).
		private float lifeDrainRemainder;

		public override void Load()
		{
			ToggleSageModeKeybind = KeybindLoader.RegisterKeybind(Mod, "Toggle Sage Mode", "OemPeriod");
			ToggleTailedBeastModeKeybind = KeybindLoader.RegisterKeybind(Mod, "Toggle Tailed Beast Mode", "OemQuestion");
			ToggleSixPathsSageModeKeybind = KeybindLoader.RegisterKeybind(Mod, "Toggle Six Paths Sage Mode", "OemComma");
			ToggleEightGatesKeybind = KeybindLoader.RegisterKeybind(Mod, "Toggle Eight Gates", "OemOpenBrackets");
			ToggleChakraControlKeybind = KeybindLoader.RegisterKeybind(Mod, "Toggle Chakra Control", "OemCloseBrackets");
			ToggleKamuiPhaseKeybind = KeybindLoader.RegisterKeybind(Mod, "Toggle Kamui Phase", "OemPipe");
			ToggleByakuganKeybind = KeybindLoader.RegisterKeybind(Mod, "Toggle Byakugan", "B");
			ToggleCurseMarkKeybind = KeybindLoader.RegisterKeybind(Mod, "Toggle Curse Mark", "N");
			HiraishinWarpKeybind = KeybindLoader.RegisterKeybind(Mod, "Hiraishin Warp", "H");
		}

		// Static ModKeybinds keep the mod loaded after unload; see StaminaPlayer.Unload.
		public override void Unload()
		{
			ToggleSageModeKeybind = null;
			ToggleTailedBeastModeKeybind = null;
			ToggleSixPathsSageModeKeybind = null;
			ToggleEightGatesKeybind = null;
			ToggleChakraControlKeybind = null;
			ToggleKamuiPhaseKeybind = null;
			ToggleByakuganKeybind = null;
			ToggleCurseMarkKeybind = null;
			HiraishinWarpKeybind = null;
		}

		public override void ProcessTriggers(TriggersSet triggersSet)
		{
			if (ToggleSageModeKeybind.JustPressed)
			{
				ToggleForm(SageModeFormIndex);
			}

			if (ToggleTailedBeastModeKeybind.JustPressed)
			{
				ToggleForm(TailedBeastModeFormIndex);
			}

			if (ToggleSixPathsSageModeKeybind.JustPressed)
			{
				ToggleForm(SixPathsSageModeFormIndex);
			}

			if (ToggleEightGatesKeybind.JustPressed)
			{
				HandleEightGatesInput();
			}

			if (ToggleChakraControlKeybind.JustPressed)
			{
				ToggleForm(ChakraControlFormIndex);
			}

			if (ToggleKamuiPhaseKeybind.JustPressed)
			{
				ToggleForm(KamuiPhaseFormIndex);
			}

			if (ToggleByakuganKeybind.JustPressed)
			{
				ToggleForm(ByakuganFormIndex);
			}

			if (ToggleCurseMarkKeybind.JustPressed)
			{
				ToggleForm(CurseMarkFormIndex);
			}

			if (HiraishinWarpKeybind.JustPressed)
			{
				HandleHiraishinWarp();
			}
		}

		// Cycles to the next placed Hiraishin Seal (world-wide, shared - see HiraishinMarkerSystem)
		// and warps straight to it. Gated at the same story tier as Chidori/Shinra Tensei since
		// there's no dedicated Minato story boss yet.
		private void HandleHiraishinWarp()
		{
			if (!StoryProgressSystem.DownedPain)
			{
				return;
			}

			var marks = HiraishinMarkerSystem.MarkedTiles;

			if (marks.Count == 0)
			{
				return;
			}

			if (!Player.GetModPlayer<ChakraPlayer>().TrySpendChakra(HiraishinWarpChakraCost))
			{
				return;
			}

			hiraishinMarkIndex = (hiraishinMarkIndex + 1) % marks.Count;

			// Player.position is the hitbox's top-left corner, not its center - ToWorldCoordinates(8, 8)
			// is the seal tile's center point, so teleporting straight there put the player's top-left
			// AT the tile and let most of the (much taller) hitbox hang down through the floor below
			// it. Offset by half the player's width and its full height so the player's feet land on
			// the tile's top surface instead, centered horizontally on the seal.
			Vector2 warpTarget = marks[hiraishinMarkIndex].ToWorldCoordinates(8f, 0f) - new Vector2(Player.width / 2f, Player.height);
			Player.Teleport(warpTarget);
		}

		private void ToggleForm(int formIndex)
		{
			if (formIndex < 0 || formIndex >= TransformationSystem.RegisteredForms.Count)
			{
				return;
			}

			TransformationForm form = TransformationSystem.RegisteredForms[formIndex];

			if (ActiveFormIndex == formIndex)
			{
				DeactivateForm(form);
				return;
			}

			if (ActiveFormIndex != -1 || !form.IsUnlocked(Player))
			{
				return;
			}

			ChakraPlayer chakraPlayer = Player.GetModPlayer<ChakraPlayer>();

			if (!chakraPlayer.TrySpendChakra(form.ActivationCost))
			{
				return;
			}

			Player.AddBuff(form.BuffType, 60 * 60 * 10); // long duration; real cutoff is the chakra drain below
			ActiveFormIndex = formIndex;
		}

		// Eight Gates isn't a simple on/off toggle: the same keybind activates it at Gate 1, then
		// each further press opens the next gate (up to 8) instead of deactivating - reaching 8 is
		// a deliberate, repeated choice, not an accident. It's Taijutsu, so it costs Stamina, not
		// Chakra like the other 3 forms.
		private void HandleEightGatesInput()
		{
			if (eightGatesWindupTimer >= 0)
			{
				return; // already committed to dying - input no longer does anything
			}

			TransformationForm form = TransformationSystem.RegisteredForms[EightGatesFormIndex];

			if (ActiveFormIndex != EightGatesFormIndex)
			{
				if (ActiveFormIndex != -1 || !form.IsUnlocked(Player))
				{
					return;
				}

				StaminaPlayer staminaPlayer = Player.GetModPlayer<StaminaPlayer>();

				if (!staminaPlayer.TrySpendStamina(form.ActivationCost))
				{
					return;
				}

				Player.AddBuff(form.BuffType, 60 * 60 * 10);
				ActiveFormIndex = EightGatesFormIndex;
				EightGatesLevel = 1;
				return;
			}

			if (EightGatesLevel >= 8)
			{
				return;
			}

			StaminaPlayer stamina = Player.GetModPlayer<StaminaPlayer>();

			if (!stamina.TrySpendStamina(EightGatesAdvanceStaminaCost))
			{
				return;
			}

			EightGatesLevel++;

			if (EightGatesLevel >= 8)
			{
				eightGatesWindupTimer = 0;
			}
		}

		private void DeactivateForm(TransformationForm form)
		{
			Player.DelBuff(Player.FindBuffIndex(form.BuffType));

			if (ActiveFormIndex == EightGatesFormIndex)
			{
				EightGatesLevel = 0;
			}

			lifeDrainRemainder = 0f;
			ActiveFormIndex = -1;
		}

		public override void ResetEffects()
		{
			if (ActiveFormIndex == -1)
			{
				return;
			}

			TransformationForm form = TransformationSystem.RegisteredForms[ActiveFormIndex];

			if (!Player.HasBuff(form.BuffType))
			{
				lifeDrainRemainder = 0f;
				ActiveFormIndex = -1;
				return;
			}

			form.ApplyStatBoosts(Player);
		}

		// Kamui Phase relies on player.shimmering for its noclip (see KamuiPhaseForm), which comes
		// bundled with vanilla's own Shimmer damage-dodge (Player.Hurt -> AllowShimmerDodge) - but
		// that dodge deliberately excludes bosses, invasion NPCs, and anything flagged
		// NPCID/ProjectileID.Sets.CanHitPastShimmer, since regular Shimmer is a minor liquid
		// gimmick, not real invincibility. Obito's actual Kamui is true intangibility to everything,
		// so these two hooks bypass that restriction entirely while the form is active - blocking
		// the hit from registering at all, rather than negating damage after the fact.
		public override bool CanBeHitByNPC(NPC npc, ref int cooldownSlot)
		{
			return ActiveFormIndex != KamuiPhaseFormIndex;
		}

		public override bool CanBeHitByProjectile(Projectile proj)
		{
			return ActiveFormIndex != KamuiPhaseFormIndex;
		}

		public override void PreUpdateMovement()
		{
			if (ActiveFormIndex == -1)
			{
				return;
			}

			TransformationSystem.RegisteredForms[ActiveFormIndex].PreUpdateMovement(Player);
		}

		public override void PostUpdateMiscEffects()
		{
			if (eightGatesWindupTimer >= 0)
			{
				UpdateEightGatesWindup();
				return;
			}

			if (ActiveFormIndex == -1)
			{
				return;
			}

			TransformationForm form = TransformationSystem.RegisteredForms[ActiveFormIndex];

			// Eight Gates costs 0 chakra per tick (it costs Stamina to open/advance instead) - skip
			// the chakra spend entirely rather than calling TrySpendChakra(0), which would otherwise
			// keep resetting Chakra's regen-delay every tick for a form that never touches chakra.
			if (form.ChakraDrainPerTick > 0f)
			{
				ChakraPlayer chakraPlayer = Player.GetModPlayer<ChakraPlayer>();

				if (!chakraPlayer.TrySpendChakra(form.ChakraDrainPerTick))
				{
					DeactivateForm(form);
					return;
				}
			}

			// Forms like Eight Gates (gates 1-7) cost life instead of/alongside chakra - capped so
			// they can't kill the player. Gate 8 bypasses this entirely via the windup above.
			float lifeDrain = form.LifeDrainPerTick(Player);

			if (lifeDrain > 0f)
			{
				if (Player.statLife <= 1)
				{
					DeactivateForm(form);
					return;
				}

				lifeDrainRemainder += lifeDrain;
				int wholeLifeDrain = (int)lifeDrainRemainder;
				lifeDrainRemainder -= wholeLifeDrain;
				Player.statLife = System.Math.Max(1, Player.statLife - wholeLifeDrain);
			}
		}

		private void UpdateEightGatesWindup()
		{
			eightGatesWindupTimer++;

			if (eightGatesWindupTimer % 10 == 0)
			{
				ChakraVFX.SpawnBurstEffect<FireBurstProjectile>(Player.Center, 1.6f);
			}

			if (eightGatesWindupTimer < EightGatesWindupTicks)
			{
				return;
			}

			TransformationForm form = TransformationSystem.RegisteredForms[EightGatesFormIndex];
			Player.DelBuff(Player.FindBuffIndex(form.BuffType));
			ActiveFormIndex = -1;
			EightGatesLevel = 0;
			eightGatesWindupTimer = -1;

			Player.KillMe(PlayerDeathReason.ByCustomReason(Terraria.Localization.NetworkText.FromLiteral($"{Player.name} pushed the Eighth Gate too far")), 99999, 0, false);
		}

		// Without sync, ActiveFormIndex/EightGatesLevel only exist on the owning client - the
		// TransformationAuraDrawLayer aura (which reads ActiveFormIndex off the *drawn* player, not just the
		// local one) never shows for anyone else, and other players can't tell someone's mid-Eight-
		// Gates. Both are small, rarely-changing ints, so the standard diff-on-tick
		// SendClientChanges pattern (cheap here, unlike a constantly-regenerating float) is a good fit.
		public override void SyncPlayer(int toWho, int fromWho, bool newPlayer)
		{
			ModPacket packet = Mod.GetPacket();
			packet.Write((byte)NetMessageType.SyncTransformation);
			packet.Write((byte)Player.whoAmI);
			packet.Write((sbyte)ActiveFormIndex);
			packet.Write((byte)EightGatesLevel);
			packet.Send(toWho, fromWho);
		}

		public override void SendClientChanges(ModPlayer clientPlayer)
		{
			var clone = (TransformationPlayer)clientPlayer;

			if (clone.ActiveFormIndex != ActiveFormIndex || clone.EightGatesLevel != EightGatesLevel)
			{
				SyncPlayer(-1, Player.whoAmI, false);
			}
		}

		public override void CopyClientState(ModPlayer targetCopy)
		{
			var clone = (TransformationPlayer)targetCopy;
			clone.ActiveFormIndex = ActiveFormIndex;
			clone.EightGatesLevel = EightGatesLevel;
		}

		public static void HandlePacket(BinaryReader reader, int whoAmI)
		{
			byte playerIndex = reader.ReadByte();
			int activeFormIndex = reader.ReadSByte();
			int eightGatesLevel = reader.ReadByte();

			// Mirror the bounds check ToggleForm already applies to every other write path
			// for these fields - HandlePacket is the only path that skipped it, letting an
			// attacker-controlled value crash every client (and the server) on assignment.
			if (activeFormIndex != -1 && (activeFormIndex < 0 || activeFormIndex >= TransformationSystem.RegisteredForms.Count))
			{
				return;
			}
			if (eightGatesLevel < 0 || eightGatesLevel > 8)
			{
				return;
			}

			// On the server, whoAmI is the real sender - never trust the attacker-controlled
			// playerIndex byte from the payload as the write target. On the client, the packet
			// only ever arrives via the server's already-sanitized relay, so playerIndex is safe.
			int targetIndex = Main.netMode == NetmodeID.Server ? whoAmI : playerIndex;

			TransformationPlayer transformationPlayer = Main.player[targetIndex].GetModPlayer<TransformationPlayer>();
			transformationPlayer.ActiveFormIndex = activeFormIndex;
			transformationPlayer.EightGatesLevel = eightGatesLevel;

			if (Main.netMode == NetmodeID.Server)
			{
				ModPacket relay = ModContent.GetInstance<NarutoOverhaul>().GetPacket();
				relay.Write((byte)NetMessageType.SyncTransformation);
				relay.Write((byte)targetIndex);
				relay.Write((sbyte)activeFormIndex);
				relay.Write((byte)eightGatesLevel);
				relay.Send(-1, whoAmI);
			}
		}
	}
}
