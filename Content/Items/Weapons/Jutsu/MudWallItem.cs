using Microsoft.Xna.Framework;
using NarutoOverhaul.Common.Systems;
using NarutoOverhaul.Content.Projectiles;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace NarutoOverhaul.Content.Items.Weapons.Jutsu
{
	// Earth Style: Mud Wall - see MudWallProjectile.
	public class MudWallItem : NinjutsuJutsuItemBase
	{
		private const float WallDistance = 52f;

		protected override float ChakraCost => 25f;

		protected override bool IsUnlocked => StoryProgressSystem.DownedShukaku;

		protected override string RequiredBossName => "Shukaku";

		public override void SetDefaults()
		{
			Item.width = 30;
			Item.height = 30;
			Item.damage = 16;
			Item.DamageType = ModContent.GetInstance<NinjutsuDamageClass>();
			Item.noMelee = true;
			Item.knockBack = 8f;
			Item.useStyle = ItemUseStyleID.HoldUp;
			Item.useAnimation = 30;
			Item.useTime = 30;
			Item.autoReuse = false;
			Item.shoot = ModContent.ProjectileType<MudWallProjectile>();
			Item.shootSpeed = 1f;
			Item.value = Item.sellPrice(gold: 3);
			Item.rare = ItemRarityID.Green;
			Item.UseSound = SoundID.Item69;
		}

		protected override bool Cast(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
		{
			float x = player.Center.X + player.direction * WallDistance;
			float groundY = Common.Projectiles.GroundFinder.FindGroundY(new Vector2(x, player.Center.Y));
			Projectile.NewProjectile(source, new Vector2(x, groundY - 1f), Vector2.Zero, type, damage, knockback, player.whoAmI);
			return false;
		}
	}
}
