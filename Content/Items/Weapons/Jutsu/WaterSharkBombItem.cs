using Microsoft.Xna.Framework;
using NarutoOverhaul.Common.Systems;
using NarutoOverhaul.Content.Projectiles;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace NarutoOverhaul.Content.Items.Weapons.Jutsu
{
	// Water Style: Water Shark Bomb - see WaterSharkBombProjectile.
	public class WaterSharkBombItem : NinjutsuJutsuItemBase
	{
		protected override float ChakraCost => 22f;

		protected override bool IsUnlocked => StoryProgressSystem.DownedOrochimaru;

		protected override string RequiredBossName => "Orochimaru";

		public override void SetDefaults()
		{
			Item.width = 32;
			Item.height = 32;
			Item.damage = 34;
			Item.DamageType = ModContent.GetInstance<NinjutsuDamageClass>();
			Item.noMelee = true;
			Item.knockBack = 5f;
			Item.useStyle = ItemUseStyleID.Shoot;
			Item.useAnimation = 26;
			Item.useTime = 26;
			Item.autoReuse = true;
			Item.shoot = ModContent.ProjectileType<WaterSharkBombProjectile>();
			Item.shootSpeed = 11f;
			Item.value = Item.sellPrice(gold: 4);
			Item.rare = ItemRarityID.LightRed;
			Item.UseSound = SoundID.Item21;
		}
	}
}
