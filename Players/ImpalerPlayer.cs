using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using ImpalerMod.Content.Items;
using ImpalerMod.Content.Projectiles;

namespace ImpalerMod.Players
{
    public class ImpalerPlayer : ModPlayer
    {
        public const float FlySpeed = 13f;

        public bool charmEquipped;
        public bool wingsVisible;
        public float critDamageBonus; // 1.7f = +170% crit damage
        public int slashCounter;      // kombo klik kiri (5 langkah)
        public int rightSkill;        // urutan skill klik kanan (3 skill bergantian)
        private int dashTimer;
        private Vector2 dashDir;

        // Pengaturan dari Impaler Menu (tersimpan bersama karakter)
        public int lifeBonus, manaBonus, damageBonus, critBonus, reductionBonus, speedBonus, minionBonus, miningBonus;
        public bool godMode, infMana, infAmmo;
        // toggle dari tab Player di Impaler Menu
        public bool quickRespawn, extraDamage, superSpeed, superJump, noFall, infMinions, turboMining, fullVision, xray, infJumps;
        public int flyMode;           // 0 = mati, 1 = normal, 2 = cepat (terbang bebas tembus blok)
        public int teleportDelay;      // >0 = menunggu ketukan untuk teleport
        private bool menuGiven;

        private bool Flying => charmEquipped;

        public void StartDash(Vector2 dir) {
            dashDir = dir.SafeNormalize(Vector2.UnitX);
            dashTimer = 12;
        }

        // Crimson Dash: menerjang cepat ke arah kursor, kebal sebentar
        public void TurnOffAll() {
            godMode = infMana = infAmmo = false;
            quickRespawn = extraDamage = superSpeed = superJump = noFall = false;
            infMinions = turboMining = fullVision = xray = infJumps = false;
            flyMode = 0;
        }

        public override void PreUpdateMovement() {
            // lompat tanpa batas di udara
            if (infJumps && Player.controlJump && Player.releaseJump && Player.velocity.Y != 0f && !Player.dead) {
                Player.velocity.Y = -Player.jumpSpeed - Player.jumpSpeedBoost;
                Player.jump = Player.jumpHeight;
                for (int i = 0; i < 6; i++) {
                    Dust d = Dust.NewDustDirect(Player.BottomLeft, Player.width, 4, DustID.Cloud, 0f, 2f, 100, default, 1.2f);
                    d.noGravity = true;
                }
            }

            // Fly: terbang bebas ke segala arah sesuai joystick, menembus blok
            if (flyMode > 0 && dashTimer <= 0 && !Player.dead) {
                float speed = flyMode == 2 ? 26f : 10f;
                float dx = (Player.controlRight ? 1f : 0f) - (Player.controlLeft ? 1f : 0f);
                float dy = (Player.controlDown ? 1f : 0f) - ((Player.controlUp || Player.controlJump) ? 1f : 0f);
                Vector2 dir = new Vector2(dx, dy);
                if (dir != Vector2.Zero)
                    dir.Normalize();
                Vector2 np = Player.position + dir * speed;
                np.X = MathHelper.Clamp(np.X, 16f * 12f, 16f * (Main.maxTilesX - 12) - Player.width);
                np.Y = MathHelper.Clamp(np.Y, 16f * 12f, 16f * (Main.maxTilesY - 12) - Player.height);
                Player.position = np;
                Player.velocity = Vector2.Zero;
                Player.fallStart = (int)(Player.position.Y / 16f);
                Player.noFallDmg = true;
                if (dx != 0f)
                    Player.direction = dx > 0f ? 1 : -1;
                return;
            }

            if (dashTimer <= 0)
                return;
            dashTimer--;
            Player.velocity = dashDir * 34f;
            Player.immune = true;
            if (Player.immuneTime < 6)
                Player.immuneTime = 6;
            Player.armorEffectDrawShadow = true;
            Player.fallStart = (int)(Player.position.Y / 16f);
            if (dashTimer == 0)
                Player.velocity *= 0.3f;
        }

        public override void ResetEffects() {
            charmEquipped = false;
            wingsVisible = false;
            critDamageBonus = 0f;
        }

        public override void SaveData(TagCompound tag) {
            tag["lifeBonus"] = lifeBonus;
            tag["manaBonus"] = manaBonus;
            tag["damageBonus"] = damageBonus;
            tag["critBonus"] = critBonus;
            tag["reductionBonus"] = reductionBonus;
            tag["speedBonus"] = speedBonus;
            tag["minionBonus"] = minionBonus;
            tag["miningBonus"] = miningBonus;
            tag["godMode"] = godMode;
            tag["infMana"] = infMana;
            tag["infAmmo"] = infAmmo;
            tag["quickRespawn"] = quickRespawn;
            tag["extraDamage"] = extraDamage;
            tag["superSpeed"] = superSpeed;
            tag["superJump"] = superJump;
            tag["noFall"] = noFall;
            tag["flyMode"] = flyMode;
            tag["infJumps"] = infJumps;
            tag["infMinions"] = infMinions;
            tag["turboMining"] = turboMining;
            tag["fullVision"] = fullVision;
            tag["xray"] = xray;
        }

