using Microsoft.Xna.Framework;
using NarutoOverhaul.Common.Systems;
using NarutoOverhaul.Content.Projectiles;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace NarutoOverhaul.Content.Items.Weapons.Jutsu
{
	// Hidden Mist Jutsu (Zabuza's signature) - see HiddenMistProjectile.
	public class HiddenMistItem : NinjutsuJutsuItemBase
	{
		protected override float ChakraCost => 30f;

		protected override bool IsUnlocked => StoryProgressSystem.DownedHaku;

		protected override string RequiredBossName => "Haku";

		public override void SetDefaults()
		{
			Item.width = 30;
			Item.height = 30;
			Item.useStyle = ItemUseStyleID.HoldUp;
			Item.useAnimation = 40;
			Item.useTime = 40;
			Item.autoReuse = false;
			Item.shoot = ModContent.ProjectileType<HiddenMistProjectile>();
			Item.shootSpeed = 1f;
			Item.value = Item.sellPrice(gold: 2);
			Item.rare = ItemRarityID.Green;
			Item.UseSound = SoundID.Item45;
		}

		protected override bool Cast(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
		{
			Projectile.NewProjectile(source, player.Center, Vector2.Zero, type, 0, 0f, player.whoAmI);
			return false;
		}
	}
}
