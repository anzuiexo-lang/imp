using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace ImpalerMod.Players
{
    // Menggambar sayap iblis di punggung pemain saat Impaler Charm dipakai
    public class ImpalerWingsLayer : PlayerDrawLayer
    {
        private const int FrameW = 124;
        private const int FrameH = 136;
        private const int Frames = 4;
        private static readonly Vector2 Anchor = new Vector2(112f, 84f);

        public override Position GetDefaultPosition() => new BeforeParent(PlayerDrawLayers.Wings);

        public override bool GetDefaultVisibility(PlayerDrawSet drawInfo) {
            Player p = drawInfo.drawPlayer;
            return !p.dead && p.GetModPlayer<ImpalerPlayer>().wingsVisible;
        }

        protected override void Draw(ref PlayerDrawSet drawInfo) {
            Player p = drawInfo.drawPlayer;
            Texture2D tex = ModContent.Request<Texture2D>("ImpalerMod/Content/Items/ImpalerWings", AssetRequestMode.ImmediateLoad).Value;

            bool flying = p.velocity.Y != 0f || p.controlJump;
            int frame = flying ? (int)((Main.GameUpdateCount / 4) % Frames) : 0;
            Rectangle src = new Rectangle(0, frame * FrameH, FrameW, FrameH);

            int dir = p.direction;
            Vector2 origin = dir == 1 ? Anchor : new Vector2(FrameW - Anchor.X, Anchor.Y);
            SpriteEffects fx = dir == 1 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
            Vector2 pos = drawInfo.Position - Main.screenPosition + new Vector2(p.width / 2f - 2f * dir, p.height / 2f - 6f + p.gfxOffY);
            pos = pos.Floor();
            float a = 1f - drawInfo.shadow;

            drawInfo.DrawDataCache.Add(new DrawData(tex, pos, src, Color.White * a, 0f, origin, 1f, fx, 0));
            drawInfo.DrawDataCache.Add(new DrawData(tex, pos, src, new Color(255, 40, 60, 0) * (0.3f * a), 0f, origin, 1.05f, fx, 0));
        }
    }
}
