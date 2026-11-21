using Microsoft.Xna.Framework;
using NarutoOverhaul.Common.Systems;
using NarutoOverhaul.Content.Projectiles;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace NarutoOverhaul.Content.Items.Weapons.Jutsu
{
	// Wood Style: Deep Forest Emergence - see DeepForestProjectile / DeepForestSpikeProjectile.
	public class DeepForestItem : NinjutsuJutsuItemBase
	{
		protected override float ChakraCost => 50f;

		protected override bool IsUnlocked => StoryProgressSystem.DownedMadara;

		protected override string RequiredBossName => "Madara";

		public override void SetDefaults()
		{
			Item.width = 34;
			Item.height = 34;
			Item.damage = 80;
			Item.DamageType = ModContent.GetInstance<NinjutsuDamageClass>();
			Item.noMelee = true;
			Item.knockBack = 7f;
			Item.useStyle = ItemUseStyleID.HoldUp;
			Item.useAnimation = 40;
			Item.useTime = 40;
			Item.autoReuse = false;
			Item.shoot = ModContent.ProjectileType<DeepForestProjectile>();
			Item.shootSpeed = 1f;
			Item.value = Item.sellPrice(gold: 18);
			Item.rare = ItemRarityID.Red;
			Item.UseSound = SoundID.Item69;
		}

		protected override bool Cast(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
		{
			Projectile.NewProjectile(source, player.Center, Vector2.Zero, type, damage, knockback, player.whoAmI, player.direction);
			return false;
		}
	}
}
