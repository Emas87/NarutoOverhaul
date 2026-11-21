using Microsoft.Xna.Framework;
using NarutoOverhaul.Common.Systems;
using NarutoOverhaul.Content.Projectiles;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace NarutoOverhaul.Content.Items.Weapons.Jutsu
{
	// Kirin - see KirinProjectile. Strikes wherever the cursor is pointing.
	public class KirinItem : NinjutsuJutsuItemBase
	{
		private const float MaxRange = 900f;

		protected override float ChakraCost => 60f;

		protected override bool IsUnlocked => StoryProgressSystem.DownedMadara;

		protected override string RequiredBossName => "Madara";

		public override void SetDefaults()
		{
			Item.width = 36;
			Item.height = 36;
			Item.damage = 130;
			Item.DamageType = ModContent.GetInstance<NinjutsuDamageClass>();
			Item.noMelee = true;
			Item.knockBack = 9f;
			Item.useStyle = ItemUseStyleID.HoldUp;
			Item.useAnimation = 60;
			Item.useTime = 60;
			Item.autoReuse = false;
			Item.shoot = ModContent.ProjectileType<KirinProjectile>();
			Item.shootSpeed = 1f;
			Item.value = Item.sellPrice(gold: 20);
			Item.rare = ItemRarityID.Red;
			Item.UseSound = SoundID.Item93;
		}

		protected override bool Cast(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
		{
			// Shoot only runs on the caster's client, so Main.MouseWorld is the caster's own cursor.
			Vector2 offset = Main.MouseWorld - player.Center;
			if (offset.Length() > MaxRange)
			{
				offset = Vector2.Normalize(offset) * MaxRange;
			}

			Projectile.NewProjectile(source, player.Center + offset, Vector2.Zero, type, damage, knockback, player.whoAmI);
			return false;
		}
	}
}
