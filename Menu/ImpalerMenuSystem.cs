using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.GameContent.UI;
using Terraria.GameContent.UI.Elements;
using Terraria.GameInput;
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
            ImpalerMenuState.ResetCaches();
        }

        public void Toggle() {
            if (ui == null)
                return;
            if (ui.CurrentState == null) {
                ui.SetState(state);
                SoundEngine.PlaySound(SoundID.MenuOpen);
            }
            else {
                ui.SetState(null);
                SoundEngine.PlaySound(SoundID.MenuClose);
            }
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

    // ================= info bar & ikon =================
    internal static class MenuInfo
    {
        public static string Title = "", Desc = "", Count = "";

        public static void Set(string title, string desc) {
            Title = title ?? "";
            Desc = desc ?? "";
        }

        public static void ClearHover() {
            Title = "";
            Desc = "";
        }
    }

    internal static class Icons
    {
        public static Action<SpriteBatch, Rectangle> Item(int type) => (sb, r) => {
            Main.instance.LoadItem(type);
            Texture2D tex = TextureAssets.Item[type].Value;
            DrawAnimation anim = Main.itemAnimations[type];
            Rectangle frame = anim != null ? anim.GetFrame(tex) : tex.Frame();
            Fit(sb, tex, frame, r, 2.0f);
        };

        public static Action<SpriteBatch, Rectangle> Npc(int type) => (sb, r) => {
            Main.instance.LoadNPC(type);
            Texture2D tex = TextureAssets.Npc[type].Value;
            int frames = Math.Max(1, Main.npcFrameCount[type]);
            Rectangle frame = new Rectangle(0, 0, tex.Width, tex.Height / frames);
            Fit(sb, tex, frame, r, 1.8f);
        };

        public static Action<SpriteBatch, Rectangle> Buff(int type) => (sb, r) => {
            Texture2D tex = TextureAssets.Buff[type].Value;
            Fit(sb, tex, tex.Bounds, r, 1.8f);
        };

        private static void Fit(SpriteBatch sb, Texture2D tex, Rectangle frame, Rectangle area, float maxScale) {
            if (frame.Width <= 0 || frame.Height <= 0)
                return;
            float s = Math.Min(maxScale, Math.Min(area.Width / (float)frame.Width, area.Height / (float)frame.Height));
            sb.Draw(tex, area.Center.ToVector2(), frame, Color.White, 0f, frame.Size() / 2f, s, SpriteEffects.None, 0f);
        }
    }

    internal static class Ui
    {
        public static readonly Color PanelFill = new Color(58, 76, 146);
        public static readonly Color PanelBorder = new Color(12, 14, 40);
        public static readonly Color SlotFill = new Color(36, 46, 108);
        public static readonly Color SlotHover = new Color(58, 72, 156);
        public static readonly Color SlotBorder = new Color(16, 20, 58);

        public static void Box(SpriteBatch sb, Rectangle r, Color fill, Color border) {
            Texture2D px = TextureAssets.MagicPixel.Value;
            sb.Draw(px, r, border);
            sb.Draw(px, new Rectangle(r.X + 2, r.Y + 2, Math.Max(1, r.Width - 4), Math.Max(1, r.Height - 4)), fill);
            sb.Draw(px, new Rectangle(r.X + 2, r.Y + 2, Math.Max(1, r.Width - 4), 1), Color.White * 0.16f);
        }

        public static void At(UIElement parent, UIElement el, float lpx, float lpc, float top, float wpx, float wpc, float h) {
            el.Left.Set(lpx, lpc);
            el.Top.Set(top, 0f);
            el.Width.Set(wpx, wpc);
            el.Height.Set(h, 0f);
            parent.Append(el);
        }

        public static void Say(string text) => Main.NewText(text, new Color(255, 200, 120));
    }

    // Tombol/slot serbaguna: ikon, label, gaya (emas/hijau/menyala), info saat hover
    internal class IconButton : UIElement
    {
        public Action<SpriteBatch, Rectangle> DrawIcon;
        public string Label, Title, Desc;
        public Func<string> DescFunc;
        public Func<bool> IsOn;
        public bool Selected, Horizontal;
        public int Style;            // 0 = emas, 1 = hijau, 2 = menyala (toggle)
        public float TextScale = 0.95f;
        public Color? Rim;
        public Func<string> Badge;
        public Color BadgeColor = new Color(130, 255, 150);
        private readonly Action click;

        public IconButton(Action click, Action<SpriteBatch, Rectangle> icon = null, string label = null, string title = null, string desc = null) {
            this.click = click;
            DrawIcon = icon;
            Label = label;
            Title = title;
            Desc = desc;
            OnLeftClick += (evt, el) => {
                if (Main.GameUpdateCount <= VirtualGrid.SuppressUntil)
                    return; // klik yang sebenarnya geseran jari
                SoundEngine.PlaySound(SoundID.MenuTick);
                this.click?.Invoke();
            };
        }

        protected override void DrawSelf(SpriteBatch sb) {
            Rectangle r = GetDimensions().ToRectangle();
            bool on = IsOn != null ? IsOn() : Selected;
            bool hover = IsMouseHovering;

            Color fill = hover ? Ui.SlotHover : Ui.SlotFill;
            Color border = Rim ?? Ui.SlotBorder;
            if (on) {
                if (Style == 1) { fill = new Color(48, 165, 72); border = new Color(14, 64, 26); }
                else if (Style == 2) { fill = new Color(82, 104, 190); border = new Color(250, 236, 150); }
                else { fill = new Color(238, 194, 64); border = new Color(98, 68, 14); }
            }
            Ui.Box(sb, r, fill, border);

            Color textColor = on && Style == 0 ? new Color(60, 36, 8) : Color.White;
            if (Horizontal && DrawIcon != null) {
                int pad = 4;
                Rectangle ir = new Rectangle(r.X + pad, r.Y + pad, r.Height - pad * 2, r.Height - pad * 2);
                DrawIcon(sb, ir);
                if (!string.IsNullOrEmpty(Label)) {
                    Vector2 size = FontAssets.MouseText.Value.MeasureString(Label);
                    float s = TextScale;
                    float room = r.Right - (ir.Right + 10);
                    if (size.X * s > room) s = room / size.X;
                    Utils.DrawBorderString(sb, Label, new Vector2(ir.Right + 6, r.Center.Y + 1), textColor, s, 0f, 0.5f);
                }
            }
            else if (DrawIcon != null && !string.IsNullOrEmpty(Label)) {
                Rectangle ir = new Rectangle(r.X + 6, r.Y + 5, r.Width - 12, (int)(r.Height * 0.56f));
                DrawIcon(sb, ir);
                DrawLabel(sb, r, new Vector2(r.Center.X, r.Bottom - 6), 1f, textColor, 0.85f);
            }
            else if (DrawIcon != null) {
                DrawIcon(sb, new Rectangle(r.X + 5, r.Y + 5, r.Width - 10, r.Height - 10));
            }
            else if (!string.IsNullOrEmpty(Label)) {
                DrawLabel(sb, r, new Vector2(r.Center.X, r.Center.Y + 1), 0.5f, textColor, 1f);
            }

            if (Badge != null) {
                string bt = Badge();
                if (!string.IsNullOrEmpty(bt)) {
                    Vector2 bs = FontAssets.MouseText.Value.MeasureString(bt) * 0.75f;
                    Rectangle br = new Rectangle(r.Right - (int)bs.X - 14, r.Y + 6, (int)bs.X + 10, (int)bs.Y + 2);
                    sb.Draw(TextureAssets.MagicPixel.Value, br, Color.Black * 0.85f);
                    Utils.DrawBorderString(sb, bt, new Vector2(br.X + 5, br.Y + 1), BadgeColor, 0.75f);
                }
            }

            if (hover)
                MenuInfo.Set(Title ?? Label ?? "", DescFunc != null ? DescFunc() : Desc);
        }

        private void DrawLabel(SpriteBatch sb, Rectangle r, Vector2 pos, float anchorY, Color color, float mult) {
            Vector2 size = FontAssets.MouseText.Value.MeasureString(Label);
            float s = TextScale * mult;
            if (size.X * s > r.Width - 8)
                s = (r.Width - 8) / size.X;
            Utils.DrawBorderString(sb, Label, pos, color, s, 0.5f, anchorY);
        }
    }

    // Kolom pencarian "Name or id" dengan input keyboard asli (kalau tersedia) dan caret berkedip
    internal class SearchField : UIElement
    {
        public string Text = "";
        public bool Focused;
        public Action OnChanged;

        public SearchField() {
            OnLeftClick += (evt, el) => {
                Focused = true;
                Main.clrInput();
            };
        }

        public void SetText(string t) {
            Text = t;
            OnChanged?.Invoke();
        }

        public override void Update(GameTime gameTime) {
            base.Update(gameTime);
            if (!Focused)
                return;
            PlayerInput.WritingText = true;
            Main.instance.HandleIME();
            string nt = Main.GetInputText(Text);
            if (nt != Text) {
                Text = nt;
                OnChanged?.Invoke();
            }
            if (Main.mouseLeft && !IsMouseHovering)
                Focused = false;
        }

        protected override void DrawSelf(SpriteBatch sb) {
            Rectangle r = GetDimensions().ToRectangle();
            Ui.Box(sb, r, new Color(28, 36, 92), Focused ? new Color(250, 236, 150) : new Color(10, 12, 36));
            string shown = Text;
            bool placeholder = string.IsNullOrEmpty(Text) && !Focused;
            if (placeholder)
                shown = "Name or id";
            else if (Focused && (Main.GameUpdateCount / 30) % 2 == 0)
                shown += "|";
            Vector2 size = FontAssets.MouseText.Value.MeasureString(shown);
            float s = 1.0f;
            if (size.X * s > r.Width - 16)
                s = (r.Width - 16) / size.X;
            Utils.DrawBorderString(sb, shown, new Vector2(r.X + 10, r.Center.Y + 1), placeholder ? new Color(150, 165, 215) : Color.White, s, 0f, 0.5f);
            if (IsMouseHovering)
                MenuInfo.Set("Search", "Type a name or an ID. Tap ABC for the on-screen keyboard.");
        }
    }

    // Papan ketik di layar (cadangan kalau keyboard HP tidak muncul)
    internal class KeyPad : UIElement
    {
        public KeyPad(SearchField target, Action done) {
            string[] rows = { "1234567890", "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM" };
            for (int i = 0; i < rows.Length; i++) {
                string row = rows[i];
                float off = (10 - row.Length) / 20f;
                for (int k = 0; k < row.Length; k++) {
                    char ch = row[k];
                    var b = new IconButton(() => target.SetText(target.Text + ch), null, ch.ToString());
                    Ui.At(this, b, 0f, off + k * 0.1f, 8f + i * 42f, 0f, 0.098f, 38f);
                }
            }
            float top = 8f + 4 * 42f;
            Ui.At(this, new IconButton(() => target.SetText(target.Text + " "), null, "Space"), 0f, 0.02f, top, 0f, 0.38f, 38f);
            Ui.At(this, new IconButton(() => { if (target.Text.Length > 0) target.SetText(target.Text.Substring(0, target.Text.Length - 1)); }, null, "Del"), 0f, 0.41f, top, 0f, 0.18f, 38f);
            Ui.At(this, new IconButton(() => target.SetText(""), null, "Clear"), 0f, 0.6f, top, 0f, 0.18f, 38f);
            var ok = new IconButton(done, null, "Done") { Style = 1, Selected = true };
            Ui.At(this, ok, 0f, 0.79f, top, 0f, 0.19f, 38f);
        }

        protected override void DrawSelf(SpriteBatch sb) {
            Ui.Box(sb, GetDimensions().ToRectangle(), new Color(46, 60, 130), new Color(10, 12, 36));
        }
    }

    // Grid dengan scroll mulus: hanya baris yang terlihat yang dibuat. Bisa digeser jari atau scrollbar.
    internal class VirtualGrid : UIElement
    {
        public static uint SuppressUntil;
        public readonly UIScrollbar Scrollbar = new UIScrollbar();

        private readonly Func<int, UIElement> makeCell;
        private List<int> ids = new List<int>();
        private int cols = 10;
        private float rowH = 74f;
        private int builtTop = int.MinValue;
        private readonly List<(UIElement el, int row)> shown = new List<(UIElement el, int row)>();
        private bool pressing, dragging;
        private float startY, lastY;

        public VirtualGrid(Func<int, UIElement> makeCell) {
            this.makeCell = makeCell;
            OverflowHidden = true;
        }

        public void SetData(List<int> list, int columns, float rowHeight) {
            ids = list;
            cols = Math.Max(1, columns);
            rowH = rowHeight;
            Scrollbar.ViewPosition = 0f;
            builtTop = int.MinValue;
            Rebuild(0);
        }

        private void Rebuild(int top) {
            RemoveAllChildren();
            shown.Clear();
            float viewH = Math.Max(rowH, GetInnerDimensions().Height);
            int rows = (int)(viewH / rowH) + 3;
            for (int r = top; r < top + rows; r++) {
                for (int c = 0; c < cols; c++) {
                    int idx = r * cols + c;
                    if (idx >= ids.Count)
                        break;
                    UIElement el = makeCell(ids[idx]);
                    el.Left.Set(0f, c / (float)cols);
                    el.Width.Set(-4f, 1f / cols);
                    el.Height.Set(rowH - 4f, 0f);
                    Append(el);
                    shown.Add((el, r));
                }
            }
            builtTop = top;
        }

        public override void Update(GameTime gameTime) {
            base.Update(gameTime);
            float viewH = Math.Max(1f, GetInnerDimensions().Height);
            int totalRows = (ids.Count + cols - 1) / cols;
            Scrollbar.SetView(viewH, Math.Max(totalRows * rowH, viewH));

            bool inside = ContainsPoint(Main.MouseScreen);
            if (inside && PlayerInput.ScrollWheelDeltaForUI != 0)
                Scrollbar.ViewPosition -= PlayerInput.ScrollWheelDeltaForUI;

            // geser dengan jari/mouse
            if (Main.mouseLeft && (inside || pressing)) {
                float y = Main.MouseScreen.Y;
                if (!pressing) {
                    pressing = true;
                    dragging = false;
                    startY = lastY = y;
                }
                else {
                    if (!dragging && Math.Abs(y - startY) > 10f)
                        dragging = true;
                    if (dragging) {
                        Scrollbar.ViewPosition -= y - lastY;
                        SuppressUntil = Main.GameUpdateCount + 4;
                    }
                    lastY = y;
                }
            }
            else {
                pressing = false;
                dragging = false;
            }

            float pos = Scrollbar.ViewPosition;
            int top = Math.Max(0, (int)(pos / rowH));
            if (top != builtTop)
                Rebuild(top);
            foreach (var (el, row) in shown)
                el.Top.Set(row * rowH - pos, 0f);
            RecalculateChildren();
        }
    }

    internal class CatDef
    {
        public Action<SpriteBatch, Rectangle> Icon;
        public string Name;
    }

    // Daftar dengan search, kategori ber-ikon, filter mod, jumlah, dan scroll
    internal class Browser
    {
        public readonly UIElement Root;
        public int Amount => amounts[amountIdx];

        private readonly string crumb;
        private readonly CatDef[] cats;
        private readonly bool chipText;
        private readonly int[] amounts;
        private readonly string[] amountLabels;
        private readonly string countWord;
        private readonly Func<List<int>> source;
        private readonly Func<int, string> nameOf;
        private readonly Func<int, string> modOf;
        private readonly Func<int, int, bool> catMatch;
        private readonly Func<int, bool> catHasLabels;
        private readonly string[][] subNames;
        private readonly Func<int, int, int, bool> subMatch;
        private UIElement subHost;
        private readonly List<IconButton> subBtns = new List<IconButton>();
        private int sub;

        private UIText crumbText;
        private VirtualGrid grid;
        private SearchField search;
        private IconButton modBtn;
        private UIElement keypad;
        private readonly List<IconButton> catBtns = new List<IconButton>();
        private readonly List<IconButton> amountBtns = new List<IconButton>();
        private readonly Func<int, int, UIElement> makeCell;
        private List<string> mods = new List<string> { "All" };
        private int cat, amountIdx, modIdx;

        public Browser(string crumb, CatDef[] cats, bool chipText, int[] amounts, string[] amountLabels, string countWord,
            Func<List<int>> source, Func<int, string> nameOf, Func<int, string> modOf, Func<int, int, bool> catMatch,
            Func<int, bool> catHasLabels, string[][] subNames, Func<int, int, int, bool> subMatch, Func<int, int, UIElement> makeCell) {
            this.subNames = subNames;
            this.subMatch = subMatch;
            this.crumb = crumb;
            this.cats = cats;
            this.chipText = chipText;
            this.amounts = amounts;
            this.amountLabels = amountLabels;
            this.countWord = countWord;
            this.source = source;
            this.nameOf = nameOf;
            this.modOf = modOf;
            this.catMatch = catMatch;
            this.catHasLabels = catHasLabels;
            this.makeCell = makeCell;
            Root = Build();
        }

        private UIElement Build() {
            var c = new UIElement();
            c.Width.Set(0f, 1f);
            c.Height.Set(0f, 1f);

            // baris 1: judul, search, ABC, jumlah
            crumbText = new UIText(crumb, 1.0f);
            crumbText.Left.Set(6f, 0f);
            crumbText.Top.Set(13f, 0f);
            c.Append(crumbText);

            search = new SearchField();
            search.OnChanged = () => Refresh();
            Ui.At(c, search, 0f, 0.22f, 0f, 0f, 0.36f, 46f);

            var kbd = new IconButton(() => ToggleKeypad(c), null, "ABC", "On-screen keyboard", "Show or hide the on-screen keyboard");
            Ui.At(c, kbd, 0f, 0.585f, 0f, 0f, 0.075f, 46f);

            for (int i = 0; i < amounts.Length; i++) {
                int idx = i;
                var b = new IconButton(() => { amountIdx = idx; MarkAmount(); }, null, amountLabels[i], "Amount", "How many to give or spawn per tap") { Style = 1 };
                amountBtns.Add(b);
                Ui.At(c, b, 0f, 0.675f + i * 0.0815f, 0f, 0f, 0.077f, 46f);
            }
            MarkAmount();

            // baris 2: kategori + pilih mod
            float x = 0f;
            for (int i = 0; i < cats.Length; i++) {
                int idx = i;
                float w = chipText ? 62f + cats[i].Name.Length * 11f : 56f;
                var b = new IconButton(() => { cat = idx; sub = 0; MarkCat(); RebuildSubs(); Refresh(); }, cats[i].Icon, chipText ? cats[i].Name : null, cats[i].Name, "Filter: " + cats[i].Name) { Horizontal = chipText, TextScale = 0.95f };
                catBtns.Add(b);
                Ui.At(c, b, x, 0f, 54f, w, 0f, 44f);
                x += w + 6f;
            }
            MarkCat();

            Ui.At(c, new IconButton(() => { modIdx++; Refresh(); }, null, ">", "Next mod"), -44f, 1f, 54f, 44f, 0f, 44f);
            modBtn = new IconButton(() => { modIdx++; Refresh(); }, null, "Mod: All", "Mod filter", "Tap to cycle through installed mods");
            Ui.At(c, modBtn, -(44f + 6f + 210f), 1f, 54f, 210f, 0f, 44f);
            Ui.At(c, new IconButton(() => { modIdx--; Refresh(); }, null, "<", "Previous mod"), -(44f + 6f + 210f + 6f + 44f), 1f, 54f, 44f, 0f, 44f);

            // daftar scroll
            grid = new VirtualGrid(id => makeCell(id, cat));
            grid.Left.Set(0f, 0f);
            float gt = subNames != null ? 152f : 106f;
            subHost = new UIElement();
            Ui.At(c, subHost, 0f, 0f, 102f, 0f, 1f, 42f);
            grid.Top.Set(gt, 0f);
            grid.Width.Set(-30f, 1f);
            grid.Height.Set(-gt, 1f);
            var sb = grid.Scrollbar;
            sb.Left.Set(-24f, 1f);
            sb.Top.Set(gt + 4f, 0f);
            sb.Height.Set(-(gt + 10f), 1f);
            c.Append(grid);
            c.Append(sb);
            RebuildSubs();
            return c;
        }

        private void RebuildSubs() {
            subHost.RemoveAllChildren();
            subBtns.Clear();
            if (subNames == null || cat >= subNames.Length || subNames[cat] == null)
                return;
            float x = 0f;
            for (int i = 0; i < subNames[cat].Length; i++) {
                int idx = i;
                string name = subNames[cat][i];
                float w = 40f + name.Length * 12f;
                var b = new IconButton(() => { sub = idx; MarkSubs(); Refresh(); }, null, name, name, "Filter: " + name) { TextScale = 0.95f };
                subBtns.Add(b);
                Ui.At(subHost, b, x, 0f, 0f, w, 0f, 40f);
                x += w + 6f;
            }
            MarkSubs();
            subHost.Recalculate();
        }

        private void MarkSubs() {
            for (int i = 0; i < subBtns.Count; i++) subBtns[i].Selected = i == sub;
        }

        private void ToggleKeypad(UIElement c) {
            if (keypad != null) {
                c.RemoveChild(keypad);
                keypad = null;
                return;
            }
            search.Focused = false;
            keypad = new KeyPad(search, () => { c.RemoveChild(keypad); keypad = null; });
            Ui.At(c, keypad, 0f, 0f, 54f, 0f, 1f, 16f + 5 * 42f);
            c.Recalculate();
        }

        private void MarkCat() {
            for (int i = 0; i < catBtns.Count; i++) catBtns[i].Selected = i == cat;
        }

        private void MarkAmount() {
            for (int i = 0; i < amountBtns.Count; i++) amountBtns[i].Selected = i == amountIdx;
        }

        private bool NameMatches(int id, out bool starts) {
            starts = false;
            string q = search.Text.Trim();
            if (q.Length == 0)
                return true;
            string n = nameOf(id);
            if (n.StartsWith(q, StringComparison.OrdinalIgnoreCase)) { starts = true; return true; }
            if (n.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return q.All(char.IsDigit) && id.ToString().StartsWith(q);
        }

        public void Refresh() {
            List<int> all = source();

            mods = new List<string> { "All" };
            mods.AddRange(all.Select(modOf).Distinct().OrderBy(m => m == "Vanilla" ? "" : m, StringComparer.OrdinalIgnoreCase));
            modIdx = ((modIdx % mods.Count) + mods.Count) % mods.Count;
            string mod = modIdx == 0 ? null : mods[modIdx];

            var starts = new List<int>();
            var rest = new List<int>();
            foreach (int id in all) {
                if (mod != null && modOf(id) != mod) continue;
                if (!catMatch(cat, id)) continue;
                if (sub > 0 && subMatch != null && !subMatch(cat, sub, id)) continue;
                if (!NameMatches(id, out bool st)) continue;
                (st ? starts : rest).Add(id);
            }
            List<int> res = starts.Concat(rest).ToList();

            float width = Main.screenWidth / Math.Max(0.5f, Main.UIScale) * 0.96f - 220f;
            int cols = Math.Clamp((int)(width / 96f), 4, 14);
            float rowH = catHasLabels(cat) ? 92f : 74f;
            grid.SetData(res, cols, rowH);

            crumbText.SetText(crumb + " > " + cats[cat].Name + (sub > 0 && subNames != null && subNames[cat] != null ? " > " + subNames[cat][sub] : ""));
            modBtn.Label = "Mod: " + (mod ?? "All");
            MenuInfo.Count = res.Count + " " + countWord;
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

    // Panel utama bergaya biru Terraria dengan sidebar kiri/kanan
    internal class MainPanel : UIElement
    {
        public override void Update(GameTime gameTime) {
            base.Update(gameTime);
            if (ContainsPoint(Main.MouseScreen))
                Main.LocalPlayer.mouseInterface = true;
        }

        protected override void DrawSelf(SpriteBatch sb) {
            Rectangle r = GetDimensions().ToRectangle();
            Texture2D px = TextureAssets.MagicPixel.Value;
            Ui.Box(sb, r, Ui.PanelFill, Ui.PanelBorder);
            sb.Draw(px, new Rectangle(r.X + 82, r.Y + 8, 2, r.Height - 16), Ui.PanelBorder * 0.9f);
            sb.Draw(px, new Rectangle(r.Right - 84, r.Y + 8, 2, r.Height - 16), Ui.PanelBorder * 0.9f);
        }
    }

    // Bar info di bawah: nama + deskripsi yang disentuh, dan jumlah hasil
    internal class InfoBar : UIElement
    {
        protected override void DrawSelf(SpriteBatch sb) {
            Rectangle r = GetDimensions().ToRectangle();
            Ui.Box(sb, r, new Color(34, 44, 106), new Color(10, 12, 36));
            string title = MenuInfo.Title;
            string desc = MenuInfo.Desc;
            if (!string.IsNullOrEmpty(title)) {
                Vector2 ts = Utils.DrawBorderString(sb, title, new Vector2(r.X + 14, r.Center.Y + 1), Color.White, 1.1f, 0f, 0.5f);
                if (!string.IsNullOrEmpty(desc)) {
                    float x = r.X + 28 + ts.X;
                    float s = 0.9f;
                    Vector2 ds = FontAssets.MouseText.Value.MeasureString(desc);
                    float room = r.Right - 170 - x;
                    if (ds.X * s > room && room > 40) s = room / ds.X;
                    Utils.DrawBorderString(sb, desc, new Vector2(x, r.Center.Y + 1), new Color(200, 214, 255), s, 0f, 0.5f);
                }
            }
            if (!string.IsNullOrEmpty(MenuInfo.Count))
                Utils.DrawBorderString(sb, MenuInfo.Count, new Vector2(r.Right - 14, r.Center.Y + 1), new Color(220, 228, 255), 1.0f, 1f, 0.5f);
            MenuInfo.ClearHover();
        }
    }

    // Pengaturan efek (buff): pilih durasi lalu terapkan atau hapus
    internal class BuffDialog : UIElement
    {
        public static int Seconds = 300;
        private readonly int buff;
        private readonly Action close;

        public BuffDialog(int buff, Action close) {
            this.buff = buff;
            this.close = close;
            Width.Set(0f, 1f);
            Height.Set(0f, 1f);

            int[] opts = { 30, 60, 300, 900, 3600, 10800, 0 };
            string[] labels = { "30s", "1m", "5m", "15m", "1h", "3h", "Inf" };
            for (int i = 0; i < opts.Length; i++) {
                int v = opts[i];
                var b = new IconButton(() => Seconds = v, null, labels[i], "Duration") { IsOn = () => Seconds == v, Style = 1 };
                Put(b, 14f + i * 72f, 112f, 66f, 42f);
            }
            Put(new IconButton(() => AddSeconds(-60), null, "-1m", "Duration", "Shorter by 1 minute"), 14f, 164f, 120f, 40f);
            Put(new IconButton(() => AddSeconds(60), null, "+1m", "Duration", "Longer by 1 minute"), 140f, 164f, 120f, 40f);
            Put(new IconButton(() => AddSeconds(600), null, "+10m", "Duration", "Longer by 10 minutes"), 266f, 164f, 120f, 40f);
            Put(new IconButton(() => AddSeconds(3600), null, "+1h", "Duration", "Longer by 1 hour"), 392f, 164f, 114f, 40f);

            var apply = new IconButton(() => {
                int ticks = Seconds <= 0 ? 1000000000 : Seconds * 60;
                Main.LocalPlayer.AddBuff(buff, ticks);
                Ui.Say(Lang.GetBuffName(buff) + " applied.");
            }, null, "Apply", "Apply", "Give this effect with the chosen duration") { Style = 1, Selected = true };
            Put(apply, 14f, 250f, 160f, 46f);
            Put(new IconButton(() => Main.LocalPlayer.ClearBuff(buff), null, "Remove", "Remove", "Remove this effect from you"), 180f, 250f, 160f, 46f);
            Put(new IconButton(() => this.close(), null, "Close", "Close"), 346f, 250f, 160f, 46f);
        }

        private static void AddSeconds(int s) {
            Seconds = Math.Max(10, (Seconds <= 0 ? 60 : Seconds) + s);
        }

        private void Put(UIElement el, float x, float y, float w, float h) {
            el.Left.Set(-260f + x, 0.5f);
            el.Top.Set(-155f + y, 0.5f);
            el.Width.Set(w, 0f);
            el.Height.Set(h, 0f);
            Append(el);
        }

        private static string Format(int s) {
            if (s <= 0) return "Infinite";
            int h = s / 3600, m = (s % 3600) / 60, sec = s % 60;
            if (h > 0) return h + "h " + m + "m";
            if (m > 0) return m + "m " + sec + "s";
            return sec + "s";
        }

        protected override void DrawSelf(SpriteBatch sb) {
            Rectangle r = GetDimensions().ToRectangle();
            Texture2D px = TextureAssets.MagicPixel.Value;
            sb.Draw(px, r, Color.Black * 0.6f);
            Rectangle br = new Rectangle(r.Center.X - 260, r.Center.Y - 155, 520, 310);
            Ui.Box(sb, br, new Color(52, 68, 140), new Color(10, 12, 36));
            Rectangle icon = new Rectangle(br.X + 16, br.Y + 16, 60, 60);
            Ui.Box(sb, icon, Ui.SlotFill, Ui.SlotBorder);
            Icons.Buff(buff)(sb, new Rectangle(icon.X + 4, icon.Y + 4, icon.Width - 8, icon.Height - 8));
            Utils.DrawBorderString(sb, Lang.GetBuffName(buff), new Vector2(br.X + 92, br.Y + 28), Color.White, 1.25f, 0f, 0.5f);
            string desc = Lang.GetBuffDescription(buff);
            Vector2 ds = FontAssets.MouseText.Value.MeasureString(desc);
            float s = Math.Min(0.9f, 410f / Math.Max(1f, ds.X));
            Utils.DrawBorderString(sb, desc, new Vector2(br.X + 92, br.Y + 58), new Color(205, 218, 255), s, 0f, 0.5f);
            Utils.DrawBorderString(sb, "Duration: " + Format(Seconds), new Vector2(br.Center.X, br.Y + 96), new Color(250, 236, 150), 1.1f, 0.5f, 0.5f);
            Utils.DrawBorderString(sb, "Tap Apply to give it, Remove to clear it", new Vector2(br.Center.X, br.Y + 226), new Color(180, 195, 240), 0.8f, 0.5f, 0.5f);
        }
    }

    internal class ImpalerMenuState : UIState
    {
        private static readonly int[] BossIds = { 50, 4, 13, 266, 222, 35, 668, 113, 657, 125, 134, 127, 262, 245, 370, 636, 439, 398 };
        private static readonly int[] FoodBuffs = { 26, 206, 207 };
        private static List<int> allItems, allNpcs, allBuffs;
        private static HashSet<int> mountBuffs;

        private MainPanel root;
        private UIElement center;
        private readonly UIElement[] tabs = new UIElement[4];
        private readonly List<IconButton> sideBtns = new List<IconButton>();
        private int currentTab = -1;
        private UIElement dialog;

        private Browser itemsB, npcsB, buffsB;
        private UIElement playerRoot;
        private readonly UIElement[] playerSubs = new UIElement[5];
        private readonly List<IconButton> subBtns = new List<IconButton>();
        private int currentSub = -1;
        private int statMult = 1;
        private readonly List<Action> refreshers = new List<Action>();
        private int clearArm;

        private static ImpalerPlayer MP() => Main.LocalPlayer.GetModPlayer<ImpalerPlayer>();
        private static ImpalerMenuState Instance() => ModContent.GetInstance<ImpalerMenuSystem>().state;

        internal static void ResetCaches() {
            allItems = null;
            allNpcs = null;
            allBuffs = null;
            mountBuffs = null;
        }

        // ================= struktur =================
        public override void OnInitialize() {
            root = new MainPanel();
            root.Width.Set(0f, 0.96f);
            root.Height.Set(0f, 0.92f);
            root.HAlign = 0.5f;
            root.VAlign = 0.5f;
            root.SetPadding(8f);
            Append(root);

            var sideDefs = new (string name, string desc, Action<SpriteBatch, Rectangle> icon)[] {
                ("Player", "Cheats, stats, world, events and warps", Icons.Item(ItemID.LifeCrystal)),
                ("Items", "Item giver", Icons.Item(ItemID.LesserHealingPotion)),
                ("NPCs", "Spawn monsters and bosses", Icons.Npc(NPCID.BlueSlime)),
                ("Buffs", "Give effects, pets and mounts", Icons.Buff(BuffID.Regeneration)),
            };
            for (int i = 0; i < sideDefs.Length; i++) {
                int idx = i;
                var b = new IconButton(() => ShowTab(idx), sideDefs[i].icon, null, sideDefs[i].name, sideDefs[i].desc);
                sideBtns.Add(b);
                Ui.At(root, b, 0f, 0f, 4f + i * 68f, 66f, 0f, 62f);
            }

            var close = new IconButton(() => ModContent.GetInstance<ImpalerMenuSystem>().Toggle(), null, "X", "Close", "Close the Impaler Menu") { TextScale = 1.7f, Rim = new Color(90, 14, 20) };
            Ui.At(root, close, -66f, 1f, 4f, 66f, 0f, 62f);
            var quick = new (string name, string desc, Action<SpriteBatch, Rectangle> icon, Action act)[] {
                ("Day / Night", "Toggle between day and night", Icons.Item(ItemID.GoldWatch), ToggleTime),
                ("Rain", "Toggle rain", Icons.Item(ItemID.RainCloud), ToggleRain),
                ("Full heal", "Restore health and mana, clear debuffs", Icons.Item(ItemID.HealingPotion), FullHeal),
                ("Kill all", "Kill every hostile enemy", Icons.Item(ItemID.Skull), KillAll),
                ("Freeze time", "Stop the flow of time (tap again to resume)", Icons.Item(ItemID.Stopwatch), ToggleFreeze),
            };
            for (int i = 0; i < quick.Length; i++) {
                var b = new IconButton(quick[i].act, quick[i].icon, null, quick[i].name, quick[i].desc);
                if (quick[i].name == "Freeze time") {
                    b.IsOn = () => ImpalerWorldSystem.FreezeTime;
                    b.Style = 1;
                }
                Ui.At(root, b, -66f, 1f, 74f + i * 68f, 66f, 0f, 62f);
            }

            center = new UIElement();
            center.Left.Set(94f, 0f);
            center.Top.Set(0f, 0f);
            center.Width.Set(-188f, 1f);
            center.Height.Set(-54f, 1f);
            root.Append(center);

            var info = new InfoBar();
            info.Left.Set(94f, 0f);
            info.Top.Set(-48f, 1f);
            info.Width.Set(-188f, 1f);
            info.Height.Set(48f, 0f);
            root.Append(info);

            itemsB = new Browser("Items",
                new[] {
                    new CatDef { Icon = Icons.Item(ItemID.Chest), Name = "All items" },
                    new CatDef { Icon = Icons.Item(ItemID.CopperShortsword), Name = "Melee" },
                    new CatDef { Icon = Icons.Item(ItemID.FlintlockPistol), Name = "Ranged" },
                    new CatDef { Icon = Icons.Item(ItemID.WandofSparking), Name = "Magic" },
                    new CatDef { Icon = Icons.Item(ItemID.SlimeStaff), Name = "Summoning" },
                    new CatDef { Icon = Icons.Item(ItemID.MusketBall), Name = "Ammo" },
                    new CatDef { Icon = Icons.Item(ItemID.CopperPickaxe), Name = "Tools" },
                    new CatDef { Icon = Icons.Item(ItemID.HermesBoots), Name = "Accessories" },
                    new CatDef { Icon = Icons.Item(ItemID.IronHelmet), Name = "Armor" },
                    new CatDef { Icon = Icons.Item(ItemID.LesserHealingPotion), Name = "Potions and food" },
                    new CatDef { Icon = Icons.Item(ItemID.StoneBlock), Name = "Blocks and furniture" },
                    new CatDef { Icon = Icons.Item(ItemID.LifeCrystal), Name = "Other" },
                },
                false, new[] { 1, 10, 99, 9999 }, new[] { "x1", "x10", "x99", "x9999" }, "items",
                GetAllItems, id => ContentSamples.ItemsByType[id].Name, ItemMod, ItemCat,
                cat => (cat >= 1 && cat <= 6) || cat == 8, ItemSubNames, ItemSubMatch, MakeItemCell);
            npcsB = new Browser("NPCs",
                new[] {
                    new CatDef { Icon = Icons.Npc(NPCID.BlueSlime), Name = "All" },
                    new CatDef { Icon = Icons.Npc(NPCID.EyeofCthulhu), Name = "Bosses" },
                    new CatDef { Icon = Icons.Npc(NPCID.Zombie), Name = "Monsters" },
                    new CatDef { Icon = Icons.Npc(NPCID.Guide), Name = "Town NPCs" },
                    new CatDef { Icon = Icons.Npc(NPCID.Bunny), Name = "Critters" },
                    new CatDef { Icon = Icons.Npc(NPCID.TargetDummy), Name = "Other" },
                },
                true, new[] { 1, 5, 10, 50 }, new[] { "x1", "x5", "x10", "x50" }, "NPCs",
                GetAllNpcs, id => Lang.GetNPCNameValue(id), NpcMod, NpcCat,
                cat => cat == 1, null, null, MakeNpcCell);
            buffsB = new Browser("Buffs",
                new[] {
                    new CatDef { Icon = Icons.Buff(BuffID.Regeneration), Name = "All" },
                    new CatDef { Icon = Icons.Buff(BuffID.Ironskin), Name = "Buffs" },
                    new CatDef { Icon = Icons.Buff(BuffID.OnFire), Name = "Debuffs" },
                    new CatDef { Icon = Icons.Buff(BuffID.WellFed), Name = "Food" },
                    new CatDef { Icon = Icons.Buff(BuffID.WeaponImbueFire), Name = "Flasks" },
                    new CatDef { Icon = Icons.Buff(BuffID.Shine), Name = "Pets and lights" },
                    new CatDef { Icon = Icons.Buff(BuffID.Summoning), Name = "Summons and mounts" },
                },
                true, new[] { 1, 5, 15, 60 }, new[] { "1 min", "5 min", "15 min", "60 min" }, "buffs",
                GetAllBuffs, id => Lang.GetBuffName(id), BuffMod, BuffCat,
                cat => false, null, null, MakeBuffCell);

            tabs[0] = BuildPlayerTab();
            tabs[1] = itemsB.Root;
            tabs[2] = npcsB.Root;
            tabs[3] = buffsB.Root;
            ShowTab(1);
        }

        private void ShowTab(int i) {
            if (currentTab >= 0)
                center.RemoveChild(tabs[currentTab]);
            currentTab = i;
            center.Append(tabs[i]);
            for (int k = 0; k < sideBtns.Count; k++)
                sideBtns[k].Selected = k == i;
            MenuInfo.Count = "";
            if (i == 0) { ShowSub(currentSub < 0 ? 0 : currentSub); RefreshStats(); }
            else if (i == 1) itemsB.Refresh();
            else if (i == 2) npcsB.Refresh();
            else if (i == 3) buffsB.Refresh();
            Recalculate();
        }

        // ================= data item =================
        private static List<int> GetAllItems() {
            if (allItems != null)
                return allItems;
            var list = new List<int>();
            for (int t = 1; t < ItemLoader.ItemCount; t++) {
                if (!ContentSamples.ItemsByType.TryGetValue(t, out Item it))
                    continue;
                string n = it.Name;
                if (string.IsNullOrWhiteSpace(n) || n.StartsWith("Unloaded"))
                    continue;
                list.Add(t);
            }
            allItems = list;
            return allItems;
        }

        private static string ItemMod(int id) => ContentSamples.ItemsByType[id].ModItem?.Mod.Name ?? "Vanilla";

        private static bool IsWeapon(Item it) =>
            it.damage > 0 && it.ammo == 0 && it.pick == 0 && it.axe == 0 && it.hammer == 0 && !it.accessory;

        private static bool ItemCatRaw(int cat, Item it) {
            switch (cat) {
                case 1: return IsWeapon(it) && it.DamageType.CountsAsClass(DamageClass.Melee);
                case 2: return IsWeapon(it) && it.DamageType.CountsAsClass(DamageClass.Ranged);
                case 3: return IsWeapon(it) && it.DamageType.CountsAsClass(DamageClass.Magic);
                case 4: return IsWeapon(it) && it.DamageType.CountsAsClass(DamageClass.Summon);
                case 5: return it.ammo > 0;
                case 6: return it.pick > 0 || it.axe > 0 || it.hammer > 0 || it.fishingPole > 0;
                case 7: return it.accessory;
                case 8: return it.headSlot >= 0 || it.bodySlot >= 0 || it.legSlot >= 0;
                case 9: return it.consumable && (it.buffType > 0 || it.healLife > 0 || it.healMana > 0);
                case 10: return it.createTile >= 0 || it.createWall >= 0;
                default: return true;
            }
        }

        private static bool ItemCat(int cat, int id) {
            Item it = ContentSamples.ItemsByType[id];
            if (cat == 0)
                return true;
            if (cat == 11) {
                for (int c = 1; c <= 10; c++)
                    if (ItemCatRaw(c, it))
                        return false;
                return true;
            }
            return ItemCatRaw(cat, it);
        }

        private static readonly string[][] ItemSubNames = {
            null,
            new[] { "All", "Swords", "Shortswords", "Spears", "Boomerangs", "Flails", "Yoyos", "Other" },
            new[] { "All", "Bows", "Guns", "Rocket launchers", "Other" },
            new[] { "All", "Staves", "Other" },
            new[] { "All", "Minions", "Sentries", "Whips" },
            new[] { "All", "Arrows", "Bullets", "Rockets", "Other" },
            new[] { "All", "Pickaxes", "Axes", "Hammers", "Drills", "Chainsaws", "Fishing", "Other" },
            new[] { "All", "Wings", "Footwear", "Shields", "Other" },
            new[] { "All", "Helmets", "Chestplates", "Leggings" },
            new[] { "All", "Healing", "Mana", "Food", "Buffs" },
            new[] { "All", "Blocks", "Walls", "Torches", "Furniture" },
            new[] { "All", "Materials", "Paints and dyes", "Bait", "Mounts", "Bags and crates", "Other" },
            null,
        };

        private static Projectile ShotOf(Item it) {
            if (it.shoot > 0 && ContentSamples.ProjectilesByType.TryGetValue(it.shoot, out Projectile pr))
                return pr;
            return null;
        }

        private static bool ItemSubMatch(int cat, int sub, int id) {
            Item it = ContentSamples.ItemsByType[id];
            Projectile pr = ShotOf(it);
            bool yoyo = ItemID.Sets.Yoyo[id];
            bool spear = ItemID.Sets.Spears[id];
            bool boom = pr != null && pr.aiStyle == 3;
            bool flail = pr != null && pr.aiStyle == 15;
            bool rapier = it.useStyle == ItemUseStyleID.Rapier;
            switch (cat) {
                case 1:
                    switch (sub) {
                        case 1: return it.useStyle == ItemUseStyleID.Swing && !yoyo && !spear && !boom && !flail;
                        case 2: return rapier;
                        case 3: return spear;
                        case 4: return boom;
                        case 5: return flail;
                        case 6: return yoyo;
                        default: return !(it.useStyle == ItemUseStyleID.Swing || rapier || spear || boom || flail || yoyo);
                    }
                case 2:
                    switch (sub) {
                        case 1: return it.useAmmo == AmmoID.Arrow;
                        case 2: return it.useAmmo == AmmoID.Bullet;
                        case 3: return it.useAmmo == AmmoID.Rocket;
                        default: return it.useAmmo != AmmoID.Arrow && it.useAmmo != AmmoID.Bullet && it.useAmmo != AmmoID.Rocket;
                    }
                case 3:
                    return sub == 1 ? Item.staff[id] : !Item.staff[id];
                case 4:
                    switch (sub) {
                        case 1: return pr != null && pr.minion;
                        case 2: return pr != null && pr.sentry;
                        default: return it.shoot > 0 && ProjectileID.Sets.IsAWhip[it.shoot];
                    }
                case 5:
                    switch (sub) {
                        case 1: return it.ammo == AmmoID.Arrow;
                        case 2: return it.ammo == AmmoID.Bullet;
                        case 3: return it.ammo == AmmoID.Rocket;
                        default: return it.ammo != AmmoID.Arrow && it.ammo != AmmoID.Bullet && it.ammo != AmmoID.Rocket;
                    }
                case 6:
                    switch (sub) {
                        case 1: return it.pick > 0;
                        case 2: return it.axe > 0;
                        case 3: return it.hammer > 0;
                        case 4: return ItemID.Sets.IsDrill[id];
                        case 5: return ItemID.Sets.IsChainsaw[id];
                        case 6: return it.fishingPole > 0;
                        default: return it.pick <= 0 && it.axe <= 0 && it.hammer <= 0 && it.fishingPole <= 0;
                    }
                case 7:
                    switch (sub) {
                        case 1: return it.wingSlot > 0;
                        case 2: return it.shoeSlot > 0;
                        case 3: return it.shieldSlot > 0;
                        default: return it.wingSlot <= 0 && it.shoeSlot <= 0 && it.shieldSlot <= 0;
                    }
                case 8:
                    switch (sub) {
                        case 1: return it.headSlot >= 0;
                        case 2: return it.bodySlot >= 0;
                        default: return it.legSlot >= 0;
                    }
                case 9:
                    switch (sub) {
                        case 1: return it.healLife > 0;
                        case 2: return it.healMana > 0;
                        case 3: return ItemID.Sets.IsFood[id];
                        default: return it.buffType > 0 && !ItemID.Sets.IsFood[id];
                    }
                case 10: {
                    bool tile = it.createTile >= 0;
                    bool torch = it.createTile == TileID.Torches;
                    bool furniture = tile && !torch && Main.tileFrameImportant[it.createTile];
                    switch (sub) {
                        case 1: return tile && !torch && !furniture;
                        case 2: return it.createWall >= 0;
                        case 3: return torch;
                        default: return furniture;
                    }
                }
                case 11:
                    switch (sub) {
                        case 1: return it.material;
                        case 2: return it.paint > 0 || it.dye > 0;
                        case 3: return it.bait > 0;
                        case 4: return it.mountType > 0;
                        case 5: return ItemID.Sets.BossBag[id] || ItemID.Sets.IsFishingCrate[id];
                        default: return !it.material && it.paint <= 0 && it.dye <= 0 && it.bait <= 0 && it.mountType <= 0 && !ItemID.Sets.BossBag[id] && !ItemID.Sets.IsFishingCrate[id];
                    }
                default:
                    return true;
            }
        }

        private static string ItemLabel(int cat, int id) {
            Item it = ContentSamples.ItemsByType[id];
            switch (cat) {
                case 1: case 2: case 3: case 4: case 5:
                    return it.damage > 0 ? it.damage.ToString() : null;
                case 6:
                    return it.pick > 0 ? it.pick + "%" : it.axe > 0 ? "Axe " + it.axe * 5 : it.hammer > 0 ? "Hammer " + it.hammer : null;
                case 8:
                    return it.defense > 0 ? it.defense.ToString() : null;
                default:
                    return null;
            }
        }

        private static string ItemDesc(int id) {
            Item it = ContentSamples.ItemsByType[id];
            var parts = new List<string>();
            string mod = it.ModItem?.Mod.Name;
            if (mod != null) parts.Add("[" + mod + "]");
            if (it.damage > 0) parts.Add("Damage " + it.damage);
            if (it.defense > 0) parts.Add("Defense " + it.defense);
            if (it.pick > 0) parts.Add("Pickaxe " + it.pick + "%");
            if (it.accessory) parts.Add("Accessory");
            parts.Add("ID " + id);
            return string.Join("   ", parts);
        }

        private UIElement MakeItemCell(int id, int cat) {
            Item it = ContentSamples.ItemsByType[id];
            return new IconButton(() => GiveItem(id), Icons.Item(id), ItemLabel(cat, id), Lang.GetItemNameValue(id), null) {
                DescFunc = () => ItemDesc(id),
                Rim = ItemRarity.GetColor(it.rare) * 0.7f,
                TextScale = 1.0f,
            };
        }

        private static void GiveItem(int type) {
            Player p = Main.LocalPlayer;
            int amount = Instance()?.itemsB?.Amount ?? 1;
            p.QuickSpawnItem(p.GetSource_GiftOrReward(), type, amount);
        }

        // ================= data NPC =================
        private static List<int> GetAllNpcs() {
            if (allNpcs != null)
                return allNpcs;
            var list = new List<int>();
            for (int t = 1; t < NPCLoader.NPCCount; t++) {
                if (!ContentSamples.NpcsByNetId.TryGetValue(t, out NPC n))
                    continue;
                if (NPCID.Sets.ProjectileNPC[t])
                    continue;
                if (string.IsNullOrWhiteSpace(Lang.GetNPCNameValue(t)))
                    continue;
                list.Add(t);
            }
            allNpcs = list;
            return allNpcs;
        }

        private static string NpcMod(int id) => ContentSamples.NpcsByNetId[id].ModNPC?.Mod.Name ?? "Vanilla";

        private static bool IsBoss(int t) => ContentSamples.NpcsByNetId[t].boss || Array.IndexOf(BossIds, t) >= 0;

        private static bool NpcCat(int cat, int id) {
            NPC n = ContentSamples.NpcsByNetId[id];
            bool critter = NPCID.Sets.CountsAsCritter[id];
            switch (cat) {
                case 1: return IsBoss(id);
                case 2: return !n.friendly && !n.townNPC && !IsBoss(id) && !critter;
                case 3: return n.townNPC;
                case 4: return critter;
                case 5: return !IsBoss(id) && !critter && !n.townNPC && n.friendly;
                default: return true;
            }
        }

        private UIElement MakeNpcCell(int id, int cat) {
            NPC n = ContentSamples.NpcsByNetId[id];
            string mod = n.ModNPC?.Mod.Name;
            string desc = (mod != null ? "[" + mod + "]   " : "") + "Life " + n.lifeMax + "   Damage " + n.damage + "   Defense " + n.defense + "   ID " + id;
            string name = Lang.GetNPCNameValue(id);
            return new IconButton(() => SpawnMob(id), Icons.Npc(id), cat == 1 ? name : null, name, desc) { TextScale = 0.9f };
        }

        private static void SpawnMob(int type) {
            Player p = Main.LocalPlayer;
            if (type == 113) { // Wall of Flesh
                if (p.Center.Y / 16f < Main.UnderworldLayer) {
                    Ui.Say("Wall of Flesh can only be summoned in the Underworld.");
                    return;
                }
                if (Main.netMode == NetmodeID.SinglePlayer)
                    NPC.SpawnWOF(p.Center);
                else
                    Ui.Say("Wall of Flesh: singleplayer only.");
                return;
            }

            bool boss = IsBoss(type);
            int count = boss ? 1 : (Instance()?.npcsB?.Amount ?? 1);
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
            if (type == 125 && Main.netMode != NetmodeID.MultiplayerClient) // The Twins
                NPC.SpawnOnPlayer(p.whoAmI, 126);
        }

        // ================= data buff =================
        private static List<int> GetAllBuffs() {
            if (allBuffs != null)
                return allBuffs;
            var list = new List<int>();
            for (int t = 1; t < BuffLoader.BuffCount; t++) {
                string n = Lang.GetBuffName(t);
                if (string.IsNullOrWhiteSpace(n) || n.StartsWith("Unloaded"))
                    continue;
                list.Add(t);
            }
            allBuffs = list;
            return allBuffs;
        }

        private static string BuffMod(int id) => BuffLoader.GetBuff(id)?.Mod.Name ?? "Vanilla";

        private static bool IsMountBuff(int id) {
            if (mountBuffs == null) {
                mountBuffs = new HashSet<int>();
                for (int i = 0; i < Mount.mounts.Length; i++)
                    if (Mount.mounts[i] != null && Mount.mounts[i].buff > 0)
                        mountBuffs.Add(Mount.mounts[i].buff);
            }
            return mountBuffs.Contains(id);
        }

        private static bool BuffCat(int cat, int id) {
            bool pet = Main.vanityPet[id] || Main.lightPet[id];
            bool food = Array.IndexOf(FoodBuffs, id) >= 0;
            bool flask = Main.meleeBuff[id];
            bool summon = IsMountBuff(id) || (Main.buffNoSave[id] && Main.buffNoTimeDisplay[id] && !Main.debuff[id] && !pet);
            switch (cat) {
                case 1: return !Main.debuff[id] && !pet && !food && !flask && !summon;
                case 2: return Main.debuff[id];
                case 3: return food;
                case 4: return flask;
                case 5: return pet;
                case 6: return summon;
                default: return true;
            }
        }

        private UIElement MakeBuffCell(int id, int cat) {
            string desc = Lang.GetBuffDescription(id);
            return new IconButton(() => OpenBuffDialog(id), Icons.Buff(id), null, Lang.GetBuffName(id), desc);
        }

        private static void OpenBuffDialog(int id) {
            ImpalerMenuState s = Instance();
            if (s == null)
                return;
            if (s.dialog != null)
                s.root.RemoveChild(s.dialog);
            s.dialog = new BuffDialog(id, () => { s.root.RemoveChild(s.dialog); s.dialog = null; });
            s.root.Append(s.dialog);
            s.root.Recalculate();
        }

        // ================= tab Player =================
        private UIElement BuildPlayerTab() {
            playerRoot = new UIElement();
            playerRoot.Width.Set(0f, 1f);
            playerRoot.Height.Set(0f, 1f);

            var subDefs = new (string name, Action<SpriteBatch, Rectangle> icon)[] {
                ("Player", Icons.Item(ItemID.LifeCrystal)),
                ("Stats", Icons.Item(ItemID.ManaCrystal)),
                ("World", Icons.Item(ItemID.GoldWatch)),
                ("Events", Icons.Item(ItemID.BloodMoonStarter)),
                ("Warps", Icons.Item(ItemID.MagicMirror)),
            };
            for (int i = 0; i < subDefs.Length; i++) {
                int idx = i;
                var b = new IconButton(() => ShowSub(idx), subDefs[i].icon, subDefs[i].name, subDefs[i].name, null) { Horizontal = true };
                subBtns.Add(b);
                Ui.At(playerRoot, b, 0f, i * 0.155f, 0f, 0f, 0.15f, 46f);
            }

            var turnOff = new IconButton(() => { MP().TurnOffAll(); RefreshStats(); Ui.Say("All cheats turned off."); },
                Icons.Item(ItemID.Lever), "Turn off all", "Turn off all", "Switch every cheat toggle off") { Horizontal = true };
            Ui.At(playerRoot, turnOff, 0f, 0.78f, 0f, 0f, 0.22f, 46f);

            playerSubs[0] = BuildCheats();
            playerSubs[1] = BuildStats();
            playerSubs[2] = BuildWorld();
            playerSubs[3] = BuildEvents();
            playerSubs[4] = BuildWarps();
            return playerRoot;
        }

        private void ShowSub(int i) {
            if (currentSub >= 0)
                playerRoot.RemoveChild(playerSubs[currentSub]);
            currentSub = i;
            playerRoot.Append(playerSubs[i]);
            for (int k = 0; k < subBtns.Count; k++)
                subBtns[k].Selected = k == i;
            Recalculate();
        }

        private static UIElement NewSub() {
            var c = new UIElement();
            c.Top.Set(54f, 0f);
            c.Width.Set(0f, 1f);
            c.Height.Set(-54f, 1f);
            return c;
        }

        private void Grid(UIElement parent, int index, int cols, float itemH, IconButton b) {
            Ui.At(parent, b, 0f, (index % cols) / (float)cols, (index / cols) * (itemH + 6f), -4f, 1f / cols, itemH);
        }

        private IconButton Toggle(string name, int icon, string desc, Func<bool> get, Action set) {
            return new IconButton(set, Icons.Item(icon), name, name, desc) { IsOn = get, Style = 2, TextScale = 1.05f };
        }

        private UIElement BuildCheats() {
            UIElement c = NewSub();
            var items = new List<IconButton> {
                Toggle("Invincible", ItemID.LifeCrystal, "Nothing can hurt you", () => MP().godMode, () => MP().godMode = !MP().godMode),
                Toggle("Quick respawn", ItemID.Heart, "Respawn almost instantly after dying", () => MP().quickRespawn, () => MP().quickRespawn = !MP().quickRespawn),
                Toggle("Extra damage", ItemID.WarriorEmblem, "+100% damage with everything", () => MP().extraDamage, () => MP().extraDamage = !MP().extraDamage),
                Toggle("Super speed", ItemID.HermesBoots, "Run much faster", () => MP().superSpeed, () => MP().superSpeed = !MP().superSpeed),
                Toggle("Super jump", ItemID.CloudinaBottle, "Jump much higher", () => MP().superJump, () => MP().superJump = !MP().superJump),
                Toggle("Infinite jumps", ItemID.BlizzardinaBottle, "Jump again in mid-air as many times as you like", () => MP().infJumps, () => MP().infJumps = !MP().infJumps),
                Toggle("No fall damage", ItemID.LuckyHorseshoe, "Fall from any height unharmed", () => MP().noFall, () => MP().noFall = !MP().noFall),
                new IconButton(() => MP().flyMode = (MP().flyMode + 1) % 3, Icons.Item(ItemID.AngelWings), "Fly", "Fly", "Fly through walls in any direction with the joystick. Tap again: Normal / Fast / Off.") {
                    IsOn = () => MP().flyMode > 0, Style = 2, TextScale = 1.05f,
                    Badge = () => MP().flyMode == 2 ? "Fast" : MP().flyMode == 1 ? "Normal" : null,
                    BadgeColor = new Color(255, 230, 90),
                },
                Toggle("Infinite mana", ItemID.ManaCrystal, "Mana never runs out", () => MP().infMana, () => MP().infMana = !MP().infMana),
                Toggle("Infinite ammo", ItemID.EndlessQuiver, "Ammo is never consumed", () => MP().infAmmo, () => MP().infAmmo = !MP().infAmmo),
                Toggle("Infinite minions", ItemID.SlimeStaff, "99 minion and sentry slots", () => MP().infMinions, () => MP().infMinions = !MP().infMinions),
                Toggle("Turbo mining", ItemID.MoltenPickaxe, "Mine blocks 8x faster", () => MP().turboMining, () => MP().turboMining = !MP().turboMining),
                Toggle("Full vision", ItemID.NightOwlPotion, "See in the dark and detect enemies and danger", () => MP().fullVision, () => MP().fullVision = !MP().fullVision),
                Toggle("X-ray", ItemID.SpelunkerPotion, "Highlights ores and treasure", () => MP().xray, () => MP().xray = !MP().xray),
            };
            var tp = new IconButton(() => {
                MP().teleportDelay = 10;
                ModContent.GetInstance<ImpalerMenuSystem>().Toggle();
                Ui.Say("Tap anywhere in the world to teleport there.");
            }, Icons.Item(ItemID.MagicMirror), "Map teleport", "Map teleport", "Closes the menu; then tap anywhere in the world to teleport") { Style = 2, TextScale = 1.05f };
            items.Add(tp);
            var clear = new IconButton(() => {
                if (clearArm > 0) {
                    for (int i = 0; i < 50; i++) Main.LocalPlayer.inventory[i].TurnToAir();
                    clearArm = 0;
                    Ui.Say("Inventory cleared.");
                }
                else {
                    clearArm = 1;
                    Ui.Say("Tap Clear inventory again to confirm.");
                }
            }, Icons.Item(ItemID.TrashCan), "Clear inventory", "Clear inventory", "Deletes everything in your inventory (tap twice)") { Style = 2, TextScale = 1.05f };
            items.Add(clear);
            for (int i = 0; i < items.Count; i++)
                Grid(c, i, 4, 92f, items[i]);
            return c;
        }

        private UIElement BuildStats() {
            UIElement c = NewSub();

            var stepBtns = new List<IconButton>();
            int[] mults = { 1, 10, 100 };
            for (int i = 0; i < 3; i++) {
                int idx = i;
                var b = new IconButton(() => { statMult = mults[idx]; for (int k = 0; k < stepBtns.Count; k++) stepBtns[k].Selected = k == idx; }, null, "x" + mults[i], "Step", "How much each tap changes a value") { Style = 1 };
                stepBtns.Add(b);
                Ui.At(c, b, 0f, i * 0.15f, 0f, 0f, 0.14f, 36f);
            }
            stepBtns[0].Selected = true;
            Ui.At(c, new IconButton(() => {
                ImpalerPlayer mp = MP();
                mp.lifeBonus = mp.manaBonus = mp.damageBonus = mp.critBonus = 0;
                mp.reductionBonus = mp.speedBonus = mp.minionBonus = mp.miningBonus = 0;
                RefreshStats();
            }, null, "Reset stats", "Reset stats", "Set every value back to 0"), 0f, 0.5f, 0f, 0f, 0.25f, 36f);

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

            float top = 44f;
            foreach (StatDef def in defs) {
                StatDef d = def;
                var label = new UIText(d.Name, 0.95f);
                label.Left.Set(6f, 0f);
                label.Top.Set(top + 8f, 0f);
                c.Append(label);
                var val = new UIText("0", 0.95f);
                val.Left.Set(0f, 0.66f);
                val.Top.Set(top + 8f, 0f);
                c.Append(val);
                refreshers.Add(() => val.SetText(d.Get(MP()).ToString()));
                Ui.At(c, new IconButton(() => { ImpalerPlayer mp = MP(); d.Set(mp, Math.Max(0, d.Get(mp) - d.Step * statMult)); RefreshStats(); }, null, "-"), 0f, 0.5f, top, 0f, 0.1f, 36f);
                Ui.At(c, new IconButton(() => { ImpalerPlayer mp = MP(); d.Set(mp, Math.Min(d.Max, d.Get(mp) + d.Step * statMult)); RefreshStats(); }, null, "+"), 0f, 0.82f, top, 0f, 0.1f, 36f);
                top += 40f;
            }
            top += 6f;
            Ui.At(c, new IconButton(FullHeal, Icons.Item(ItemID.HealingPotion), "Full heal", "Full heal", "Restore health and mana, clear debuffs") { Horizontal = true }, 0f, 0f, top, 0f, 0.32f, 44f);
            return c;
        }

        private void RefreshStats() {
            foreach (Action a in refreshers)
                a();
        }

        private UIElement BuildWorld() {
            UIElement c = NewSub();
            var acts = new List<(string name, int icon, string desc, Action act)> {
                ("Day", ItemID.GoldWatch, "Set the time to dawn", () => SetTime(true, 0)),
                ("Noon", ItemID.Sundial, "Set the time to noon", () => SetTime(true, 27000)),
                ("Dusk", ItemID.MoonCharm, "Set the time to dusk", () => SetTime(false, 0)),
                ("Midnight", ItemID.FallenStar, "Set the time to midnight", () => SetTime(false, 16200)),
                ("Start rain", ItemID.RainCloud, "Start raining", () => { if (Main.netMode == NetmodeID.SinglePlayer) Main.StartRain(); else Ui.Say("Singleplayer only."); }),
                ("Stop rain", ItemID.Umbrella, "Stop the rain", () => { if (Main.netMode == NetmodeID.SinglePlayer) Main.StopRain(); else Ui.Say("Singleplayer only."); }),
                ("Kill all", ItemID.Skull, "Kill every hostile enemy", KillAll),
                ("Clear drops", ItemID.TrashCan, "Remove all dropped items", ClearItems),
            };
            var buttons = new List<IconButton> {
                new IconButton(RevealMap, Icons.Item(ItemID.PirateMap), "Reveal map", "Reveal map", "The whole world on the map") { TextScale = 1.05f },
                new IconButton(UnlockBestiary, Icons.Item(ItemID.Binoculars), "Bestiary", "Bestiary", "Unlock every Bestiary entry") { TextScale = 1.05f },
                new IconButton(ToggleHardmode, Icons.Item(ItemID.WallofFleshTrophy), "Hardmode", "Hardmode", "Turn Hardmode on or off") { IsOn = () => Main.hardMode, Style = 1, TextScale = 1.05f },
                new IconButton(CycleDifficulty, Icons.Item(ItemID.ShinyRedBalloon), "Difficulty", "Difficulty", "Cycle Classic / Expert / Master") {
                    TextScale = 1.05f, Badge = () => Main.GameMode == 1 ? "Expert" : Main.GameMode == 2 ? "Master" : Main.GameMode == 3 ? "Journey" : "Classic",
                },
                new IconButton(() => WorldGen.AllowedToSpreadInfections = !WorldGen.AllowedToSpreadInfections, Icons.Item(ItemID.PurificationPowder), "Stop biome spread", "Stop biome spread", "Stop Corruption, Crimson and Hallow from spreading") { IsOn = () => !WorldGen.AllowedToSpreadInfections, Style = 1, TextScale = 1.0f },
            };
            foreach (var a in acts)
                buttons.Add(new IconButton(a.act, Icons.Item(a.icon), a.name, a.name, a.desc) { Style = 2, TextScale = 1.05f });
            for (int i = 0; i < buttons.Count; i++)
                Grid(c, i, 4, 80f, buttons[i]);
            return c;
        }

        private UIElement BuildEvents() {
            UIElement c = NewSub();
            var acts = new List<(string name, int icon, string desc, Action act)> {
                ("Blood Moon", ItemID.BloodMoonStarter, "Start a Blood Moon", () => { if (Main.netMode == NetmodeID.SinglePlayer) { Main.dayTime = false; Main.time = 1; Main.bloodMoon = true; } else Ui.Say("Singleplayer only."); }),
                ("Solar Eclipse", ItemID.SolarTablet, "Start a Solar Eclipse", () => { if (Main.netMode == NetmodeID.SinglePlayer) { Main.dayTime = true; Main.time = 1; Main.eclipse = true; } else Ui.Say("Singleplayer only."); }),
                ("Goblin Army", ItemID.GoblinBattleStandard, "Start the Goblin Army invasion", () => StartInvasion(1)),
                ("Frost Legion", ItemID.SnowGlobe, "Start the Frost Legion invasion", () => StartInvasion(2)),
                ("Pirates", ItemID.PirateMap, "Start the Pirate invasion", () => StartInvasion(3)),
                ("Stop events", ItemID.Bomb, "Stop the current invasion and moon events", () => { Main.invasionType = 0; Main.bloodMoon = false; Main.eclipse = false; }),
            };
            for (int i = 0; i < acts.Count; i++)
                Grid(c, i, 4, 92f, new IconButton(acts[i].act, Icons.Item(acts[i].icon), acts[i].name, acts[i].name, acts[i].desc) { Style = 2, TextScale = 1.05f });
            return c;
        }

        // ================= Warps =================
        private UIElement BuildWarps() {
            UIElement c = NewSub();
            var warps = new List<(string name, int icon, string desc, Action act)> {
                ("Spawn", ItemID.MagicMirror, "Teleport to the world spawn", () => WarpPoint(Main.spawnTileX, Main.spawnTileY, false)),
                ("Dungeon", ItemID.GoldenKey, "Teleport to the Dungeon entrance", () => WarpPoint(Main.dungeonX, Main.dungeonY, false)),
                ("Underworld", ItemID.Hellstone, "Teleport to the Underworld", () => WarpPoint((int)(Main.LocalPlayer.Center.X / 16f), Main.UnderworldLayer + 30, false)),
                ("Sky", ItemID.Cloud, "Teleport high into the sky", () => WarpPoint((int)(Main.LocalPlayer.Center.X / 16f), (int)(Main.worldSurface * 0.25), false)),
                ("Surface", ItemID.Acorn, "Teleport to the surface above you", () => WarpSurface((int)(Main.LocalPlayer.Center.X / 16f), false)),
                ("Left ocean", ItemID.Seashell, "Teleport to the left ocean", () => WarpSurface(130, true)),
                ("Right ocean", ItemID.Seashell, "Teleport to the right ocean", () => WarpSurface(Main.maxTilesX - 130, true)),
                ("Jungle", ItemID.JungleSpores, "Nearest jungle", () => WarpBiome(TileID.JungleGrass)),
                ("Snow", ItemID.SnowBlock, "Nearest snow biome", () => WarpBiome(TileID.SnowBlock)),
                ("Desert", ItemID.SandBlock, "Nearest desert (underground)", () => WarpBiome(TileID.HardenedSand)),
                ("Corruption", ItemID.EbonstoneBlock, "Nearest Corruption", () => WarpBiome(TileID.Ebonstone)),
                ("Crimson", ItemID.CrimstoneBlock, "Nearest Crimson", () => WarpBiome(TileID.Crimstone)),
                ("Hallow", ItemID.PearlstoneBlock, "Nearest Hallow", () => WarpBiome(TileID.Pearlstone)),
                ("Mushroom", ItemID.GlowingMushroom, "Nearest glowing mushroom biome", () => WarpBiome(TileID.MushroomGrass)),
                ("Temple", ItemID.LihzahrdBrick, "Nearest Lihzahrd Temple", () => WarpBiome(TileID.LihzahrdBrick)),
                ("Granite", ItemID.GraniteBlock, "Nearest granite cave", () => WarpBiome(TileID.Granite)),
                ("Marble", ItemID.MarbleBlock, "Nearest marble cave", () => WarpBiome(TileID.Marble)),
                ("Hive", ItemID.Hive, "Nearest bee hive", () => WarpBiome(TileID.Hive)),
            };
            for (int i = 0; i < warps.Count; i++)
                Grid(c, i, 4, 46f, new IconButton(warps[i].act, Icons.Item(warps[i].icon), warps[i].name, warps[i].name, warps[i].desc) { Horizontal = true, TextScale = 1.0f });
            return c;
        }

        private static bool Solid(int x, int y) => WorldGen.InWorld(x, y, 5) && WorldGen.SolidTile(x, y);

        private static bool Dry(int x, int y) => Framing.GetTileSafely(x, y).LiquidAmount == 0;

        // cari tempat berdiri (ruang kosong 3 tinggi dengan lantai) terdekat dari titik
        private static Point? FindStand(int cx, int cy, bool allowLiquid) {
            for (int r = 0; r <= 70; r++) {
                for (int dx = -r; dx <= r; dx++) {
                    for (int dy = -r; dy <= r; dy++) {
                        if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r)
                            continue;
                        int x = cx + dx, y = cy + dy;
                        if (!WorldGen.InWorld(x, y, 10))
                            continue;
                        if (Solid(x, y) || Solid(x, y - 1) || Solid(x, y - 2) || !Solid(x, y + 1))
                            continue;
                        if (!allowLiquid && (!Dry(x, y) || !Dry(x, y - 1)))
                            continue;
                        return new Point(x, y);
                    }
                }
            }
            return null;
        }

        private static void TeleportToTile(int x, int y) {
            Player p = Main.LocalPlayer;
            Vector2 pos = new Vector2(x * 16f + 8f - p.width / 2f, (y + 1) * 16f - p.height);
            p.Teleport(pos, 1);
            if (Main.netMode == NetmodeID.MultiplayerClient)
                NetMessage.SendData(MessageID.TeleportEntity, -1, -1, null, 0, p.whoAmI, pos.X, pos.Y, 1);
            ModContent.GetInstance<ImpalerMenuSystem>().Toggle();
        }

        private static void WarpPoint(int x, int y, bool allowLiquid) {
            Point? stand = FindStand(x, y, allowLiquid);
            if (stand.HasValue)
                TeleportToTile(stand.Value.X, stand.Value.Y);
            else
                TeleportToTile(x, y);
        }

        private static void WarpSurface(int x, bool allowLiquid) {
            int sy = -1;
            for (int y = 20; y < Main.maxTilesY - 20; y++) {
                if (Solid(x, y)) { sy = y; break; }
            }
            if (sy < 0) {
                Ui.Say("No surface found there.");
                return;
            }
            WarpPoint(x, sy - 2, allowLiquid);
        }

        private static void WarpBiome(int tileType) {
            Player p = Main.LocalPlayer;
            int px = (int)(p.Center.X / 16f), py = (int)(p.Center.Y / 16f);
            long best = long.MaxValue;
            Point? found = null;
            for (int x = 20; x < Main.maxTilesX - 20; x += 4) {
                for (int y = 40; y < Main.maxTilesY - 40; y += 4) {
                    Tile t = Framing.GetTileSafely(x, y);
                    if (!t.HasTile || t.TileType != tileType)
                        continue;
                    long d = (long)(x - px) * (x - px) + (long)(y - py) * (y - py);
                    if (d < best) {
                        best = d;
                        found = new Point(x, y);
                    }
                }
            }
            if (!found.HasValue) {
                Ui.Say("That biome was not found in this world.");
                return;
            }
            WarpPoint(found.Value.X, found.Value.Y, false);
        }

        // ================= fitur dunia dari referensi =================
        private static void RevealMap() {
            Ui.Say("Revealing the map...");
            for (int x = 0; x < Main.maxTilesX; x++)
                for (int y = 0; y < Main.maxTilesY; y++)
                    if (WorldGen.InWorld(x, y, 1))
                        Main.Map.Update(x, y, 255);
            Main.refreshMap = true;
            Ui.Say("Map revealed.");
        }

        private static void ToggleHardmode() {
            if (Main.netMode != NetmodeID.SinglePlayer) {
                Ui.Say("Singleplayer only.");
                return;
            }
            if (Main.hardMode)
                Main.hardMode = false;
            else
                WorldGen.StartHardmode();
        }

        private static void CycleDifficulty() {
            if (Main.netMode != NetmodeID.SinglePlayer) {
                Ui.Say("Singleplayer only.");
                return;
            }
            Main.GameMode = Main.GameMode >= 2 ? 0 : Main.GameMode + 1;
        }

        private static void ToggleFreeze() {
            ImpalerWorldSystem.SetFreeze(!ImpalerWorldSystem.FreezeTime);
            Ui.Say(ImpalerWorldSystem.FreezeTime ? "Time is frozen." : "Time resumes.");
        }

        // Buka semua Bestiary lewat refleksi supaya tidak bergantung pada nama API yang berubah
        private static void UnlockBestiary() {
            try {
                object tracker = typeof(Main).GetField("BestiaryTracker", BindingFlags.Public | BindingFlags.Static)?.GetValue(null)
                    ?? typeof(Main).GetProperty("BestiaryTracker", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
                if (tracker == null) {
                    Ui.Say("Bestiary not available.");
                    return;
                }
                object Part(string name) =>
                    tracker.GetType().GetField(name)?.GetValue(tracker) ?? tracker.GetType().GetProperty(name)?.GetValue(tracker);
                object kills = Part("Kills"), sights = Part("Sights"), chats = Part("Chats");
                MethodInfo setKills = kills?.GetType().GetMethod("SetKillCountDirectly");
                MethodInfo setSeen = sights?.GetType().GetMethod("SetWasSeenDirectly");
                MethodInfo setChat = chats?.GetType().GetMethod("SetWasChatWithDirectly");
                var ids = (typeof(ContentSamples).GetField("NpcBestiaryCreditIdsByNpcNetIds")?.GetValue(null)
                    ?? typeof(ContentSamples).GetProperty("NpcBestiaryCreditIdsByNpcNetIds")?.GetValue(null)) as Dictionary<int, string>;
                if (ids == null || setKills == null) {
                    Ui.Say("Bestiary unlock is not supported in this version.");
                    return;
                }
                int count = 0;
                foreach (string id in ids.Values.Distinct()) {
                    setKills.Invoke(kills, new object[] { id, 50 });
                    setSeen?.Invoke(sights, new object[] { id });
                    setChat?.Invoke(chats, new object[] { id });
                    count++;
                }
                Ui.Say("Bestiary unlocked (" + count + " entries).");
            }
            catch (Exception e) {
                Ui.Say("Bestiary unlock failed: " + e.Message);
            }
        }

        // ================= aksi dunia =================
        private static void StartInvasion(int type) {
            if (Main.netMode != NetmodeID.SinglePlayer) {
                Ui.Say("Singleplayer only.");
                return;
            }
            Main.StartInvasion(type);
        }

        private static void SetTime(bool day, double time) {
            if (Main.netMode != NetmodeID.SinglePlayer) {
                Ui.Say("Singleplayer only.");
                return;
            }
            Main.dayTime = day;
            Main.time = time;
        }

        private static void ToggleTime() => SetTime(!Main.dayTime, 0);

        private static void ToggleRain() {
            if (Main.netMode != NetmodeID.SinglePlayer) {
                Ui.Say("Singleplayer only.");
                return;
            }
            if (Main.raining) Main.StopRain(); else Main.StartRain();
        }

        private static void FullHeal() {
            Player p = Main.LocalPlayer;
            p.statLife = p.statLifeMax2;
            p.statMana = p.statManaMax2;
            for (int i = p.buffType.Length - 1; i >= 0; i--)
                if (p.buffType[i] > 0 && Main.debuff[p.buffType[i]])
                    p.DelBuff(i);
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

    // Membekukan waktu (tombol stopwatch di sidebar kanan)
    public class ImpalerWorldSystem : ModSystem
    {
        public static bool FreezeTime;
        private static double frozenTime;
        private static bool frozenDay;

        public static void SetFreeze(bool on) {
            FreezeTime = on;
            frozenTime = Main.time;
            frozenDay = Main.dayTime;
        }

        public override void PostUpdateTime() {
            if (FreezeTime && Main.netMode == NetmodeID.SinglePlayer) {
                Main.time = frozenTime;
                Main.dayTime = frozenDay;
            }
        }
    }
}
