using ImpalerMod.Players;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ImpalerMod.Content.Items
{
    public class ImpalerCharm : ModItem
    {
        public override void SetDefaults() {
            Item.width = 56;
            Item.height = 38;
            Item.accessory = true;
            Item.rare = ItemRarityID.Red;
            Item.value = Item.sellPrice(gold: 25);
        }

        public override void UpdateAccessory(Player player, bool hideVisual) {
            player.GetDamage(DamageClass.Generic) += 1.3f;      // +130% damage
            player.GetCritChance(DamageClass.Generic) += 25f;   // +25% crit chance
            player.moveSpeed += 1f;                              // +100% kecepatan gerak
            player.maxMinions += 35;                             // +35 slot minion
            player.maxTurrets += 10;                             // +10 slot sentry
            player.pickSpeed -= 0.72f;                           // ~+250% kecepatan menambang
            player.GetAttackSpeed(DamageClass.Generic) += 0.5f;  // +50% kecepatan serang
            player.endurance += 0.2f;                            // -20% damage diterima
            player.statLifeMax2 += 200;                          // +200 max HP
            player.statManaMax2 += 100;                          // +100 max mana
            player.lifeRegen += 8;                               // regen HP
            player.noKnockback = true;                           // kebal knockback
            player.lavaImmune = true;                            // kebal lava
            player.fireWalk = true;                              // kebal blok api
            var mp = player.GetModPlayer<ImpalerPlayer>();
            mp.charmEquipped = true;                             // terbang
            mp.wingsVisible = !hideVisual;                       // sayap tampil di punggung
            mp.critDamageBonus += 1.7f;                          // +170% crit damage
        }

        public override void AddRecipes() {
            CreateRecipe()
                .AddIngredient(ItemID.DirtBlock, 1)
                .AddTile(TileID.WorkBenches)
                .Register();
        }
    }
}
