using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;
using ImpalerMod.Players;

namespace ImpalerMod.Menu
{
    public class ImpalerMenuSystem : ModSystem
    {
        internal UserInterface ui;
        internal ImpalerMenuState state;

        public override void Load() {
            if (Main.dedServ)
                return;
            ui = new UserInterface();
            state = new ImpalerMenuState();
        }

        public override void Unload() {
            ui = null;
            state = null;
        }

        public void Toggle() {
            if (ui == null)
                return;
            if (ui.CurrentState == null)
                ui.SetState(state);
            else
                ui.SetState(null);
        }

        public override void UpdateUI(GameTime gameTime) {
            if (ui?.CurrentState != null)
                ui.Update(gameTime);
        }

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers) {
            int idx = layers.FindIndex(l => l.Name.Equals("Vanilla: Mouse Text"));
            if (idx == -1)
                return;
            layers.Insert(idx, new LegacyGameInterfaceLayer("ImpalerMod: Menu", delegate {
                if (ui?.CurrentState != null)
                    ui.Draw(Main.spriteBatch, new GameTime());
                return true;
            }, InterfaceScaleType.UI));
        }
    }

    // Panel yang memblokir klik ke game saat kursor/jari di atasnya
    internal class MenuPanel : UIPanel
    {
        public override void Update(GameTime gameTime) {
            base.Update(gameTime);
            if (ContainsPoint(Main.MouseScreen))
                Main.LocalPlayer.mouseInterface = true;
        }
    }

    // Kotak item di daftar item giver
    internal class ItemCell : UIElement
    {
        public readonly int ItemType;

        public ItemCell(int type, Action<int> onPick) {
            ItemType = type;
            Width.Set(46f, 0f);
            Height.Set(46f, 0f);
            OnLeftClick += (evt, el) => onPick(type);
        }

        protected override void DrawSelf(SpriteBatch sb) {
            CalculatedStyle dims = GetDimensions();
            Rectangle rect = dims.ToRectangle();
            sb.Draw(TextureAssets.MagicPixel.Value, rect, new Color(20, 6, 10) * 0.85f);
            if (IsMouseHovering) {
                sb.Draw(TextureAssets.MagicPixel.Value, rect, new Color(255, 60, 80) * 0.35f);
                Main.hoverItemName = Lang.GetItemNameValue(ItemType);
            }
            Main.instance.LoadItem(ItemType);
            Texture2D tex = TextureAssets.Item[ItemType].Value;
            DrawAnimation anim = Main.itemAnimations[ItemType];
            Rectangle frame = anim != null ? anim.GetFrame(tex) : tex.Frame();
            float scale = Math.Min(1f, 36f / Math.Max(frame.Width, frame.Height));
            sb.Draw(tex, dims.Center(), frame, Color.White, 0f, frame.Size() / 2f, scale, SpriteEffects.None, 0f);
        }
    }

    internal class StatDef
    {
        public string Name;
        public Func<ImpalerPlayer, int> Get;
        public Action<ImpalerPlayer, int> Set;
        public int Step;
        public int Max;
    }

    internal class ImpalerMenuState : UIState
    {
        private static readonly Color Dark = new Color(70, 12, 24);
        private static readonly Color Sel = new Color(215, 40, 65);
        private static readonly int[] BossIds = { 50, 4, 13, 266, 222, 35, 668, 113, 657, 125, 134, 127, 262, 245, 370, 636, 439, 398 };

        private MenuPanel root;
        private readonly UIElement[] tabs = new UIElement[4];
        private readonly List<UITextPanel<string>> tabButtons = new List<UITextPanel<string>>();
        private int currentTab = -1;

        // --- tab item ---
        private static List<int> allItems;
        private UIList itemGrid;
        private UIText itemPageText;
        private int itemCat, itemPage, itemAmount = 1;
        private char itemLetter = '*';
        private readonly List<UITextPanel<string>> catBtns = new List<UITextPanel<string>>();
        private readonly List<UITextPanel<string>> letterBtns = new List<UITextPanel<string>>();
        private readonly List<UITextPanel<string>> amountBtns = new List<UITextPanel<string>>();
        private const int ItemPageSize = 80;
        private const int ItemCols = 8;

        // --- tab mob ---
        private static List<int> allNpcs;
        private UIList mobGrid;
        private UIText mobPageText;
        private int mobCat, mobPage, mobAmount = 1;
        private char mobLetter = '*';
        private readonly List<UITextPanel<string>> mobCatBtns = new List<UITextPanel<string>>();
        private readonly List<UITextPanel<string>> mobLetterBtns = new List<UITextPanel<string>>();
        private readonly List<UITextPanel<string>> mobAmountBtns = new List<UITextPanel<string>>();
        private const int MobPageSize = 60;
        private const int MobCols = 3;

        // --- tab player ---
        private int statMult = 1;
        private readonly List<Action> refreshers = new List<Action>();

        private static ImpalerPlayer MP() => Main.LocalPlayer.GetModPlayer<ImpalerPlayer>();

        // ================= helper UI =================
        private static UITextPanel<string> Btn(string text, Action click, float scale = 0.7f) {
            var b = new UITextPanel<string>(text, scale, false);
            b.SetPadding(0f);
            b.PaddingTop = 6f;
            b.TextHAlign = 0.5f;
            b.BackgroundColor = Dark;
            b.BorderColor = new Color(255, 70, 90);
            b.OnLeftClick += (evt, el) => click();
            return b;
        }

        private static void Place(UIElement parent, UIElement el, float leftPct, float topPx, float widthPct, float heightPx) {
            el.Left.Set(0f, leftPct);
            el.Top.Set(topPx, 0f);
            el.Width.Set(0f, widthPct);
            el.Height.Set(heightPx, 0f);
            parent.Append(el);
        }

        private static void Mark(List<UITextPanel<string>> list, int index) {
            for (int i = 0; i < list.Count; i++)
                list[i].BackgroundColor = i == index ? Sel : Dark;
        }

        private static UIElement NewTab() {
            var c = new UIElement();
            c.Width.Set(0f, 1f);
            c.Height.Set(-44f, 1f);
            c.Top.Set(44f, 0f);
            return c;
        }

        private static void Say(string text) => Main.NewText(text, new Color(255, 130, 140));

        // ================= struktur utama =================
        public override void OnInitialize() {
            root = new MenuPanel();
            root.Width.Set(0f, 0.94f);
            root.Height.Set(0f, 0.82f);
            root.HAlign = 0.5f;
            root.VAlign = 0.5f;
            root.BackgroundColor = new Color(28, 6, 12) * 0.96f;
            root.BorderColor = new Color(255, 60, 80);
            Append(root);

            string[] names = { "Items", "Mobs/Boss", "Player", "World" };
            for (int i = 0; i < 4; i++) {
                int idx = i;
                var b = Btn(names[i], () => ShowTab(idx), 0.75f);
                tabButtons.Add(b);
                Place(root, b, i * 0.21f, 0f, 0.2f, 34f);
            }
            Place(root, Btn("X", () => ModContent.GetInstance<ImpalerMenuSystem>().Toggle(), 0.8f), 0.86f, 0f, 0.14f, 34f);

            tabs[0] = BuildItemsTab();
            tabs[1] = BuildMobsTab();
            tabs[2] = BuildPlayerTab();
            tabs[3] = BuildWorldTab();
            ShowTab(0);
        }

        private void ShowTab(int i) {
            if (currentTab >= 0)
                root.RemoveChild(tabs[currentTab]);
            currentTab = i;
            root.Append(tabs[i]);
            Mark(tabButtons, i);
            if (i == 0) RefreshItems();
            else if (i == 1) RefreshMobs();
            else if (i == 2) RefreshStats();
            Recalculate();
        }

        // ================= TAB ITEM GIVER =================
        private UIElement BuildItemsTab() {
            UIElement c = NewTab();

            string[] cats = { "All", "Weapon", "Armor", "Acc.", "Tool", "Ammo", "Mod" };
            for (int i = 0; i < cats.Length; i++) {
                int idx = i;
                var b = Btn(cats[i], () => { itemCat = idx; itemPage = 0; Mark(catBtns, idx); RefreshItems(); }, 0.65f);
                catBtns.Add(b);
                Place(c, b, i / 7f, 0f, 1f / 7f - 0.006f, 30f);
            }
            Mark(catBtns, 0);

            string letters = "*ABCDEFGHIJKLMNOPQRSTUVWXYZ#";
            for (int i = 0; i < letters.Length; i++) {
                int idx = i; char ch = letters[i];
                var b = Btn(ch.ToString(), () => { itemLetter = ch; itemPage = 0; Mark(letterBtns, idx); RefreshItems(); }, 0.65f);
                letterBtns.Add(b);
                Place(c, b, (i % 14) / 14f, 34f + (i / 14) * 30f, 1f / 14f - 0.004f, 28f);
            }
            Mark(letterBtns, 0);

            int[] amts = { 1, 10, 100, 999 };
            for (int i = 0; i < 4; i++) {
                int idx = i;
                var b = Btn("x" + amts[i], () => { itemAmount = amts[idx]; Mark(amountBtns, idx); }, 0.65f);
                amountBtns.Add(b);
                Place(c, b, i * 0.125f, 98f, 0.12f, 28f);
            }
            Mark(amountBtns, 0);

            Place(c, Btn("<", () => { itemPage--; RefreshItems(); }, 0.8f), 0.56f, 98f, 0.12f, 28f);
            itemPageText = new UIText("1/1", 0.8f);
            itemPageText.Left.Set(0f, 0.71f);
            itemPageText.Top.Set(104f, 0f);
            c.Append(itemPageText);
            Place(c, Btn(">", () => { itemPage++; RefreshItems(); }, 0.8f), 0.86f, 98f, 0.12f, 28f);

            itemGrid = new UIList();
            itemGrid.ListPadding = 4f;
            itemGrid.ManualSortMethod = items => { };
            itemGrid.Left.Set(0f, 0f);
            itemGrid.Top.Set(132f, 0f);
            itemGrid.Width.Set(-28f, 1f);
            itemGrid.Height.Set(-132f, 1f);
            var sb = new UIScrollbar();
            sb.Left.Set(-22f, 1f);
            sb.Top.Set(136f, 0f);
            sb.Height.Set(-142f, 1f);
            sb.SetView(100f, 1000f);
            itemGrid.SetScrollbar(sb);
            c.Append(itemGrid);
            c.Append(sb);
            return c;
        }

        private static void BuildItemList() {
            var list = new List<int>();
            for (int t = 1; t < ItemLoader.ItemCount; t++) {
                if (!ContentSamples.ItemsByType.TryGetValue(t, out Item it))
                    continue;
                string n = it.Name;
                if (string.IsNullOrWhiteSpace(n) || n.StartsWith("Unloaded"))
                    continue;
                list.Add(t);
            }
            allItems = list.OrderBy(t => ContentSamples.ItemsByType[t].Name).ToList();
        }

        private bool ItemMatches(int t) {
            Item it = ContentSamples.ItemsByType[t];
            char c = it.Name.Length > 0 ? char.ToUpperInvariant(it.Name[0]) : '#';
            if (itemLetter != '*') {
                if (itemLetter == '#') {
                    if (char.IsLetter(c)) return false;
                }
                else if (c != itemLetter) return false;
            }
            switch (itemCat) {
                case 1: return it.damage > 0 && it.ammo == 0 && it.pick == 0 && it.axe == 0 && it.hammer == 0 && !it.accessory;
                case 2: return it.headSlot >= 0 || it.bodySlot >= 0 || it.legSlot >= 0;
                case 3: return it.accessory;
                case 4: return it.pick > 0 || it.axe > 0 || it.hammer > 0 || it.fishingPole > 0;
                case 5: return it.ammo > 0;
                case 6: return it.ModItem != null;
                default: return true;
            }
        }

        private void RefreshItems() {
            if (allItems == null)
                BuildItemList();
            List<int> list = allItems.Where(ItemMatches).ToList();
            int pages = Math.Max(1, (list.Count + ItemPageSize - 1) / ItemPageSize);
            itemPage = Math.Clamp(itemPage, 0, pages - 1);
            itemGrid.Clear();
            UIElement row = null;
            int n = 0;
            foreach (int t in list.Skip(itemPage * ItemPageSize).Take(ItemPageSize)) {
                if (n % ItemCols == 0) {
                    row = new UIElement();
                    row.Width.Set(0f, 1f);
                    row.Height.Set(50f, 0f);
                    itemGrid.Add(row);
                }
                var cell = new ItemCell(t, GiveItem);
                cell.Left.Set(0f, (n % ItemCols) / (float)ItemCols);
                cell.Width.Set(-4f, 1f / ItemCols);
                cell.Height.Set(46f, 0f);
                row.Append(cell);
                n++;
            }
            itemPageText.SetText((itemPage + 1) + "/" + pages);
        }

        private void GiveItem(int type) {
            Player p = Main.LocalPlayer;
            p.QuickSpawnItem(p.GetSource_GiftOrReward(), type, itemAmount);
        }

        // ================= TAB MOB / BOSS =================
        private UIElement BuildMobsTab() {
            UIElement c = NewTab();

            string[] cats = { "Boss", "Hostile", "Town", "All" };
            for (int i = 0; i < cats.Length; i++) {
                int idx = i;
                var b = Btn(cats[i], () => { mobCat = idx; mobPage = 0; Mark(mobCatBtns, idx); RefreshMobs(); }, 0.65f);
                mobCatBtns.Add(b);
                Place(c, b, i * 0.25f, 0f, 0.24f, 30f);
            }
            Mark(mobCatBtns, 0);

            string letters = "*ABCDEFGHIJKLMNOPQRSTUVWXYZ#";
            for (int i = 0; i < letters.Length; i++) {
                int idx = i; char ch = letters[i];
                var b = Btn(ch.ToString(), () => { mobLetter = ch; mobPage = 0; Mark(mobLetterBtns, idx); RefreshMobs(); }, 0.65f);
                mobLetterBtns.Add(b);
                Place(c, b, (i % 14) / 14f, 34f + (i / 14) * 30f, 1f / 14f - 0.004f, 28f);
            }
            Mark(mobLetterBtns, 0);

            int[] amts = { 1, 5, 10, 25 };
            for (int i = 0; i < 4; i++) {
                int idx = i;
                var b = Btn("x" + amts[i], () => { mobAmount = amts[idx]; Mark(mobAmountBtns, idx); }, 0.65f);
                mobAmountBtns.Add(b);
                Place(c, b, i * 0.125f, 98f, 0.12f, 28f);
            }
            Mark(mobAmountBtns, 0);

            Place(c, Btn("<", () => { mobPage--; RefreshMobs(); }, 0.8f), 0.56f, 98f, 0.12f, 28f);
            mobPageText = new UIText("1/1", 0.8f);
            mobPageText.Left.Set(0f, 0.71f);
            mobPageText.Top.Set(104f, 0f);
            c.Append(mobPageText);
            Place(c, Btn(">", () => { mobPage++; RefreshMobs(); }, 0.8f), 0.86f, 98f, 0.12f, 28f);

            mobGrid = new UIList();
            mobGrid.ListPadding = 4f;
            mobGrid.ManualSortMethod = items => { };
            mobGrid.Top.Set(132f, 0f);
            mobGrid.Width.Set(-28f, 1f);
            mobGrid.Height.Set(-132f, 1f);
            var sb = new UIScrollbar();
            sb.Left.Set(-22f, 1f);
            sb.Top.Set(136f, 0f);
            sb.Height.Set(-142f, 1f);
            sb.SetView(100f, 1000f);
            mobGrid.SetScrollbar(sb);
            c.Append(mobGrid);
            c.Append(sb);
            return c;
        }

        private static void BuildNpcList() {
            var list = new List<int>();
            for (int t = 1; t < NPCLoader.NPCCount; t++) {
                if (!ContentSamples.NpcsByNetId.TryGetValue(t, out NPC n))
                    continue;
                if (NPCID.Sets.ProjectileNPC[t])
                    continue;
                string name = Lang.GetNPCNameValue(t);
                if (string.IsNullOrWhiteSpace(name))
                    continue;
                list.Add(t);
            }
            allNpcs = list.OrderBy(t => Lang.GetNPCNameValue(t)).ToList();
        }

        private static bool IsBoss(int t) => ContentSamples.NpcsByNetId[t].boss || Array.IndexOf(BossIds, t) >= 0;

        private bool NpcMatches(int t) {
            NPC n = ContentSamples.NpcsByNetId[t];
            string name = Lang.GetNPCNameValue(t);
            char c = name.Length > 0 ? char.ToUpperInvariant(name[0]) : '#';
            if (mobLetter != '*') {
                if (mobLetter == '#') {
                    if (char.IsLetter(c)) return false;
                }
                else if (c != mobLetter) return false;
            }
            switch (mobCat) {
                case 0: return IsBoss(t);
                case 1: return !n.friendly && !n.townNPC && !IsBoss(t);
                case 2: return n.townNPC;
                default: return true;
            }
        }

        private void RefreshMobs() {
            if (allNpcs == null)
                BuildNpcList();
            List<int> list = allNpcs.Where(NpcMatches).ToList();
            int pages = Math.Max(1, (list.Count + MobPageSize - 1) / MobPageSize);
            mobPage = Math.Clamp(mobPage, 0, pages - 1);
            mobGrid.Clear();
            UIElement mrow = null;
            int m = 0;
            foreach (int t in list.Skip(mobPage * MobPageSize).Take(MobPageSize)) {
                if (m % MobCols == 0) {
                    mrow = new UIElement();
                    mrow.Width.Set(0f, 1f);
                    mrow.Height.Set(34f, 0f);
                    mobGrid.Add(mrow);
                }
                int type = t;
                var b = Btn(Lang.GetNPCNameValue(t), () => SpawnMob(type), 0.6f);
                b.Left.Set(0f, (m % MobCols) / (float)MobCols);
                b.Width.Set(-4f, 1f / MobCols);
                b.Height.Set(30f, 0f);
                mrow.Append(b);
                m++;
            }
            mobPageText.SetText((mobPage + 1) + "/" + pages);
        }

        private void SpawnMob(int type) {
            Player p = Main.LocalPlayer;
            if (type == 113) { // Wall of Flesh
                if (p.Center.Y / 16f < Main.UnderworldLayer) {
                    Say("Wall of Flesh can only be summoned in the Underworld.");
                    return;
                }
                if (Main.netMode == NetmodeID.SinglePlayer)
                    NPC.SpawnWOF(p.Center);
                else
                    Say("Wall of Flesh: singleplayer only.");
                return;
            }

            bool boss = IsBoss(type);
            int count = boss ? 1 : mobAmount;
            for (int i = 0; i < count; i++) {
                if (Main.netMode == NetmodeID.MultiplayerClient) {
                    NetMessage.SendData(MessageID.SpawnBossUseLicenseStartEvent, -1, -1, null, p.whoAmI, type);
                }
                else if (boss) {
                    NPC.SpawnOnPlayer(p.whoAmI, type);
                }
                else {
                    NPC.NewNPC(p.GetSource_Misc("ImpalerMenu"), (int)p.Center.X + Main.rand.Next(-300, 301), (int)p.Center.Y - Main.rand.Next(0, 200), type);
                }
            }
            if (type == 125 && Main.netMode != NetmodeID.MultiplayerClient) // The Twins: spawn Spazmatism juga
                NPC.SpawnOnPlayer(p.whoAmI, 126);
        }

        // ================= TAB PLAYER =================
        private UIElement BuildPlayerTab() {
            UIElement c = NewTab();

            var stepBtns = new List<UITextPanel<string>>();
            int[] mults = { 1, 10, 100 };
            for (int i = 0; i < 3; i++) {
                int idx = i;
                var b = Btn("x" + mults[i], () => { statMult = mults[idx]; Mark(stepBtns, idx); }, 0.65f);
                stepBtns.Add(b);
                Place(c, b, i * 0.15f, 0f, 0.14f, 30f);
            }
            Mark(stepBtns, 0);
            Place(c, Btn("Reset Stats", () => {
                ImpalerPlayer mp = MP();
                mp.lifeBonus = mp.manaBonus = mp.damageBonus = mp.critBonus = 0;
                mp.reductionBonus = mp.speedBonus = mp.minionBonus = mp.miningBonus = 0;
                RefreshStats();
            }, 0.65f), 0.5f, 0f, 0.25f, 30f);

            var defs = new List<StatDef> {
                new StatDef { Name = "Max Life +", Get = p => p.lifeBonus, Set = (p, v) => p.lifeBonus = v, Step = 50, Max = 100000 },
                new StatDef { Name = "Max Mana +", Get = p => p.manaBonus, Set = (p, v) => p.manaBonus = v, Step = 20, Max = 10000 },
                new StatDef { Name = "Damage %", Get = p => p.damageBonus, Set = (p, v) => p.damageBonus = v, Step = 10, Max = 100000 },
                new StatDef { Name = "Crit Chance %", Get = p => p.critBonus, Set = (p, v) => p.critBonus = v, Step = 5, Max = 1000 },
                new StatDef { Name = "Damage Reduction %", Get = p => p.reductionBonus, Set = (p, v) => p.reductionBonus = v, Step = 5, Max = 90 },
                new StatDef { Name = "Move Speed %", Get = p => p.speedBonus, Set = (p, v) => p.speedBonus = v, Step = 10, Max = 1000 },
                new StatDef { Name = "Minion Slots +", Get = p => p.minionBonus, Set = (p, v) => p.minionBonus = v, Step = 1, Max = 1000 },
                new StatDef { Name = "Mining Speed %", Get = p => p.miningBonus, Set = (p, v) => p.miningBonus = v, Step = 25, Max = 5000 },
            };

            float top = 36f;
            foreach (StatDef def in defs) {
                StatDef d = def;
                var label = new UIText(d.Name, 0.8f);
                label.Left.Set(0f, 0f);
                label.Top.Set(top + 6f, 0f);
                c.Append(label);

                var val = new UIText("0", 0.8f);
                val.Left.Set(0f, 0.64f);
                val.Top.Set(top + 6f, 0f);
                c.Append(val);
                refreshers.Add(() => val.SetText(d.Get(MP()).ToString()));

                Place(c, Btn("-", () => { ImpalerPlayer mp = MP(); d.Set(mp, Math.Max(0, d.Get(mp) - d.Step * statMult)); RefreshStats(); }, 0.8f), 0.48f, top, 0.1f, 30f);
                Place(c, Btn("+", () => { ImpalerPlayer mp = MP(); d.Set(mp, Math.Min(d.Max, d.Get(mp) + d.Step * statMult)); RefreshStats(); }, 0.8f), 0.82f, top, 0.1f, 30f);
                top += 34f;
            }

            top += 6f;
            // toggle dan aksi (2 kolom)
            UITextPanel<string> god = null, mana = null, ammo = null;
            god = Btn("", () => { MP().godMode = !MP().godMode; RefreshStats(); }, 0.65f);
            mana = Btn("", () => { MP().infMana = !MP().infMana; RefreshStats(); }, 0.65f);
            ammo = Btn("", () => { MP().infAmmo = !MP().infAmmo; RefreshStats(); }, 0.65f);
            refreshers.Add(() => {
                ImpalerPlayer mp = MP();
                god.SetText("God Mode: " + (mp.godMode ? "ON" : "OFF"));
                mana.SetText("Infinite Mana: " + (mp.infMana ? "ON" : "OFF"));
                ammo.SetText("Infinite Ammo: " + (mp.infAmmo ? "ON" : "OFF"));
            });
            Place(c, god, 0f, top, 0.49f, 30f);
            Place(c, mana, 0.51f, top, 0.49f, 30f);
            top += 34f;
            Place(c, ammo, 0f, top, 0.49f, 30f);
            Place(c, Btn("Full Heal", () => Main.LocalPlayer.statLife = Main.LocalPlayer.statLifeMax2, 0.65f), 0.51f, top, 0.49f, 30f);
            top += 34f;
            Place(c, Btn("Full Mana", () => Main.LocalPlayer.statMana = Main.LocalPlayer.statManaMax2, 0.65f), 0f, top, 0.49f, 30f);
            Place(c, Btn("Clear Debuffs", () => {
                Player p = Main.LocalPlayer;
                for (int i = p.buffType.Length - 1; i >= 0; i--)
                    if (p.buffType[i] > 0 && Main.debuff[p.buffType[i]])
                        p.DelBuff(i);
            }, 0.65f), 0.51f, top, 0.49f, 30f);
            return c;
        }

        private void RefreshStats() {
            foreach (Action a in refreshers)
                a();
        }

        // ================= TAB WORLD =================
        private UIElement BuildWorldTab() {
            UIElement c = NewTab();
            var actions = new List<(string, Action)> {
                ("Time: Day", () => SetTime(true, 0)),
                ("Time: Noon", () => SetTime(true, 27000)),
                ("Time: Dusk", () => SetTime(false, 0)),
                ("Time: Midnight", () => SetTime(false, 16200)),
                ("Start Rain", () => { if (Main.netMode == NetmodeID.SinglePlayer) Main.StartRain(); else Say("Singleplayer only."); }),
                ("Stop Rain", () => { if (Main.netMode == NetmodeID.SinglePlayer) Main.StopRain(); else Say("Singleplayer only."); }),
                ("Kill All Enemies", KillAll),
                ("Clear Dropped Items", ClearItems),
            };
            for (int i = 0; i < actions.Count; i++) {
                (string name, Action act) = actions[i];
                Place(c, Btn(name, act, 0.7f), (i % 2) * 0.51f, (i / 2) * 40f, 0.49f, 34f);
            }
            return c;
        }

        private static void SetTime(bool day, double time) {
            if (Main.netMode != NetmodeID.SinglePlayer) {
                Say("Singleplayer only.");
                return;
            }
            Main.dayTime = day;
            Main.time = time;
        }

        private static void KillAll() {
            for (int i = 0; i < Main.maxNPCs; i++) {
                NPC n = Main.npc[i];
                if (n.active && !n.friendly && !n.townNPC)
                    n.StrikeInstantKill();
            }
        }

        private static void ClearItems() {
            for (int i = 0; i < Main.maxItems; i++) {
                if (!Main.item[i].active)
                    continue;
                Main.item[i].active = false;
                if (Main.netMode == NetmodeID.MultiplayerClient)
                    NetMessage.SendData(MessageID.SyncItem, -1, -1, null, i);
            }
        }
    }
}
