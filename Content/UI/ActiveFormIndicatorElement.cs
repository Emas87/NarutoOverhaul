using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using NarutoOverhaul.Common.Players;
using NarutoOverhaul.Common.Systems;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using Terraria.UI;

namespace NarutoOverhaul.Content.UI
{
	// Draws nothing when no TransformationForm is active, otherwise the active form's own buff
	// icon (reused - no separate indicator art) plus its display name just below the Chakra/Stamina bars - so a toggled mode
	// (Sage Mode, Chakra Control, ...) is visible at a glance instead of only inferable from buffs.
	public class ActiveFormIndicatorElement : UIElement
	{
		private const float IconScale = 0.75f;

		protected override void DrawSelf(SpriteBatch spriteBatch)
		{
			if (!ModContent.GetInstance<NarutoOverhaulConfig>().ShowActiveFormIndicator)
			{
				return;
			}

			TransformationPlayer transformationPlayer = Main.LocalPlayer.GetModPlayer<TransformationPlayer>();

			if (transformationPlayer.ActiveFormIndex == -1)
			{
				return;
			}

			TransformationForm form = TransformationSystem.RegisteredForms[transformationPlayer.ActiveFormIndex];
			CalculatedStyle dimensions = GetDimensions();
			Vector2 position = new Vector2(dimensions.X, dimensions.Y);

			// Vanilla buff icons are 32x32; drawn at IconScale so the icon sits on the text line.
			Texture2D icon = TextureAssets.Buff[form.BuffType].Value;
			spriteBatch.Draw(icon, position, null, Color.White, 0f, Vector2.Zero, IconScale, SpriteEffects.None, 0f);

			Vector2 labelPosition = position + new Vector2((icon.Width * IconScale) + 6f, 2f);
			Terraria.Utils.DrawBorderString(spriteBatch, form.DisplayName, labelPosition, Color.White, 1f, 0f, 0f, -1);
		}
	}
}
