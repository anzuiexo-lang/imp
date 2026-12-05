using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ImpalerMod.Content.Projectiles
{
    // Efek visual murni (tanpa damage): ledakan dan cincin di tanah. ai[0] = skala (0 = 1x)
    public abstract class ImpalerFxBase : ModProjectile
    {
        protected const int Life = 20;
        protected virtual float OriginY => 0.5f;

        public override void SetDefaults() {
            Projectile.width = 8;
            Projectile.height = 8;
            Projectile.friendly = false;
            Projectile.hostile = false;
            Projectile.penetrate = -1;
            Projectile.timeLeft = Life;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
        }

        public override void AI() {
            Lighting.AddLight(Projectile.Center, 0.8f, 0.1f, 0.2f);
        }

        public override bool PreDraw(ref Color lightColor) {
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            float t = 1f - Projectile.timeLeft / (float)Life;
            float scale = Projectile.ai[0] > 0f ? Projectile.ai[0] : 1f;
            float s = scale * (0.55f + 0.65f * (1f - (1f - t) * (1f - t)));
            float a = 1f - t * t;
            Vector2 origin = new Vector2(tex.Width / 2f, tex.Height * OriginY);
            Vector2 pos = Projectile.Center - Main.screenPosition;
            Main.EntitySpriteDraw(tex, pos, null, Color.White * a, 0f, origin, s, SpriteEffects.None, 0);
            Main.EntitySpriteDraw(tex, pos, null, new Color(255, 40, 60, 0) * (a * 0.5f), 0f, origin, s * 1.08f, SpriteEffects.None, 0);
            return false;
        }
    }

    public class ImpalerBurst : ImpalerFxBase
    {
        protected override float OriginY => 0.9f;
    }

    public class ImpalerRing : ImpalerFxBase
    {
    }

    // Slash klik kiri: melesat ke arah kursor lalu mengejar musuh terdekat
    public class ImpalerSlash : ModProjectile
    {
        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = 8;
            ProjectileID.Sets.TrailingMode[Type] = 2;
        }

        public override void SetDefaults() {
            Projectile.width = 70;
            Projectile.height = 70;
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = 5;
            Projectile.timeLeft = 80;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 12;
        }

        private NPC FindTarget() {
            NPC best = null;
            float bestDist = 800f;
            for (int i = 0; i < Main.maxNPCs; i++) {
                NPC n = Main.npc[i];
                if (!n.CanBeChasedBy(Projectile))
                    continue;
                float d = Vector2.Distance(n.Center, Projectile.Center);
                if (d < bestDist) {
                    bestDist = d;
                    best = n;
                }
            }
            return best;
        }

        public override void AI() {
            float speed = Math.Max(Projectile.velocity.Length(), 18f);
            NPC target = FindTarget();
            if (target != null) {
                Vector2 desired = (target.Center - Projectile.Center).SafeNormalize(Projectile.velocity.SafeNormalize(Vector2.UnitX)) * speed;
                Projectile.velocity = Vector2.Lerp(Projectile.velocity, desired, 0.18f);
            }
            Projectile.rotation = Projectile.velocity.ToRotation();
            Lighting.AddLight(Projectile.Center, 1f, 0.2f, 0.25f);

            if (Main.rand.NextBool(2)) {
                Dust d = Dust.NewDustDirect(Projectile.Center - new Vector2(8f), 16, 16, DustID.RedTorch, 0f, 0f, 100, default, 1.4f);
                d.noGravity = true;
                d.velocity = -Projectile.velocity * 0.1f;

                Dust smoke = Dust.NewDustDirect(Projectile.Center - new Vector2(8f), 16, 16, DustID.Smoke, 0f, 0f, 200, Color.Black, 1.6f);
                smoke.noGravity = true;
                smoke.velocity = -Projectile.velocity * 0.05f;
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            for (int i = 0; i < 10; i++) {
                Dust d = Dust.NewDustDirect(target.Center - new Vector2(10f), 20, 20, DustID.RedTorch, 0f, 0f, 100, default, 1.6f);
                d.noGravity = true;
                d.velocity = Main.rand.NextVector2Circular(6f, 6f);
            }
            if (Projectile.owner == Main.myPlayer)
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), target.Bottom, Vector2.Zero, ModContent.ProjectileType<ImpalerBurst>(), 0, 0f, Projectile.owner, 0.7f);
        }

        public override bool PreDraw(ref Color lightColor) {
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            Vector2 origin = tex.Size() / 2f;
            for (int i = Projectile.oldPos.Length - 1; i >= 1; i--) {
                if (Projectile.oldPos[i] == Vector2.Zero)
                    continue;
                float t = 1f - i / (float)Projectile.oldPos.Length;
                Vector2 pos = Projectile.oldPos[i] + Projectile.Size / 2f - Main.screenPosition;
                Main.EntitySpriteDraw(tex, pos, null, new Color(255, 50, 70, 0) * (t * 0.4f), Projectile.oldRot[i], origin, 0.8f + 0.2f * t, SpriteEffects.None, 0);
            }
            Vector2 center = Projectile.Center - Main.screenPosition;
            Main.EntitySpriteDraw(tex, center, null, new Color(255, 40, 60, 0) * 0.6f, Projectile.rotation, origin, 1.15f, SpriteEffects.None, 0);
            Main.EntitySpriteDraw(tex, center, null, Color.White, Projectile.rotation, origin, 1f, SpriteEffects.None, 0);
            return false;
        }
    }

    // Portal di belakang musuh klik kanan. ai[0] = index NPC target.
    // Membuka portal lalu menembakkan pedang tusukan (ImpalerLance) menembus musuh.
    public class ImpalerRift : ModProjectile
    {
        private const int StabTime = 18;
        private Vector2 aim = Vector2.UnitX;

        public override void SetDefaults() {
            Projectile.width = 60;
            Projectile.height = 60;
            Projectile.friendly = false; // portal sendiri tidak melukai; pedangnya yang kena
            Projectile.hostile = false;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 50;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
        }

        public override void AI() {
            int idx = (int)Projectile.ai[0];
            NPC t = (idx >= 0 && idx < Main.maxNPCs && Main.npc[idx].active) ? Main.npc[idx] : null;
            if (t != null)
                aim = (t.Center - Projectile.Center).SafeNormalize(aim);

            Projectile.localAI[0] += 1f;
            int timer = (int)Projectile.localAI[0];
            Lighting.AddLight(Projectile.Center, 0.9f, 0.1f, 0.2f);

            if (timer < StabTime) {
                Vector2 pos = Projectile.Center + Main.rand.NextVector2CircularEdge(50f, 50f);
                Dust d = Dust.NewDustPerfect(pos, DustID.RedTorch, (Projectile.Center - pos) * 0.1f, 100, default, 1.4f);
                d.noGravity = true;
            }

            if (timer == StabTime) {
                for (int i = 0; i < 24; i++) {
                    Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.RedTorch, Main.rand.NextVector2Circular(9f, 9f), 100, default, 1.7f);
                    d.noGravity = true;
                }
                if (Projectile.owner == Main.myPlayer) {
                    Projectile lance = Projectile.NewProjectileDirect(Projectile.GetSource_FromThis(), Projectile.Center, aim * 46f,
                        ModContent.ProjectileType<ImpalerLance>(), Projectile.damage, Projectile.knockBack, Projectile.owner);
                    lance.CritChance = Projectile.CritChance;
                    Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero,
                        ModContent.ProjectileType<ImpalerRing>(), 0, 0f, Projectile.owner, 0.8f);
                }
            }
        }

        public override bool PreDraw(ref Color lightColor) {
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            Vector2 origin = tex.Size() / 2f;
            int timer = (int)Projectile.localAI[0];

            float s;
            if (timer < StabTime)
                s = MathHelper.SmoothStep(0f, 1f, timer / (float)StabTime);
            else if (Projectile.timeLeft < 14)
                s = Projectile.timeLeft / 14f;
            else
                s = 1f + 0.05f * (float)Math.Sin(timer * 0.8f);

            Vector2 pos = Projectile.Center - Main.screenPosition;
            float rot = aim.ToRotation();
            Vector2 scale = new Vector2(s * 0.9f, s) * 1.3f;
            Main.EntitySpriteDraw(tex, pos, null, new Color(255, 40, 60, 0) * 0.45f, rot, origin, scale * 1.12f, SpriteEffects.None, 0);
            Main.EntitySpriteDraw(tex, pos, null, Color.White * Math.Min(1f, s * 1.5f), rot, origin, scale, SpriteEffects.None, 0);
            return false;
        }
    }

    // Pedang merah yang keluar dari portal dan menembus musuh
    public class ImpalerLance : ModProjectile
    {
        public override void SetDefaults() {
            Projectile.width = 40;
            Projectile.height = 40;
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 12;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1; // tiap musuh kena sekali
        }

        public override void AI() {
            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
            Lighting.AddLight(Projectile.Center, 1f, 0.25f, 0.3f);
            Dust d = Dust.NewDustDirect(Projectile.Center - new Vector2(6f), 12, 12, DustID.RedTorch, 0f, 0f, 100, default, 1.5f);
            d.noGravity = true;
            d.velocity *= 0.2f;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            for (int i = 0; i < 18; i++) {
                Dust d = Dust.NewDustDirect(target.Center - new Vector2(10f), 20, 20, DustID.RedTorch, 0f, 0f, 100, default, 1.8f);
                d.noGravity = true;
                d.velocity = Main.rand.NextVector2Circular(8f, 8f);
            }
            if (Projectile.owner == Main.myPlayer) {
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), target.Bottom, Vector2.Zero, ModContent.ProjectileType<ImpalerBurst>(), 0, 0f, Projectile.owner, 1.1f);
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), target.Bottom, Vector2.Zero, ModContent.ProjectileType<ImpalerRing>(), 0, 0f, Projectile.owner, 0.9f);
            }
        }

        public override bool PreDraw(ref Color lightColor) {
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            Texture2D streak = ModContent.Request<Texture2D>("ImpalerMod/Content/Projectiles/ImpalerStreak", AssetRequestMode.ImmediateLoad).Value;
            Vector2 dir = Projectile.velocity.SafeNormalize(Vector2.UnitX);
            Vector2 center = Projectile.Center - Main.screenPosition;

            // jejak cahaya di belakang pedang (kepala di kanan, diputar ke arah gerak)
            Main.EntitySpriteDraw(streak, center + dir * 30f, null, new Color(255, 60, 80, 0), dir.ToRotation(),
                new Vector2(streak.Width, streak.Height / 2f), new Vector2(1.6f, 1.2f), SpriteEffects.None, 0);

            Vector2 origin = tex.Size() / 2f;
            Main.EntitySpriteDraw(tex, center, null, new Color(255, 40, 60, 0) * 0.5f, Projectile.rotation, origin, 1.35f, SpriteEffects.None, 0);
            Main.EntitySpriteDraw(tex, center, null, Color.White, Projectile.rotation, origin, 1.2f, SpriteEffects.None, 0);
            return false;
        }
    }
}