        public override void LoadData(TagCompound tag) {
            lifeBonus = tag.GetInt("lifeBonus");
            manaBonus = tag.GetInt("manaBonus");
            damageBonus = tag.GetInt("damageBonus");
            critBonus = tag.GetInt("critBonus");
            reductionBonus = tag.GetInt("reductionBonus");
            speedBonus = tag.GetInt("speedBonus");
            minionBonus = tag.GetInt("minionBonus");
            miningBonus = tag.GetInt("miningBonus");
            godMode = tag.GetBool("godMode");
            infMana = tag.GetBool("infMana");
            infAmmo = tag.GetBool("infAmmo");
            quickRespawn = tag.GetBool("quickRespawn");
            extraDamage = tag.GetBool("extraDamage");
            superSpeed = tag.GetBool("superSpeed");
            superJump = tag.GetBool("superJump");
            noFall = tag.GetBool("noFall");
            flyMode = tag.GetInt("flyMode");
            infJumps = tag.GetBool("infJumps");
            infMinions = tag.GetBool("infMinions");
            turboMining = tag.GetBool("turboMining");
            fullVision = tag.GetBool("fullVision");
            xray = tag.GetBool("xray");
        }

        // Kecepatan lari/terbang horizontal disamakan dengan kecepatan naik/turun
        public override void PostUpdateRunSpeeds() {
            if (superSpeed) {
                Player.maxRunSpeed = System.Math.Max(Player.maxRunSpeed, 18f);
                Player.accRunSpeed = System.Math.Max(Player.accRunSpeed, 18f);
                Player.runAcceleration = System.Math.Max(Player.runAcceleration, 1.1f);
            }
            if (!Flying)
                return;
            Player.maxRunSpeed = System.Math.Max(Player.maxRunSpeed, FlySpeed);
            Player.accRunSpeed = System.Math.Max(Player.accRunSpeed, FlySpeed);
            Player.runAcceleration = System.Math.Max(Player.runAcceleration, 0.9f);
            Player.runSlowdown = System.Math.Max(Player.runSlowdown, 0.6f);
        }

        public override void PostUpdateEquips() {
            // stat dari Impaler Menu
            Player.statLifeMax2 += lifeBonus;
            Player.statManaMax2 += manaBonus;
            Player.GetDamage(DamageClass.Generic) += damageBonus / 100f;
            Player.GetCritChance(DamageClass.Generic) += critBonus;
            Player.endurance = System.Math.Min(Player.endurance + reductionBonus / 100f, 0.9f);
            Player.moveSpeed += speedBonus / 100f;
            Player.maxMinions += minionBonus;
            if (miningBonus > 0)
                Player.pickSpeed /= 1f + miningBonus / 100f;

            // toggle dari Impaler Menu
            if (extraDamage) Player.GetDamage(DamageClass.Generic) += 1f;
            if (superSpeed) Player.moveSpeed += 1.5f;
            if (superJump) Player.jumpSpeedBoost += 6f;
            if (noFall) Player.noFallDmg = true;
            if (infMinions) { Player.maxMinions += 99; Player.maxTurrets += 99; }
            if (turboMining) Player.pickSpeed /= 8f;
            if (xray) Player.findTreasure = true;
            if (fullVision) {
                Player.nightVision = true;
                Player.detectCreature = true;
                Player.dangerSense = true;
                Lighting.AddLight(Player.Center, 1.2f, 1.2f, 1.2f);
            }

            if (!Flying)
                return;

            if (Player.controlJump) {
                Player.velocity.Y = -FlySpeed;
            }
            else if (Player.controlDown) {
                Player.velocity.Y = FlySpeed;
            }
            else if (Player.velocity.Y != 0f) {
                Player.velocity.Y *= 0.8f; // melayang
                if (System.Math.Abs(Player.velocity.Y) < 0.3f)
                    Player.velocity.Y = 0f;
            }
            Player.fallStart = (int)(Player.position.Y / 16f);
            Player.noFallDmg = true;

            if (!charmEquipped)
                return;

            // jejak partikel saat melayang/terbang
            if (Main.rand.NextBool(3) && (Player.velocity.Length() > 2f || Player.controlJump)) {
                Dust d = Dust.NewDustDirect(Player.position, Player.width, Player.height, DustID.RedTorch, 0f, 0f, 100, default, 1.3f);
                d.noGravity = true;
                d.velocity *= 0.3f;
            }
            Lighting.AddLight(Player.Center, 0.7f, 0.1f, 0.2f);

            // bara api merah naik pelan dari tubuh
            if (Main.rand.NextBool(5)) {
                Dust e = Dust.NewDustPerfect(Player.Center + Main.rand.NextVector2Circular(26f, 32f), DustID.RedTorch, new Vector2(0f, -1.3f), 100, default, 1.2f);
                e.noGravity = true;
            }
        }

