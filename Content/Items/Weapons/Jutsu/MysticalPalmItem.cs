using NarutoOverhaul.Common.Systems;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace NarutoOverhaul.Content.Items.Weapons.Jutsu
{
	// Medical Ninjutsu: Mystical Palm Technique - the mod's first support jutsu. Converts chakra
	// straight into health; no projectile, slow to cast so it can't replace potions mid-combo.
	public class MysticalPalmItem : NinjutsuJutsuItemBase
	{
		public const int HealAmount = 40;

		protected override float ChakraCost => 30f;

		protected override bool IsUnlocked => StoryProgressSystem.DownedHaku;

		protected override string RequiredBossName => "Haku";

		public override void SetDefaults()
		{
			Item.width = 30;
			Item.height = 30;
			Item.useStyle = ItemUseStyleID.HoldUp;
			Item.useAnimation = 50;
			Item.useTime = 50;
			Item.autoReuse = false;
			Item.value = Item.sellPrice(gold: 2);
			Item.rare = ItemRarityID.Green;
			Item.UseSound = SoundID.Item4;
		}

		public override bool CanUseItem(Player player)
		{
			return base.CanUseItem(player) && player.statLife < player.statLifeMax2;
		}

		public override bool? UseItem(Player player)
		{
			if (player.whoAmI != Main.myPlayer || !TrySpendChakra(player))
			{
				return true;
			}

			player.Heal(HealAmount);
			Common.VFX.ChakraVFX.SpawnBurstEffect<Projectiles.Bursts.HealingBurstProjectile>(player.Center, 2.5f);
			return true;
		}
	}
}
