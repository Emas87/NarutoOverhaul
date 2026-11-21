using System.Collections.Generic;
using Microsoft.Xna.Framework;
using NarutoOverhaul.Common.Players;
using NarutoOverhaul.Common.Systems;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace NarutoOverhaul.Content.Items.Weapons.Jutsu
{
	// Shared shape for the Phase 1 Ninjutsu pack (ROADMAP.md section 5): story gate + chakra check in
	// CanUseItem, chakra spent at cast time, and the two standard tooltip lines. The older jutsu
	// (RasenganItem, ChidoriItem, ...) each hand-roll this same boilerplate; they're left as-is.
	//
	// Projectile jutsu override Cast() (called from Shoot only after chakra was actually spent) and
	// return whether vanilla should still spawn Item.shoot. Non-projectile jutsu (Mystical Palm) set
	// Item.shoot = 0 and spend chakra themselves via TrySpendChakra in UseItem.
	public abstract class NinjutsuJutsuItemBase : ModItem
	{
		protected abstract float ChakraCost { get; }

		protected abstract bool IsUnlocked { get; }

		// Boss name shown as "Requires <name> defeated".
		protected abstract string RequiredBossName { get; }

		public override bool CanUseItem(Player player)
		{
			return IsUnlocked && player.GetModPlayer<ChakraPlayer>().Chakra >= ChakraCost;
		}

		public sealed override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
		{
			if (!TrySpendChakra(player))
			{
				return false;
			}

			return Cast(player, source, position, velocity, type, damage, knockback);
		}

		protected virtual bool Cast(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
		{
			return true;
		}

		protected bool TrySpendChakra(Player player)
		{
			return player.GetModPlayer<ChakraPlayer>().TrySpendChakra(ChakraCost);
		}

		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			tooltips.Add(new TooltipLine(Mod, "ChakraCost", $"Uses {ChakraCost} Chakra"));
			tooltips.Add(new TooltipLine(Mod, "StoryRequirement", $"Requires {RequiredBossName} defeated"));
		}
	}
}