        // pantulan: kena serangan memicu gelombang kejut merah
        public override void OnHurt(Player.HurtInfo info) {
            if (!charmEquipped || Player.whoAmI != Main.myPlayer)
                return;
            ImpalerShake.Add(6f);
            SoundEngine.PlaySound(new SoundStyle("ImpalerMod/Content/Sounds/Impact") { Volume = 0.8f, Pitch = -0.2f }, Player.Center);
            Projectile.NewProjectile(Player.GetSource_FromThis(), Player.Center, Vector2.Zero, ModContent.ProjectileType<ImpalerRing>(), 0, 0f, Player.whoAmI, 2.4f);
            Projectile.NewProjectile(Player.GetSource_FromThis(), Player.Bottom, Vector2.Zero, ModContent.ProjectileType<ImpalerBurst>(), 0, 0f, Player.whoAmI, 1.3f);
            for (int i = 0; i < 24; i++) {
                Dust d = Dust.NewDustPerfect(Player.Center, DustID.RedTorch, Main.rand.NextVector2CircularEdge(8f, 8f), 100, default, 1.8f);
                d.noGravity = true;
            }
        }

        public override void PostUpdate() {
            if (godMode) {
                Player.statLife = Player.statLifeMax2;
                Player.immune = true;
                if (Player.immuneTime < 2)
                    Player.immuneTime = 2;
            }
            if (infMana)
                Player.statMana = Player.statManaMax2;
            if (quickRespawn && Player.dead && Player.respawnTimer > 20)
                Player.respawnTimer = 20;

            // Map teleport: setelah menu ditutup, ketukan berikutnya memindahkan pemain
            if (teleportDelay > 0 && Player.whoAmI == Main.myPlayer) {
                teleportDelay--;
                if (teleportDelay == 0) {
                    teleportDelay = 1; // tetap menunggu
                }
                if (Main.mouseLeft && Main.mouseLeftRelease && !Player.mouseInterface && Main.GameUpdateCount > 0) {
                    Player.Teleport(Main.MouseWorld - new Vector2(Player.width / 2f, Player.height / 2f), 1);
                    teleportDelay = 0;
                }
            }

            // suara kepakan sayap saat terbang
            if (charmEquipped && (Player.velocity.Y != 0f || Player.controlJump) && Main.GameUpdateCount % 18 == 0)
                SoundEngine.PlaySound(new SoundStyle("ImpalerMod/Content/Sounds/Slash") { Volume = 0.22f, Pitch = -0.5f, PitchVariance = 0.1f }, Player.Center);

            // efek mendarat setelah turun cepat dengan sayap
            if (charmEquipped && Player.whoAmI == Main.myPlayer && Player.velocity.Y == 0f && Player.oldVelocity.Y > 5f) {
                ImpalerShake.Add(5f);
                SoundEngine.PlaySound(new SoundStyle("ImpalerMod/Content/Sounds/Impact") { Volume = 0.7f, PitchVariance = 0.15f }, Player.Bottom);
                Projectile.NewProjectile(Player.GetSource_FromThis(), Player.Bottom, Vector2.Zero, ModContent.ProjectileType<ImpalerLanding>(), 0, 0f, Player.whoAmI, 1.2f);
            }

            // beri Impaler Menu sekali per sesi kalau belum punya
            if (!menuGiven && Player.whoAmI == Main.myPlayer && Main.GameUpdateCount > 120) {
                menuGiven = true;
                int type = ModContent.ItemType<ImpalerMenu>();
                if (!Player.HasItem(type))
                    Player.QuickSpawnItem(Player.GetSource_GiftOrReward(), type);
            }
        }

        public override bool CanConsumeAmmo(Item weapon, Item ammo) => !infAmmo;

        public override void ModifyHitNPCWithItem(Item item, NPC target, ref NPC.HitModifiers modifiers) {
            if (critDamageBonus > 0f)
                modifiers.CritDamage += critDamageBonus;
        }

        public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers) {
            if (critDamageBonus > 0f)
                modifiers.CritDamage += critDamageBonus;
        }

        // Lifesteal: serangan Impaler Blade menyembuhkan pemain
        private void LifeSteal(int damageDone) {
            int heal = System.Math.Min(damageDone / 150, 30);
            if (heal > 0 && Player.whoAmI == Main.myPlayer)
                Player.Heal(heal);
        }

        public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone) {
            if (item.type == ModContent.ItemType<ImpalerBlade>())
                LifeSteal(damageDone);
        }

        public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone) {
            if (proj.type == ModContent.ProjectileType<ImpalerSlash>() || proj.type == ModContent.ProjectileType<ImpalerLance>())
                LifeSteal(damageDone);
        }
    }
}
