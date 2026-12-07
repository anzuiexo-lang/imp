using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using ImpalerMod.Players;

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

    // ledakan kristal saat mendarat setelah terbang
    public class ImpalerLanding : ImpalerFxBase
    {
        protected override float OriginY => 0.92f;
    }

    // serpihan kristal saat pedang tusukan kena musuh
    public class ImpalerShards : ImpalerFxBase
    {
    }

    // Slash klik kiri: besar, melesat ke arah kursor lalu mengejar musuh terdekat
    public class ImpalerSlash : ModProjectile
    {
        private const float DrawScale = 1.7f;

        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = 8;
            ProjectileID.Sets.TrailingMode[Type] = 2;
        }

        public override void SetDefaults() {
            Projectile.width = 130;
            Projectile.height = 130;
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
                ImpalerShake.AddAt(Projectile.Center, 3f);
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
            Projectile.width = 70;
            Projectile.height = 70;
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
            ImpalerShake.AddAt(target.Center, 3.5f);
            for (int i = 0; i < 18; i++) {
                Dust d = Dust.NewDustDirect(target.Center - new Vector2(10f), 20, 20, DustID.RedTorch, 0f, 0f, 100, default, 1.8f);
                d.noGravity = true;
                d.velocity = Main.rand.NextVector2Circular(8f, 8f);
            }
            if (Projectile.owner == Main.myPlayer) {
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), target.Bottom, Vector2.Zero, ModContent.ProjectileType<ImpalerBurst>(), 0, 0f, Projectile.owner, 1.1f);
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), target.Bottom, Vector2.Zero, ModContent.ProjectileType<ImpalerRing>(), 0, 0f, Projectile.owner, 0.9f);
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), target.Center, Vector2.Zero, ModContent.ProjectileType<ImpalerShards>(), 0, 0f, Projectile.owner, 1.0f);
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
                    new Vector2(streak.Width, streak.Height / 2f), new Vector2(2.3f, 1.6f), SpriteEffects.None, 0);
            }

            // ujung pedang berada dekat titik pusat, badan memanjang ke belakang
            Vector2 origin = new Vector2(tex.Width / 2f, tex.Height * 0.12f);
            Main.EntitySpriteDraw(tex, center, null, new Color(255, 40, 60, 0) * (0.5f * fade), Projectile.rotation, origin, 2.5f, SpriteEffects.None, 0);
            Main.EntitySpriteDraw(tex, center, null, Color.White * fade, Projectile.rotation, origin, 2.25f, SpriteEffects.None, 0);
            return false;
        }
    }

    // Letusan darah di bawah musuh: peringatan dulu (cincin), lalu meledak naik. ai[1] = tunda tambahan (tick)
    public class ImpalerEruption : ModProjectile
    {
        private const int Delay = 14;
        public override string Texture => "ImpalerMod/Content/Projectiles/ImpalerLanding";

        public override void SetDefaults() {
            Projectile.width = 130;
            Projectile.height = 220;
            Projectile.friendly = false;
            Projectile.hostile = false;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 80;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
        }

        public override void AI() {
            Projectile.localAI[0] += 1f;
            int t = (int)Projectile.localAI[0];
            int fire = Delay + (int)Projectile.ai[1];
            Vector2 ground = new Vector2(Projectile.Center.X, Projectile.Bottom.Y);
            Lighting.AddLight(ground, 0.8f, 0.1f, 0.2f);

            if (t < fire) {
                Dust d = Dust.NewDustPerfect(ground + new Vector2(Main.rand.NextFloat(-50f, 50f), 0f), DustID.RedTorch, new Vector2(0f, -2f), 100, default, 1.4f);
                d.noGravity = true;
            }
            else if (t == fire) {
                Projectile.friendly = true;
                Projectile.timeLeft = 22;
                SoundEngine.PlaySound(new SoundStyle("ImpalerMod/Content/Sounds/Quake") { Volume = 0.55f, PitchVariance = 0.15f }, ground);
                ImpalerShake.AddAt(ground, 9f);
                for (int i = 0; i < 40; i++) {
                    Dust d = Dust.NewDustPerfect(ground, DustID.RedTorch, new Vector2(Main.rand.NextFloat(-6f, 6f), Main.rand.NextFloat(-12f, -2f)), 100, default, 1.9f);
                    d.noGravity = true;
                }
                if (Projectile.owner == Main.myPlayer) {
                    Projectile.NewProjectile(Projectile.GetSource_FromThis(), ground, Vector2.Zero, ModContent.ProjectileType<ImpalerLanding>(), 0, 0f, Projectile.owner, 1.3f);
                    Projectile.NewProjectile(Projectile.GetSource_FromThis(), ground, Vector2.Zero, ModContent.ProjectileType<ImpalerRing>(), 0, 0f, Projectile.owner, 1.0f);
                    Projectile.NewProjectile(Projectile.GetSource_FromThis(), ground + new Vector2(-85f, 0f), Vector2.Zero, ModContent.ProjectileType<ImpalerLanding>(), 0, 0f, Projectile.owner, 0.9f);
                    Projectile.NewProjectile(Projectile.GetSource_FromThis(), ground + new Vector2(85f, 0f), Vector2.Zero, ModContent.ProjectileType<ImpalerLanding>(), 0, 0f, Projectile.owner, 0.9f);
                    Projectile.NewProjectile(Projectile.GetSource_FromThis(), ground, Vector2.Zero, ModContent.ProjectileType<ImpalerShards>(), 0, 0f, Projectile.owner, 1.2f);
                }
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            SoundEngine.PlaySound(new SoundStyle("ImpalerMod/Content/Sounds/Impact") { Volume = 0.7f, PitchVariance = 0.15f }, target.Center);
        }

        public override bool PreDraw(ref Color lightColor) {
            int fire = Delay + (int)Projectile.ai[1];
            int t = (int)Projectile.localAI[0];
            if (t >= fire) {
                const string streakPath = "ImpalerMod/Content/Projectiles/ImpalerStreak";
                if (ModContent.HasAsset(streakPath)) {
                    Texture2D streak = ModContent.Request<Texture2D>(streakPath, AssetRequestMode.ImmediateLoad).Value;
                    float k2 = Math.Max(0f, 1f - (t - fire) / 22f);
                    Vector2 g = new Vector2(Projectile.Center.X, Projectile.Bottom.Y) - Main.screenPosition;
                    Vector2 beamOrigin = new Vector2(0f, streak.Height / 2f);
                    Main.EntitySpriteDraw(streak, g, null, new Color(255, 40, 60, 0) * (0.85f * k2), -MathHelper.PiOver2, beamOrigin, new Vector2(4.2f, 5.5f * k2 + 0.5f), SpriteEffects.None, 0);
                    Main.EntitySpriteDraw(streak, g, null, new Color(255, 230, 235, 0) * (0.9f * k2), -MathHelper.PiOver2, beamOrigin, new Vector2(4.2f, 1.8f * k2 + 0.2f), SpriteEffects.None, 0);
                }
                return false;
            }
            Texture2D ring = ModContent.Request<Texture2D>("ImpalerMod/Content/Projectiles/ImpalerRing", AssetRequestMode.ImmediateLoad).Value;
            float k = t / (float)fire;
            Vector2 pos = new Vector2(Projectile.Center.X, Projectile.Bottom.Y) - Main.screenPosition;
            Main.EntitySpriteDraw(ring, pos, null, new Color(255, 60, 80, 0) * (0.4f + 0.5f * k), 0f, ring.Size() / 2f, 0.6f + 0.9f * k, SpriteEffects.None, 0);
            Main.EntitySpriteDraw(ring, pos, null, Color.White * (0.3f * k), 0f, ring.Size() / 2f, 0.55f + 0.85f * k, SpriteEffects.None, 0);
            return false;
        }
    }

    // Pedang hantu yang jatuh dari langit. ai[1] = tunda sebelum melesat (tick)
    public class ImpalerPhantom : ModProjectile
    {
        private Vector2 launchVel;
        private bool launched;
        public override string Texture => "ImpalerMod/Content/Projectiles/ImpalerLance";

        public override void SetStaticDefaults() {
            ProjectileID.Sets.TrailCacheLength[Type] = 7;
            ProjectileID.Sets.TrailingMode[Type] = 2;
        }

        public override void SetDefaults() {
            Projectile.width = 44;
            Projectile.height = 44;
            Projectile.friendly = false;
            Projectile.hostile = false;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = 4;
            Projectile.timeLeft = 150;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
        }

        public override void AI() {
            if (!launched) {
                if (launchVel == Vector2.Zero)
                    launchVel = Projectile.velocity;
                Projectile.velocity = Vector2.Zero;
                Projectile.localAI[0] += 1f;
                Projectile.rotation = launchVel.ToRotation() + MathHelper.PiOver2;
                if (Main.rand.NextBool(2)) {
                    Dust d = Dust.NewDustPerfect(Projectile.Center + Main.rand.NextVector2Circular(30f, 30f), DustID.RedTorch, Vector2.Zero, 100, default, 1.3f);
                    d.noGravity = true;
                }
                if (Projectile.localAI[0] >= Projectile.ai[1] + 10f) {
                    launched = true;
                    Projectile.friendly = true;
                    Projectile.velocity = launchVel;
                    SoundEngine.PlaySound(new SoundStyle("ImpalerMod/Content/Sounds/Stab") { Volume = 0.35f, PitchVariance = 0.2f }, Projectile.Center);
                    if (Projectile.owner == Main.myPlayer)
                        Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero, ModContent.ProjectileType<ImpalerRing>(), 0, 0f, Projectile.owner, 0.7f);
                }
                return;
            }
            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
            Lighting.AddLight(Projectile.Center, 1f, 0.2f, 0.3f);
            Dust t = Dust.NewDustDirect(Projectile.Center - new Vector2(8f), 16, 16, DustID.RedTorch, 0f, 0f, 100, default, 1.4f);
            t.noGravity = true;
            t.velocity *= 0.2f;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            ImpalerShake.AddAt(target.Center, 2.5f);
            for (int i = 0; i < 12; i++) {
                Dust d = Dust.NewDustDirect(target.Center - new Vector2(10f), 20, 20, DustID.RedTorch, 0f, 0f, 100, default, 1.7f);
                d.noGravity = true;
                d.velocity = Main.rand.NextVector2Circular(7f, 7f);
            }
            if (Projectile.owner == Main.myPlayer)
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), target.Bottom, Vector2.Zero, ModContent.ProjectileType<ImpalerBurst>(), 0, 0f, Projectile.owner, 0.9f);
        }

        public override bool PreDraw(ref Color lightColor) {
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            Vector2 origin = new Vector2(tex.Width / 2f, tex.Height * 0.12f);
            Vector2 pos = Projectile.Center - Main.screenPosition;
            float a = launched ? 1f : Math.Min(1f, Projectile.localAI[0] / 10f);
            if (launched) {
                for (int i = Projectile.oldPos.Length - 1; i >= 1; i--) {
                    if (Projectile.oldPos[i] == Vector2.Zero)
                        continue;
                    float f = 1f - i / (float)Projectile.oldPos.Length;
                    Vector2 tp = Projectile.oldPos[i] + Projectile.Size / 2f - Main.screenPosition;
                    Main.EntitySpriteDraw(tex, tp, null, new Color(255, 50, 70, 0) * (0.45f * f), Projectile.oldRot[i], origin, 1.65f * (0.85f + 0.15f * f), SpriteEffects.None, 0);
                }
            }
            Main.EntitySpriteDraw(tex, pos, null, new Color(255, 40, 60, 0) * (0.5f * a), Projectile.rotation, origin, 1.85f, SpriteEffects.None, 0);
            Main.EntitySpriteDraw(tex, pos, null, Color.White * a, Projectile.rotation, origin, 1.65f, SpriteEffects.None, 0);
            return false;
        }
    }

    // Tebasan besar saat Crimson Dash. ai[0] = arah (radian)
    public class ImpalerDashSlash : ModProjectile
    {
        public override string Texture => "ImpalerMod/Content/Projectiles/ImpalerSlash";

        public override void SetDefaults() {
            Projectile.width = 240;
            Projectile.height = 240;
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.DamageType = DamageClass.Melee;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 18;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 7;
        }

        public override void AI() {
            Player o = Main.player[Projectile.owner];
            Vector2 dir = Projectile.ai[0].ToRotationVector2();
            Projectile.Center = o.Center + dir * 80f;
            Projectile.rotation = dir.ToRotation();
            Lighting.AddLight(Projectile.Center, 1f, 0.2f, 0.25f);
            for (int i = 0; i < 2; i++) {
                Dust d = Dust.NewDustDirect(Projectile.Center - new Vector2(60f), 120, 120, DustID.RedTorch, 0f, 0f, 100, default, 1.8f);
                d.noGravity = true;
                d.velocity = -dir * 5f + Main.rand.NextVector2Circular(2f, 2f);
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) {
            SoundEngine.PlaySound(new SoundStyle("ImpalerMod/Content/Sounds/Impact") { Volume = 0.8f, PitchVariance = 0.15f }, target.Center);
            ImpalerShake.AddAt(target.Center, 2.5f);
            if (Projectile.owner == Main.myPlayer) {
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), target.Bottom, Vector2.Zero, ModContent.ProjectileType<ImpalerBurst>(), 0, 0f, Projectile.owner, 1.0f);
                Projectile.NewProjectile(Projectile.GetSource_FromThis(), target.Center, Vector2.Zero, ModContent.ProjectileType<ImpalerShards>(), 0, 0f, Projectile.owner, 0.9f);
            }
        }

        public override bool PreDraw(ref Color lightColor) {
            Texture2D tex = TextureAssets.Projectile[Type].Value;
            Texture2D fx = ModContent.Request<Texture2D>("ImpalerMod/Content/Items/ImpalerFx", AssetRequestMode.ImmediateLoad).Value;
            Rectangle dashRect = new Rectangle(402, 0, 240, 86);
            float fade = Math.Min(1f, Projectile.timeLeft / 8f);
            Vector2 pos = Projectile.Center - Main.screenPosition;
            Main.EntitySpriteDraw(fx, pos - Projectile.rotation.ToRotationVector2() * 40f, dashRect, new Color(255, 60, 80, 0) * fade, Projectile.rotation,
                new Vector2(dashRect.Width * 0.82f, dashRect.Height / 2f), 2.2f, SpriteEffects.None, 0);
            Vector2 origin = tex.Size() / 2f;
            Main.EntitySpriteDraw(tex, pos, null, new Color(255, 40, 60, 0) * fade, Projectile.rotation, origin, 3.4f, SpriteEffects.None, 0);
            Main.EntitySpriteDraw(tex, pos, null, Color.White * fade, Projectile.rotation, origin, 3.0f, SpriteEffects.None, 0);
            return false;
        }
    }
}
