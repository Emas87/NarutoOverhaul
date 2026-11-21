using Microsoft.Xna.Framework;
using NarutoOverhaul.Common.Systems;
using NarutoOverhaul.Content.Projectiles;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace NarutoOverhaul.Content.Items.Weapons.Jutsu
{
	// Wind Style: Rasenshuriken - see RasenshurikenProjectile.
	public class RasenshurikenItem : NinjutsuJutsuItemBase
	{
		protected override float ChakraCost => 45f;

		protected override bool IsUnlocked => StoryProgressSystem.DownedPain;

		protected override string RequiredBossName => "Pain";

		public override void SetDefaults()
		{
			Item.width = 40;
			Item.height = 40;
			Item.damage = 70;
			Item.DamageType = ModContent.GetInstance<NinjutsuDamageClass>();
			Item.noMelee = true;
			Item.knockBack = 4f;
			Item.useStyle = ItemUseStyleID.Swing;
			Item.noUseGraphic = true;
			Item.useAnimation = 40;
			Item.useTime = 40;
			Item.autoReuse = false;
			Item.shoot = ModContent.ProjectileType<RasenshurikenProjectile>();
			Item.shootSpeed = 9f;
			Item.value = Item.sellPrice(gold: 14);
			Item.rare = ItemRarityID.Yellow;
			Item.UseSound = SoundID.Item60;
		}
	}
}
