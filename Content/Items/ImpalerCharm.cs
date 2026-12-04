using ImpalerMod.Players;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ImpalerMod.Content.Items
{
    public class ImpalerCharm : ModItem
    {
        public override void SetDefaults() {
            Item.width = 32;
            Item.height = 32;
            Item.accessory = true;
            Item.rare = ItemRarityID.Red;
            Item.value = Item.sellPrice(gold: 10);
        }

        public override void UpdateAccessory(Player player, bool hideVisual) {
            player.GetDamage(DamageClass.Generic) += 0.5f;      // +50% damage
            player.GetCritChance(DamageClass.Generic) += 25f;   // +25% crit chance
            var mp = player.GetModPlayer<ImpalerPlayer>();
            mp.charmEquipped = true;                             // terbang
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
