using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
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

    // Slash klik kiri: besar, melesat ke arah kursor lalu mengejar musuh terdekat
    public class ImpalerSlash : ModProjectile
    {
        private const float DrawScale = 2.2f;

        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = 8;
            ProjectileID.Sets.TrailingMode[Type] = 2;
        }

        public override void SetDefaults() {
            Projectile.width = 140;
            Projectile.height = 140;
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = 6;
            Projectile.timeLeft = 80;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 12;
        }

        private NPC FindTarget() {
            NPC best = null;
            float bestDist = 900f;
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
                Dust d = Dust.NewDustDirect(Projectile.Center - new Vector2(30f), 60, 60, DustID.RedTorch, 0f, 0f, 100, default, 1.6f);
                d.noGravity = true;
                d.velocity = -Projectile.velocity * 0.1f;

                Dust smoke = Dust.NewDustDirect(Projectile.Center - new Vector2(30f), 60, 60, DustID.Smoke, 0f, 0f, 200, Color.Black, 1.8f);
                smoke.noGravity = true;
                smoke.velocity = -Projectile.velocity * 0.05f;
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            for (int i = 0; i < 12; i++) {
                Dust d = Dust.NewDustDirect(target.Center - new Vector2(10f), 20, 20, DustID.RedTorch, 0f, 0f, 100, default, 1.7f);
                d.noGravity = true;
                d.velocity = Main.rand.NextVector2Circular(7f, 7f);
            }
            if (Projectile.owner == Main.myPlayer)
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), target.Bottom, Vector2.Zero, ModContent.ProjectileType<ImpalerBurst>(), 0, 0f, Projectile.owner, 0.8f);
        }

        public override bool PreDraw(ref Color lightColor) {
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            Vector2 origin = tex.Size() / 2f;
            for (int i = Projectile.oldPos.Length - 1; i >= 1; i--) {
                if (Projectile.oldPos[i] == Vector2.Zero)
                    continue;
                float t = 1f - i / (float)Projectile.oldPos.Length;
                Vector2 pos = Projectile.oldPos[i] + Projectile.Size / 2f - Main.screenPosition;
                Main.EntitySpriteDraw(tex, pos, null, new Color(255, 50, 70, 0) * (t * 0.4f), Projectile.oldRot[i], origin, DrawScale * (0.8f + 0.2f * t), SpriteEffects.None, 0);
            }
            Vector2 center = Projectile.Center - Main.screenPosition;
            Main.EntitySpriteDraw(tex, center, null, new Color(255, 40, 60, 0) * 0.6f, Projectile.rotation, origin, DrawScale * 1.12f, SpriteEffects.None, 0);
            Main.EntitySpriteDraw(tex, center, null, Color.White, Projectile.rotation, origin, DrawScale, SpriteEffects.None, 0);
            return false;
        }
    }

    // Portal di belakang musuh klik kanan. ai[0] = index NPC target.
    // Membuka portal lalu menembakkan pedang tusukan (ImpalerLance) menembus musuh.
    public class ImpalerRift : ModProjectile
    {
        private const int StabTime = 22;
        private Vector2 aim = Vector2.UnitX;

        public override void SetDefaults() {
            Projectile.width = 60;
            Projectile.height = 60;
            Projectile.friendly = false; // portal sendiri tidak melukai; pedangnya yang kena
            Projectile.hostile = false;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 70;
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

            if (timer == 1)
                SoundEngine.PlaySound(new SoundStyle("ImpalerMod/Content/Sounds/Portal") { Volume = 0.8f, PitchVariance = 0.1f }, Projectile.Center);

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
                    // jarak tempuh pedang: dari portal sampai menembus musuh
                    float dist = (t != null ? Vector2.Distance(Projectile.Center, t.Center) : 250f) + 40f;
                    Projectile lance = Projectile.NewProjectileDirect(Projectile.GetSource_FromThis(), Projectile.Center, aim * 30f,
                        ModContent.ProjectileType<ImpalerLance>(), Projectile.damage, Projectile.knockBack, Projectile.owner, dist);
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
            else if (Projectile.timeLeft < 16)
                s = Projectile.timeLeft / 16f;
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

    // Pedang merah yang keluar dari portal, menembus musuh, lalu tertancap sebentar.
    // ai[0] = jarak yang harus ditempuh (piksel).
    public class ImpalerLance : ModProjectile
    {
        private const float Speed = 34f;
        private const int Life = 50;
        private Vector2 dir = Vector2.Zero;
        private static Asset<Texture2D> streakAsset;

        public override void SetStaticDefaults() {
            const string path = "ImpalerMod/Content/Projectiles/ImpalerStreak";
            if (ModContent.HasAsset(path))
                streakAsset = ModContent.Request<Texture2D>(path);
        }

        public override void Unload() {
            streakAsset = null;
        }

        public override void SetDefaults() {
            Projectile.width = 56;
            Projectile.height = 56;
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = -1;
            Projectile.timeLeft = Life;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1; // tiap musuh kena sekali
        }

        public override void AI() {
            if (dir == Vector2.Zero) {
                dir = Projectile.velocity.SafeNormalize(Vector2.UnitX);
                Projectile.localAI[0] = Projectile.ai[0]; // sisa jarak
                SoundEngine.PlaySound(new SoundStyle("ImpalerMod/Content/Sounds/Stab") { Volume = 0.9f, PitchVariance = 0.1f }, Projectile.Center);
            }
            Projectile.rotation = dir.ToRotation() + MathHelper.PiOver2;

            if (Projectile.localAI[0] > 0f) {
                float step = Math.Min(Speed, Projectile.localAI[0]);
                Projectile.velocity = dir * step;
                Projectile.localAI[0] -= step;
            }
            else {
                Projectile.velocity = Vector2.Zero; // tertancap
            }

            Lighting.AddLight(Projectile.Center, 1f, 0.25f, 0.3f);
            Dust d = Dust.NewDustDirect(Projectile.Center - new Vector2(10f), 20, 20, DustID.RedTorch, 0f, 0f, 100, default, 1.5f);
            d.noGravity = true;
            d.velocity *= 0.2f;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            SoundEngine.PlaySound(new SoundStyle("ImpalerMod/Content/Sounds/Impact") { Volume = 0.9f, PitchVariance = 0.15f }, target.Center);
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
            Vector2 dirNow = dir == Vector2.Zero ? Projectile.velocity.SafeNormalize(Vector2.UnitX) : dir;
            Vector2 center = Projectile.Center - Main.screenPosition;
            float fade = Math.Min(1f, Projectile.timeLeft / 15f);
            bool moving = Projectile.localAI[0] > 0f;

            // jejak cahaya saat melesat (kepala di kanan, diputar ke arah gerak)
            if (moving && streakAsset != null && streakAsset.IsLoaded) {
                Texture2D streak = streakAsset.Value;
                Main.EntitySpriteDraw(streak, center, null, new Color(255, 60, 80, 0), dirNow.ToRotation(),
                    new Vector2(streak.Width, streak.Height / 2f), new Vector2(1.8f, 1.3f), SpriteEffects.None, 0);
            }

            // ujung pedang berada dekat titik pusat, badan memanjang ke belakang
            Vector2 origin = new Vector2(tex.Width / 2f, tex.Height * 0.12f);
            Main.EntitySpriteDraw(tex, center, null, new Color(255, 40, 60, 0) * (0.5f * fade), Projectile.rotation, origin, 1.55f, SpriteEffects.None, 0);
            Main.EntitySpriteDraw(tex, center, null, Color.White * fade, Projectile.rotation, origin, 1.4f, SpriteEffects.None, 0);
            return false;
        }
    }
}
