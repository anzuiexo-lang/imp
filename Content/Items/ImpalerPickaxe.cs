using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using ImpalerMod.Players;
using Terraria.ID;
using Terraria.ModLoader;

namespace ImpalerMod.Content.Items
{
    public class ImpalerPickaxe : ModItem
    {
        private const int QuakeRadius = 6; // radius (blok) untuk klik kanan

        public override void SetDefaults() {
            Item.damage = 600;
            Item.DamageType = DamageClass.Melee;
            Item.width = 104;
            Item.height = 96;
            Item.useTime = 4;
            Item.useAnimation = 12;
            Item.useStyle = ItemUseStyleID.Swing;
            Item.knockBack = 5f;
            Item.value = Item.sellPrice(gold: 25);
            Item.rare = ItemRarityID.Red;
            Item.UseSound = SoundID.Item1;
            Item.autoReuse = true;
            Item.useTurn = true;
            Item.pick = 500;     // bisa menggali semua blok
            Item.axe = 40;       // sekaligus kapak
            Item.hammer = 250;   // sekaligus palu
            Item.tileBoost = 25; // jangkauan sangat jauh
        }

        public override bool AltFunctionUse(Player player) => true;

        public override bool CanUseItem(Player player) {
            if (player.altFunctionUse == 2) {
                Item.useTime = 30;
                Item.useAnimation = 30;
                Item.UseSound = SoundID.Item14;
            }
            else {
                Item.useTime = 4;
                Item.useAnimation = 12;
                Item.UseSound = SoundID.Item1;
            }
            return true;
        }

        private static bool IsProtected(Tile tile) {
            int t = tile.TileType;
            if (Main.tileDungeon[t] && !NPC.downedBoss3) return true;
            if ((t == TileID.LihzahrdBrick || t == TileID.LihzahrdAltar) && !NPC.downedGolemBoss) return true;
            return false;
        }

        // Klik kanan: hancurkan semua blok padat dalam lingkaran di sekitar kursor
        public override bool? UseItem(Player player) {
            if (player.altFunctionUse != 2 || Main.myPlayer != player.whoAmI)
                return null;
            if (Vector2.Distance(Main.MouseWorld, player.Center) > 16f * 45f)
                return true;

            Point c = Main.MouseWorld.ToTileCoordinates();
            for (int dx = -QuakeRadius; dx <= QuakeRadius; dx++) {
                for (int dy = -QuakeRadius; dy <= QuakeRadius; dy++) {
                    if (dx * dx + dy * dy > QuakeRadius * QuakeRadius)
                        continue;
                    int i = c.X + dx, j = c.Y + dy;
                    if (!WorldGen.InWorld(i, j, 10))
                        continue;
                    Tile tile = Framing.GetTileSafely(i, j);
                    if (!tile.HasTile || !Main.tileSolid[tile.TileType] || Main.tileFrameImportant[tile.TileType])
                        continue;
                    if (IsProtected(tile) || !WorldGen.CanKillTile(i, j))
                        continue;

                    WorldGen.KillTile(i, j, false, false, false);
                    if (Main.netMode == NetmodeID.MultiplayerClient)
                        NetMessage.SendData(MessageID.TileManipulation, -1, -1, null, 0, i, j);
                }
            }

            SoundEngine.PlaySound(new SoundStyle("ImpalerMod/Content/Sounds/Quake") { Volume = 0.9f, PitchVariance = 0.1f }, Main.MouseWorld);
            ImpalerShake.AddAt(Main.MouseWorld, 8f);
            int ring = ModContent.ProjectileType<Projectiles.ImpalerRing>();
            int burst = ModContent.ProjectileType<Projectiles.ImpalerBurst>();
            Projectile.NewProjectile(player.GetSource_ItemUse(Item), Main.MouseWorld, Vector2.Zero, ring, 0, 0f, player.whoAmI, 2.4f);
            Projectile.NewProjectile(player.GetSource_ItemUse(Item), Main.MouseWorld, Vector2.Zero, burst, 0, 0f, player.whoAmI, 1.8f);
            for (int k = 0; k < 40; k++) {
                Dust d = Dust.NewDustPerfect(Main.MouseWorld, DustID.RedTorch, Main.rand.NextVector2Circular(12f, 12f), 100, default, 2f);
                d.noGravity = true;
            }
            return true;
        }

        public override void MeleeEffects(Player player, Rectangle hitbox) {
            if (Main.rand.NextBool(3)) {
                Dust d = Dust.NewDustDirect(new Vector2(hitbox.X, hitbox.Y), hitbox.Width, hitbox.Height, DustID.RedTorch, 0f, 0f, 100, default, 1.4f);
                d.noGravity = true;
            }
        }

        public override void AddRecipes() {
            CreateRecipe()
                .AddIngredient(ItemID.DirtBlock, 1)
                .AddTile(TileID.WorkBenches)
                .Register();
        }
    }
}
