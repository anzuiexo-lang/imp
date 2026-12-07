using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace ImpalerMod.Players
{
    // Sayap iblis + efek aura/idle/hover/dash di sekitar pemain saat Impaler Charm dipakai
    public class ImpalerWingsLayer : PlayerDrawLayer
    {
        // sprite sayap: 4 frame (Open, Mid, Close, Return) disusun vertikal, titik bahu di (AX, AY)
        private const int FW = 107, FH = 118, Frames = 4;
        private static readonly Vector2 Anchor = new Vector2(100f, 49f);

        // atlas efek (ImpalerFx.png)
        private static readonly Rectangle AuraRect = new Rectangle(0, 0, 170, 156);
        private static readonly Rectangle IdleRect = new Rectangle(178, 0, 130, 86);
        private static readonly Rectangle HoverRect = new Rectangle(316, 0, 78, 99);
        private static readonly Rectangle DashRect = new Rectangle(402, 0, 240, 86);

        public override Position GetDefaultPosition() => new BeforeParent(PlayerDrawLayers.Wings);

        public override bool GetDefaultVisibility(PlayerDrawSet drawInfo) {
            Player p = drawInfo.drawPlayer;
            return !p.dead && p.GetModPlayer<ImpalerPlayer>().wingsVisible;
        }

        private static void Add(PlayerDrawSet info, Texture2D tex, Vector2 pos, Rectangle src, Color color, float rot, Vector2 origin, float scale, SpriteEffects fx) {
            info.DrawDataCache.Add(new DrawData(tex, pos, src, color, rot, origin, scale, fx, 0));
        }

        protected override void Draw(ref PlayerDrawSet drawInfo) {
            Player p = drawInfo.drawPlayer;
            float shadow = 1f - drawInfo.shadow;
            Texture2D wings = ModContent.Request<Texture2D>("ImpalerMod/Content/Items/ImpalerWings", AssetRequestMode.ImmediateLoad).Value;
            Texture2D fxTex = ModContent.Request<Texture2D>("ImpalerMod/Content/Items/ImpalerFx", AssetRequestMode.ImmediateLoad).Value;

            int dir = p.direction;
            float time = Main.GameUpdateCount;
            float speed = p.velocity.Length();
            bool airborne = p.velocity.Y != 0f || p.controlJump;
            bool fast = speed > 8f;
            Vector2 center = (drawInfo.Position - Main.screenPosition + new Vector2(p.width / 2f, p.height / 2f + p.gfxOffY)).Floor();
            Color glow = new Color(255, 50, 70, 0);

            // empat kristal mengorbit pemain
            Texture2D crystal = ModContent.Request<Texture2D>("ImpalerMod/Content/Items/ImpalerCrystal", AssetRequestMode.ImmediateLoad).Value;
            Vector2 cOrigin = crystal.Size() / 2f;
            for (int k = 0; k < 4; k++) {
                float ang = time * 0.035f + k * MathHelper.PiOver2;
                Vector2 off = new Vector2((float)Math.Cos(ang) * 56f, (float)Math.Sin(ang) * 20f - 8f);
                float depth = 0.85f + 0.25f * (float)Math.Sin(ang);
                float rot = (float)Math.Cos(ang) * 0.4f;
                Rectangle full = new Rectangle(0, 0, crystal.Width, crystal.Height);
                Add(drawInfo, crystal, center + off, full, glow * (0.6f * shadow), rot, cOrigin, depth * 1.3f, SpriteEffects.None);
                Add(drawInfo, crystal, center + off, full, Color.White * (0.95f * shadow), rot, cOrigin, depth, SpriteEffects.None);
            }

            // aura berdenyut di belakang pemain
            float pulse = 0.85f + 0.15f * (float)Math.Sin(time * 0.07f);
            Add(drawInfo, fxTex, center, AuraRect, Color.White * (0.38f * shadow), time * 0.004f * dir, AuraRect.Size() / 2f, 0.95f * pulse, SpriteEffects.None);

            // efek idle di tanah, hover di udara, dash saat melaju kencang
            if (!airborne) {
                float a = 0.55f + 0.2f * (float)Math.Sin(time * 0.05f);
                Add(drawInfo, fxTex, center + new Vector2(0f, -6f), IdleRect, Color.White * (a * shadow), (float)Math.Sin(time * 0.02f) * 0.1f, IdleRect.Size() / 2f, 0.9f, SpriteEffects.None);
            }
            else if (!fast) {
                float bob = (float)Math.Sin(time * 0.1f) * 4f;
                Add(drawInfo, fxTex, center + new Vector2(0f, -4f + bob), HoverRect, Color.White * (0.7f * shadow), 0f, HoverRect.Size() / 2f, 1f, SpriteEffects.None);
            }
            else {
                Vector2 vdir = p.velocity.SafeNormalize(Vector2.UnitX);
                float da = Math.Min(1f, (speed - 8f) / 5f) * shadow;
                Vector2 dashOrigin = new Vector2(DashRect.Width * 0.82f, DashRect.Height / 2f);
                Add(drawInfo, fxTex, center - vdir * 6f, DashRect, Color.White * (0.9f * da), vdir.ToRotation(), dashOrigin, 1f, SpriteEffects.None);
                Add(drawInfo, fxTex, center - vdir * 6f, DashRect, glow * (0.5f * da), vdir.ToRotation(), dashOrigin, 1.12f, SpriteEffects.None);
            }

            // pilih frame sayap: terbang cepat = kepak cepat, melayang = pelan, di tanah = menutup
            int frame = airborne ? (int)((Main.GameUpdateCount / (fast ? 4u : 9u)) % Frames) : 2;
            Rectangle src = new Rectangle(0, frame * FH, FW, FH);
            Vector2 origin = dir == 1 ? Anchor : new Vector2(FW - Anchor.X, Anchor.Y);
            SpriteEffects flip = dir == 1 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
            float tilt = MathHelper.Clamp(-p.velocity.Y * 0.015f, -0.2f, 0.2f) * dir;
            Vector2 shoulder = center + new Vector2(-5f * dir, -9f);

            // sayap jauh (lebih gelap, sedikit bergeser) lalu sayap dekat
            Add(drawInfo, wings, shoulder + new Vector2(9f * dir, -7f), src, new Color(140, 110, 130) * shadow, tilt, origin, 0.85f, flip);
            Add(drawInfo, wings, shoulder, src, Color.White * shadow, tilt, origin, 1f, flip);
            Add(drawInfo, wings, shoulder, src, glow * (0.35f * shadow), tilt, origin, 1.05f, flip);
        }
    }
}
