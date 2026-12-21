// SimRig Setups - interface (WinForms, C# 5)
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SimRigSetups
{
    static class Program
    {
        public const string AppName = "SimRig Setups";
        public const string Version = "1.9.0";   // atualize junto com [assembly: AssemblyVersion] e o Changelog
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

        [STAThread]
        static void Main()
        {
            try { SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            string exeDir = AppDomain.CurrentDomain.BaseDirectory;
            Store.Init(Store.ChooseDataRoot(exeDir));
            L.Init(exeDir, Store.State.Language);
            Theme.SetAccent(Store.State.AccentColor);
            Application.Run(new MainForm());
        }
    }

    static class Theme
    {
        public static float Scale = 1f;
        public static int Px(float v) { return (int)Math.Round(v * Scale); }
        public static readonly Color Bg = Color.FromArgb(18, 19, 23);
        public static readonly Color Panel = Color.FromArgb(27, 29, 35);
        public static readonly Color Card = Color.FromArgb(36, 38, 46);
        public static readonly Color CardHover = Color.FromArgb(45, 48, 58);
        public static readonly Color Border = Color.FromArgb(58, 61, 72);
        public static readonly Color Text = Color.FromArgb(235, 236, 240);
        public static readonly Color Muted = Color.FromArgb(150, 154, 166);
        public static Color Accent = Color.FromArgb(230, 45, 45);     // cor de destaque (escolhida em Configurações)
        public static void SetAccent(string hex)
        {
            if (string.IsNullOrEmpty(hex)) return;
            try { Accent = Color.FromArgb(255, ColorTranslator.FromHtml(hex)); } catch { }
        }
        // texto legível sobre uma cor (escuro em cores claras como amarelo e ciano)
        public static Color OnColor(Color c) { return (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) / 255 > 0.62 ? Color.FromArgb(17, 17, 20) : Color.White; }
        public static Color Hover(Color c)
        {
            float t = (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) / 255 > 0.62 ? -0.12f : 0.16f;
            Func<int, int> f = v => Math.Max(0, Math.Min(255, t > 0 ? (int)(v + (255 - v) * t) : (int)(v * (1 + t))));
            return Color.FromArgb(f(c.R), f(c.G), f(c.B));
        }
        public static Color OnAccent { get { return OnColor(Accent); } }
        public static Color AccentHover { get { return Hover(Accent); } }
        public static readonly Color Green = Color.FromArgb(46, 196, 106);
        public static readonly Color Amber = Color.FromArgb(240, 170, 40);
        public static Font F(float size, FontStyle st = FontStyle.Regular) { return new Font(L.FontFamily, size, st); }

        public static Button Btn(string text, bool primary = false)
        {
            var b = new Button
            {
                Text = text, FlatStyle = FlatStyle.Flat, ForeColor = primary ? OnAccent : Text, Font = F(9.5f, primary ? FontStyle.Bold : FontStyle.Regular),
                BackColor = primary ? Accent : Card, AutoSize = true, Padding = new Padding(Px(10), Px(4), Px(10), Px(4)), Cursor = Cursors.Hand,
                Margin = new Padding(Px(4))
            };
            b.FlatAppearance.BorderColor = primary ? Accent : Border;
            b.FlatAppearance.MouseOverBackColor = primary ? AccentHover : CardHover;
            return b;
        }
        public static void Style(Form f)
        {
            f.BackColor = Bg; f.ForeColor = Text; f.Font = F(9.5f); f.AutoScaleMode = AutoScaleMode.None;
        }
    }

    // ---------- imagens / logos ----------
    static class Img
    {
        static readonly Dictionary<string, Image> cache = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);

        public static Image FromFile(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            Image im;
            string key = path + "|" + File.GetLastWriteTimeUtc(path).Ticks;
            if (cache.TryGetValue(key, out im)) return im;
            try { using (var tmp = Image.FromFile(path)) im = new Bitmap(tmp); } catch { return null; }
            cache[key] = im; return im;
        }
        public static Image Logo(string file) { return string.IsNullOrEmpty(file) ? null : FromFile(Path.Combine(Store.LogosDir, file)); }

        public static string BrandLogoPath(string brand) { return Path.Combine(Store.LogosDir, "brand_" + Store.Slug(brand) + ".png"); }

        public static Image Brand(string brand)
        {
            var im = FromFile(BrandLogoPath(brand ?? ""));      // 1) logo escolhido pelo usuário
            if (im != null) return im;
            im = Brands.FromSoftware(brand ?? "");             // 2) do software do fabricante instalado
            if (im != null) return im;
            string key = "badge|" + brand;                     // 3) selo desenhado
            if (cache.TryGetValue(key, out im)) return im;
            im = Brands.Badge(brand); cache[key] = im; return im;
        }

        public static GraphicsPath Rounded(Rectangle r, int rad)
        {
            var p = new GraphicsPath(); int d = rad * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure(); return p;
        }

        public static Icon AppIcon()
        {
            var bmp = new Bitmap(64, 64);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var p = Rounded(new Rectangle(0, 0, 63, 63), 14)) g.FillPath(new SolidBrush(Theme.Panel), p);
                using (var pen = new Pen(Theme.Accent, 7)) { g.DrawEllipse(pen, 12, 12, 40, 40); g.DrawLine(pen, 14, 34, 50, 34); g.DrawLine(pen, 32, 34, 32, 50); }
            }
            return Icon.FromHandle(bmp.GetHicon());
        }

        static readonly Dictionary<Image, bool> darkCache = new Dictionary<Image, bool>();
        // true quando os pixels visíveis do logo são majoritariamente escuros
        public static bool IsDark(Image im)
        {
            bool d;
            if (darkCache.TryGetValue(im, out d)) return d;
            var bmp = im as Bitmap; if (bmp == null) return false;
            double sum = 0; int n = 0;
            int stepX = Math.Max(1, bmp.Width / 80), stepY = Math.Max(1, bmp.Height / 40);
            for (int y = 0; y < bmp.Height; y += stepY)
                for (int x = 0; x < bmp.Width; x += stepX)
                {
                    var c = bmp.GetPixel(x, y);
                    if (c.A < 128) continue;
                    sum += (0.299 * c.R + 0.587 * c.G + 0.114 * c.B); n++;
                }
            d = n > 0 && sum / n < 70;
            darkCache[im] = d; return d;
        }

        public static void Invalidate() { cache.Clear(); darkCache.Clear(); }
    }

    // ---------- bloco do jogo (coluna esquerda) ----------
    class GameTile : Control
    {
        public GameDef Game; public bool Selected; bool hover;
        public GameTile(GameDef g)
        {
            Game = g; DoubleBuffered = true; Cursor = Cursors.Hand;
            Height = Theme.Px(96); Margin = new Padding(0, 0, 0, Theme.Px(8));
        }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.Clear(Theme.Panel);
            var r = new Rectangle(1, 1, Width - 3, Height - 3);
            using (var p = Img.Rounded(r, Theme.Px(10)))
            {
                using (var b = new SolidBrush(Selected ? Theme.CardHover : hover ? Theme.Card : Color.FromArgb(31, 33, 40))) g.FillPath(b, p);
                if (Selected) using (var pen = new Pen(Theme.Accent, Theme.Px(2))) g.DrawPath(pen, p);
            }
            var logo = Img.Logo(Game.Logo);
            var inner = Rectangle.Inflate(r, -Theme.Px(14), -Theme.Px(12));
            bool plateOn = logo != null && Img.IsDark(logo);
            if (plateOn)
            {
                inner = new Rectangle(inner.X, inner.Y, inner.Width, inner.Height - Theme.Px(10));
                // logo escuro (ex.: Assetto Corsa): placa clara atrás para dar contraste
                var plate = Rectangle.Inflate(r, -Theme.Px(6), -Theme.Px(6));
                using (var p = Img.Rounded(plate, Theme.Px(8))) using (var b = new SolidBrush(Color.FromArgb(232, 234, 238))) g.FillPath(b, p);
            }
            if (logo != null) DrawFit(g, logo, inner);
            else TextRenderer.DrawText(g, Game.Name, Theme.F(11, FontStyle.Bold), inner, Theme.Text, TextFormatFlags.WordBreak | TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
            int n = Store.Profiles(Game).Count;
            TextRenderer.DrawText(g, n == 1 ? L.T("one_setup", "1 setup") : L.F("n_setups", "{0} setups", n), Theme.F(7.5f), new Rectangle(r.X, r.Bottom - Theme.Px(18), r.Width - Theme.Px(12), Theme.Px(16)), plateOn ? Color.FromArgb(90, 94, 104) : Theme.Muted, TextFormatFlags.Right);
        }
        public static void DrawFit(Graphics g, Image im, Rectangle box)
        {
            float s = Math.Min((float)box.Width / im.Width, (float)box.Height / im.Height);
            int w = (int)(im.Width * s), h = (int)(im.Height * s);
            g.DrawImage(im, box.X + (box.Width - w) / 2, box.Y + (box.Height - h) / 2, w, h);
        }
    }

    // ---------- cartão de setup ----------
    class ProfileCard : Control
    {
        public ProfileMeta P; public bool Active; public bool ActiveModified; bool hover;
        public Rectangle LoadBtn, CopyBtn, RenameBtn, TagBtn, UpdBtn, DelBtn;
        public event EventHandler LoadClicked, CopyClicked, RenameClicked, SaveChangesClicked, UpdateClicked, DeleteClicked;
        public ToolTip Tip;
        public string Cars, CarsTip;      // carros que usam este setup no Content Manager
        public bool CmChanged;            // o preset mudou no Content Manager
        string lastTip;
        Point mouse = new Point(-1, -1);

        bool OverButton(Point pt) { return CopyBtn.Contains(pt) || RenameBtn.Contains(pt) || LoadBtn.Contains(pt) || TagBtn.Contains(pt) || UpdBtn.Contains(pt) || DelBtn.Contains(pt); }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool was = OverButton(mouse);
            mouse = e.Location;
            if (was || OverButton(mouse)) Invalidate();
            // dica conforme o botão sob o mouse
            string t = UpdBtn.Contains(mouse) ? L.T("tip_card_update", "Atualizar este setup com o que está no jogo agora (ajustes finos feitos no jogo)")
                     : DelBtn.Contains(mouse) ? L.T("tip_card_delete", "Excluir este setup (vai para a Lixeira)")
                     : TagBtn.Contains(mouse) ? L.T("tip_card_update", "Atualizar este setup com o que está no jogo agora (ajustes finos feitos no jogo)")
                     : P.Name + (string.IsNullOrEmpty(P.Notes) ? "" : "\n" + P.Notes) + (string.IsNullOrEmpty(CarsTip) ? "" : "\n\n" + CarsTip);
            if (Tip != null && t != lastTip) { Tip.SetToolTip(this, t); lastTip = t; }
        }
        public ProfileCard(ProfileMeta p)
        {
            P = p; DoubleBuffered = true; Cursor = Cursors.Hand;
            Size = new Size(Theme.Px(400), Theme.Px(160)); Margin = new Padding(Theme.Px(6));
        }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; mouse = new Point(-1, -1); Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left) return;
            if (LoadBtn.Contains(e.Location) && LoadClicked != null) LoadClicked(this, EventArgs.Empty);
            else if (CopyBtn.Contains(e.Location) && CopyClicked != null) CopyClicked(this, EventArgs.Empty);
            else if (RenameBtn.Contains(e.Location) && RenameClicked != null) RenameClicked(this, EventArgs.Empty);
            else if (UpdBtn.Contains(e.Location) && UpdateClicked != null) UpdateClicked(this, EventArgs.Empty);
            else if (DelBtn.Contains(e.Location) && DeleteClicked != null) DeleteClicked(this, EventArgs.Empty);
            else if (TagBtn.Contains(e.Location) && SaveChangesClicked != null) SaveChangesClicked(this, EventArgs.Empty);
        }
        void SmallBtn(Graphics g, Rectangle rc, string text, Color? hoverColor = null, float fontSize = 8f)
        {
            bool h = rc.Contains(mouse);
            using (var p = Img.Rounded(rc, Theme.Px(8)))
            {
                using (var b = new SolidBrush(h ? (hoverColor ?? Color.FromArgb(62, 66, 80)) : Color.FromArgb(48, 51, 61))) g.FillPath(b, p);
                using (var pen = new Pen(Theme.Border)) g.DrawPath(pen, p);
            }
            TextRenderer.DrawText(g, text, Theme.F(fontSize, FontStyle.Bold), rc, Theme.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.Clear(Theme.Bg); TagBtn = Rectangle.Empty;
            var r = new Rectangle(1, 1, Width - 3, Height - 3);
            using (var p = Img.Rounded(r, Theme.Px(12)))
            {
                using (var b = new SolidBrush(hover ? Theme.CardHover : Theme.Card)) g.FillPath(b, p);
                Color bc = Active ? (ActiveModified ? Theme.Amber : Theme.Green) : Theme.Border;
                using (var pen = new Pen(bc, Active ? Theme.Px(2) : 1)) g.DrawPath(pen, p);
            }
            int pad = Theme.Px(14), logo = Theme.Px(64);
            var lr = new Rectangle(r.X + pad, r.Y + pad, logo, logo);
            GameTile.DrawFit(g, Img.Brand(P.Brand), lr);

            // ícones no canto: atualizar com o jogo e excluir
            int ib = Theme.Px(30), ih = Theme.Px(26);
            DelBtn = new Rectangle(r.Right - pad - ib, r.Y + pad - Theme.Px(4), ib, ih);
            UpdBtn = new Rectangle(DelBtn.X - Theme.Px(6) - ib, DelBtn.Y, ib, ih);
            SmallBtn(g, UpdBtn, "⟳", Color.FromArgb(40, 90, 70), 12f);
            SmallBtn(g, DelBtn, "🗑", Color.FromArgb(110, 35, 35), 10f);

            int tx = lr.Right + Theme.Px(12), tw = r.Right - tx - pad;
            int twTitle = UpdBtn.X - Theme.Px(6) - tx;
            TextRenderer.DrawText(g, P.Name, Theme.F(10.5f, FontStyle.Bold), new Rectangle(tx, r.Y + pad - Theme.Px(2), twTitle, Theme.Px(40)), Theme.Text, TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            string line = (P.Brand ?? "") + (string.IsNullOrEmpty(P.Base) ? "" : "  ·  " + P.Base);
            TextRenderer.DrawText(g, line, Theme.F(9), new Rectangle(tx, r.Y + pad + Theme.Px(42), tw, Theme.Px(18)), Theme.Muted, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            string rimLine = (string.IsNullOrEmpty(P.Rim) ? "" : L.T("rim_prefix", "Aro:").TrimEnd() + " " + P.Rim)
                + (string.IsNullOrEmpty(Cars) ? "" : (string.IsNullOrEmpty(P.Rim) ? "" : "  ·  ") + Cars);
            if (rimLine.Length > 0)
                TextRenderer.DrawText(g, rimLine, Theme.F(9), new Rectangle(tx, r.Y + pad + Theme.Px(60), tw, Theme.Px(18)), Theme.Muted, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            string used = P.LastLoaded > DateTime.MinValue.AddYears(1) ? L.T("last_used", "Último uso:").TrimEnd() + " " + P.LastLoaded.ToString("g", L.Culture) : L.T("never_loaded", "Nunca carregado");
            TextRenderer.DrawText(g, used, Theme.F(8), new Rectangle(tx, r.Y + pad + Theme.Px(80), Theme.Px(170), Theme.Px(18)), Theme.Muted, TextFormatFlags.NoPrefix);

            CopyBtn = new Rectangle(r.X + pad, r.Bottom - Theme.Px(42), Theme.Px(84), Theme.Px(30));
            RenameBtn = new Rectangle(CopyBtn.Right + Theme.Px(8), CopyBtn.Y, Theme.Px(96), Theme.Px(30));
            SmallBtn(g, CopyBtn, L.T("card_copy", "⧉ COPIAR"));
            SmallBtn(g, RenameBtn, L.T("card_rename", "✎ RENOMEAR"));

            if (Active || CmChanged)
            {
                // o selo do setup em uso também é um botão de atualizar
                string tag = CmChanged ? L.T("tag_cm_changed", "MUDOU NO CM · ⟳") : ActiveModified ? L.T("tag_modified", "ALTERADO · 💾 SALVAR") : L.T("tag_inuse_update", "EM USO · ⟳ ATUALIZAR");
                var tf = Theme.F(7.5f, FontStyle.Bold);
                var sz = TextRenderer.MeasureText(tag, tf);
                var tr = new Rectangle(r.Right - pad - sz.Width - Theme.Px(14), r.Bottom - Theme.Px(68), sz.Width + Theme.Px(14), Theme.Px(20));
                TagBtn = tr;
                bool h = tr.Contains(mouse);
                Color c = ActiveModified || CmChanged ? (h ? Color.FromArgb(255, 200, 80) : Theme.Amber) : (h ? Color.FromArgb(90, 225, 140) : Theme.Green);
                using (var p = Img.Rounded(tr, Theme.Px(10))) using (var b = new SolidBrush(c)) g.FillPath(b, p);
                TextRenderer.DrawText(g, tag, tf, tr, Color.Black, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }

            LoadBtn = new Rectangle(r.Right - pad - Theme.Px(110), r.Bottom - Theme.Px(42), Theme.Px(110), Theme.Px(30));
            using (var p = Img.Rounded(LoadBtn, Theme.Px(8))) using (var b = new SolidBrush(LoadBtn.Contains(mouse) ? Theme.AccentHover : Theme.Accent)) g.FillPath(b, p);
            TextRenderer.DrawText(g, L.T("card_load", "CARREGAR"), Theme.F(9, FontStyle.Bold), LoadBtn, Theme.OnAccent, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    // ---------- janela principal ----------
    class MainForm : Form
    {
        FlowLayoutPanel gamesFlow, cardsFlow;
        PictureBox header; Label title, status, empty;
        ComboBox brandFilter;
        Button bImport, bUpdActive;
        Action fitToolbar;
        string cmStamp, cmNote, scrollGame, scrollActive;   // Content Manager (só leitura)
        ProfileMeta activeShown;
        GameDef current;
        ToolTip tip = new ToolTip();

        public MainForm()
        {
            using (var g = CreateGraphics()) Theme.Scale = g.DpiX / 96f;
            Theme.Style(this);
            Text = Program.AppName + " — " + L.T("app_sub", "perfis de volante por jogo");
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { Icon = Img.AppIcon(); }
            Size = new Size(Theme.Px(1240), Theme.Px(780));
            MinimumSize = new Size(Theme.Px(900), Theme.Px(560));
            StartPosition = FormStartPosition.CenterScreen;

            // coluna esquerda
            var left = new Panel { Dock = DockStyle.Left, Width = Theme.Px(250), BackColor = Theme.Panel, Padding = new Padding(Theme.Px(14)) };
            var appTitle = new Label { Text = "SIMRIG SETUPS", Dock = DockStyle.Top, Height = Theme.Px(36), Font = Theme.F(13, FontStyle.Bold), ForeColor = Theme.Text };
            var ver = new Label { Text = "v" + Program.Version + "  ·  " + L.T("whats_new", "novidades"), Dock = DockStyle.Top, Height = Theme.Px(26), Font = Theme.F(8.5f, FontStyle.Underline), ForeColor = Theme.Muted, Cursor = Cursors.Hand };
            ver.Click += (s, e) => { using (var nd = new ChangelogDialog()) nd.ShowDialog(this); };
            tip.SetToolTip(ver, L.T("tip_version", "Versão instalada. Clique para ver o que mudou em cada versão."));
            var sub = new Label { Text = L.T("games_hdr", "JOGOS"), Dock = DockStyle.Top, Height = Theme.Px(24), Font = Theme.F(8, FontStyle.Bold), ForeColor = Theme.Muted };
            gamesFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, BackColor = Theme.Panel };
            gamesFlow.Resize += (s, e) => { foreach (Control c in gamesFlow.Controls) c.Width = gamesFlow.ClientSize.Width - Theme.Px(2); };
            var gameBtns = new TableLayoutPanel { Dock = DockStyle.Bottom, Height = Theme.Px(46), ColumnCount = 2, Padding = new Padding(0, Theme.Px(6), 0, 0) };
            gameBtns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50)); gameBtns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            var addGame = Theme.Btn(L.T("btn_add", "+ Adicionar")); addGame.Dock = DockStyle.Fill; addGame.AutoSize = false; addGame.Padding = Padding.Empty; addGame.Margin = new Padding(0, 0, Theme.Px(4), 0);
            addGame.Click += (s, e) => AddGameWithScan();
            var remGame = Theme.Btn(L.T("btn_remove", "− Remover")); remGame.Dock = DockStyle.Fill; remGame.AutoSize = false; remGame.Padding = Padding.Empty; remGame.Margin = new Padding(Theme.Px(4), 0, 0, 0);
            remGame.Click += (s, e) => { if (current != null) RemoveGame(current); };
            tip.SetToolTip(addGame, L.T("tip_add", "Procura jogos numa pasta ou partição e adiciona com tudo preenchido.")); tip.SetToolTip(remGame, L.T("tip_remove", "Remove da lista o jogo selecionado. Os arquivos do jogo não são tocados."));
            gameBtns.Controls.Add(addGame, 0, 0); gameBtns.Controls.Add(remGame, 1, 0);
            // idioma: troca e reinicia o app
            var langPanel = new Panel { Dock = DockStyle.Top, Height = Theme.Px(36), Padding = new Padding(0, 0, 0, Theme.Px(8)) };
            var langBox = new ComboBox { Dock = DockStyle.Top, DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, BackColor = Theme.Card, ForeColor = Theme.Text, Font = Theme.F(9) };
            var langs = L.Available();
            foreach (var kv in langs) langBox.Items.Add(kv.Value);
            langBox.SelectedIndex = Math.Max(0, langs.FindIndex(kv => kv.Key == L.Code));
            langBox.SelectedIndexChanged += (s, e) =>
            {
                string code = langs[langBox.SelectedIndex].Key;
                if (code == L.Code) return;
                Store.State.Language = code; Store.SaveState();
                Application.Restart();
            };
            tip.SetToolTip(langBox, "Idioma · Language · Idioma · Langue · Sprache · Taal · Lingua · 言語 · 语言");
            var bSettings = Theme.Btn("⚙"); bSettings.Dock = DockStyle.Right; bSettings.AutoSize = false; bSettings.Width = Theme.Px(36); bSettings.Padding = Padding.Empty; bSettings.Margin = Padding.Empty;
            bSettings.Click += (s, e) =>
            {
                using (var d = new SettingsDialog())
                    if (d.ShowDialog(this) == DialogResult.OK && d.NeedsRestart) Application.Restart();
            };
            tip.SetToolTip(bSettings, L.T("ttl_settings", "Configurações") + " (" + L.T("set_accent", "Cor de destaque") + ")");
            var langGap = new Panel { Dock = DockStyle.Right, Width = Theme.Px(6) };
            langPanel.Controls.Add(langBox); langPanel.Controls.Add(langGap); langPanel.Controls.Add(bSettings);

            // doações voluntárias
            var donate = Theme.Btn("☕  " + L.T("btn_donate", "Apoie o projeto")); donate.Dock = DockStyle.Bottom; donate.AutoSize = false; donate.Height = Theme.Px(36);
            donate.BackColor = Color.FromArgb(60, 45, 30); donate.FlatAppearance.BorderColor = Color.FromArgb(120, 90, 50); donate.FlatAppearance.MouseOverBackColor = Color.FromArgb(85, 62, 38);
            donate.Margin = new Padding(0); donate.Click += (s, e) => { using (var d = new DonateDialog()) d.ShowDialog(this); };
            tip.SetToolTip(donate, L.T("tip_donate", "Gostou do app? Pague um café para o desenvolvedor (opcional)."));
            var gap = new Panel { Dock = DockStyle.Bottom, Height = Theme.Px(8) };

            left.Controls.Add(gamesFlow); left.Controls.Add(gameBtns); left.Controls.Add(gap); left.Controls.Add(donate);
            left.Controls.Add(sub); left.Controls.Add(langPanel); left.Controls.Add(ver); left.Controls.Add(appTitle);

            // topo direito
            var top = new Panel { Dock = DockStyle.Top, Height = Theme.Px(150), Padding = new Padding(Theme.Px(20), Theme.Px(18), Theme.Px(20), Theme.Px(6)) };
            header = new PictureBox { Dock = DockStyle.Left, Width = Theme.Px(240), SizeMode = PictureBoxSizeMode.Zoom };
            var info = new Panel { Dock = DockStyle.Fill, Padding = new Padding(Theme.Px(20), 0, 0, 0) };
            title = new Label { Dock = DockStyle.Top, Height = Theme.Px(44), Font = Theme.F(20, FontStyle.Bold), ForeColor = Theme.Text, AutoEllipsis = true };
            status = new Label { Dock = DockStyle.Top, Height = Theme.Px(44), Font = Theme.F(10), ForeColor = Theme.Muted, AutoEllipsis = true };
            var tb = new FlowLayoutPanel { Dock = DockStyle.Top, Height = Theme.Px(46), WrapContents = false };
            var bSave = Theme.Btn(L.T("btn_save", "💾  Salvar setup atual"), true); bSave.Click += (s, e) => SaveCurrent();
            var bBackup = Theme.Btn(L.T("btn_backups", "⟲  Backups")); bBackup.Click += (s, e) => RestoreBackup();
            var bGame = Theme.Btn(L.T("btn_config", "⚙  Configurar jogo")); bGame.Click += (s, e) => EditGame(current);
            var bFolder = Theme.Btn("📂"); bFolder.Click += (s, e) => { if (current != null) { Directory.CreateDirectory(Store.GameProfilesDir(current)); Process.Start("explorer.exe", "\"" + Store.GameProfilesDir(current) + "\""); } };
            tip.SetToolTip(bSave, L.T("tip_save", "Configure os controles no jogo, feche o jogo e clique aqui para guardar como um setup."));
            tip.SetToolTip(bBackup, L.T("tip_backups", "Antes de cada carregamento o app guarda uma cópia do que estava no jogo."));
            tip.SetToolTip(bFolder, L.T("tip_folder", "Abrir a pasta onde os setups deste jogo ficam guardados.")); tip.SetToolTip(bGame, L.T("tip_config", "Quais arquivos do jogo formam um setup, logo e nome do processo."));
            bImport = Theme.Btn(L.T("btn_import", "⇩  Importar do jogo")); bImport.Click += (s, e) => ImportExisting();
            tip.SetToolTip(bImport, L.T("tip_import", "Copia para o app os perfis que você já salvou no próprio jogo / Content Manager.\nPode clicar de novo depois: só os novos são importados."));
            bUpdActive = Theme.Btn(L.T("btn_update_active", "⟳  Atualizar setup em uso"));
            bUpdActive.Click += (s, e) =>
            {
                if (activeShown == null) { MessageBox.Show(this, L.T("msg_no_active", "Nenhum setup está em uso neste jogo no momento. Carregue ou salve um setup primeiro."), Program.AppName, MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
                OverwriteFromGame(activeShown);
            };
            tip.SetToolTip(bUpdActive, L.T("tip_update_active", "Grava no setup em uso os ajustes que você fez no jogo (feche o jogo antes)."));
            tb.Controls.AddRange(new Control[] { bSave, bUpdActive, bImport, bBackup, bGame, bFolder });
            // idiomas com textos longos: diminui a fonte dos botões até caberem na largura disponível
            fitToolbar = () =>
            {
                if (tb.ClientSize.Width <= 0) return;
                float size = 9.5f;
                foreach (Control c in tb.Controls) { var b = c as Button; if (b != null) b.AutoSizeMode = AutoSizeMode.GrowAndShrink; c.Font = Theme.F(size, c == bSave ? FontStyle.Bold : FontStyle.Regular); }
                while (true)
                {
                    int need = 0;
                    foreach (Control c in tb.Controls) if (c.Visible) need += c.PreferredSize.Width + c.Margin.Horizontal;
                    if (need <= tb.ClientSize.Width || size <= 7f) break;
                    size -= 0.5f;
                    foreach (Control c in tb.Controls) c.Font = Theme.F(size, c == bSave ? FontStyle.Bold : FontStyle.Regular);
                }
            };
            tb.Resize += (s, e) => fitToolbar();
            Shown += (s, e) => fitToolbar();
            Shown += (s, e) =>
            {
                foreach (var fx in Store.PathFixes)
                {
                    var parts = fx.Split('|');
                    MessageBox.Show(this, L.F("msg_path_fixed", "{0} passou a gravar os controles em outra pasta (atualização do jogo).\n\nO app foi ajustado para:\n{1}\n\nSe algum setup aparecer como ALTERADO, abra o jogo, confira os controles, feche e clique em SALVAR no cartão.", parts[0], parts[1]),
                        L.T("cap_attention", "Atenção"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                Store.PathFixes.Clear();
            };
            info.Controls.Add(tb); info.Controls.Add(status); info.Controls.Add(title);
            top.Controls.Add(info); top.Controls.Add(header);

            var filterBar = new Panel { Dock = DockStyle.Top, Height = Theme.Px(40), Padding = new Padding(Theme.Px(24), Theme.Px(6), Theme.Px(20), 0) };
            var fl = new Label { Text = L.T("lbl_brand", "Marca:"), AutoSize = true, ForeColor = Theme.Muted, Location = new Point(Theme.Px(24), Theme.Px(12)) };
            brandFilter = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(Theme.Px(80), Theme.Px(8)), Width = Theme.Px(200), FlatStyle = FlatStyle.Flat, BackColor = Theme.Card, ForeColor = Theme.Text };
            brandFilter.SelectedIndexChanged += (s, e) => RefreshCards();
            var hint = new Label { Text = L.T("hint_cards", "Clique em CARREGAR com o jogo fechado  ·  botão direito no cartão para mais opções"), AutoSize = true, ForeColor = Theme.Muted, Font = Theme.F(8.5f), Location = new Point(Theme.Px(300), Theme.Px(12)) };
            filterBar.Controls.AddRange(new Control[] { fl, brandFilter, hint });

            cardsFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(Theme.Px(18), Theme.Px(6), Theme.Px(18), Theme.Px(18)), BackColor = Theme.Bg };
            empty = new Label { AutoSize = false, Size = new Size(Theme.Px(700), Theme.Px(120)), ForeColor = Theme.Muted, Font = Theme.F(11),
                Text = L.T("empty_cards", "Nenhum setup salvo para este jogo ainda.\n\n1) Abra o jogo e mapeie os controles para o volante que está usando.\n2) Feche o jogo.\n3) Clique em “Salvar setup atual”.") };

            var right = new Panel { Dock = DockStyle.Fill };
            right.Controls.Add(cardsFlow); right.Controls.Add(filterBar); right.Controls.Add(top);
            Controls.Add(right); Controls.Add(left);

            var timer = new Timer { Interval = 3000 };
            timer.Tick += (s, e) =>
            {
                // mudou algo no Content Manager: o painel acompanha sozinho
                if (current != null && CanFocus && MouseButtons == MouseButtons.None && Cm.Applies(current) && Cm.Stamp(current) != cmStamp) RefreshCards();
                else UpdateStatus();
            };
            timer.Start();
            Activated += (s, e) => { if (current != null) RefreshCards(); };

            BuildGames();
        }

        void BuildGames()
        {
            gamesFlow.SuspendLayout();
            gamesFlow.Controls.Clear();
            foreach (var g in Store.Games)
            {
                var t = new GameTile(g) { Width = gamesFlow.ClientSize.Width - Theme.Px(2) };
                var gg = g;
                t.Click += (s, e) => SelectGame(gg);
                var cm = new ContextMenuStrip();
                cm.Items.Add(L.T("m_edit_game", "Editar jogo / arquivos…"), null, (s, e) => EditGame(gg));
                cm.Items.Add(L.T("m_remove_game", "Remover jogo da lista"), null, (s, e) => RemoveGame(gg));
                t.ContextMenuStrip = cm;
                tip.SetToolTip(t, g.Name);
                gamesFlow.Controls.Add(t);
            }
            gamesFlow.ResumeLayout();
            var pick = Store.Games.FirstOrDefault(x => current != null && x.Id == current.Id)
                       ?? Store.Games.FirstOrDefault(x => x.Id == Store.State.LastGame) ?? Store.Games.FirstOrDefault();
            if (pick != null) SelectGame(pick); else { current = null; title.Text = L.T("add_a_game", "Adicione um jogo"); RefreshCards(); }
        }

        void SelectGame(GameDef g)
        {
            current = g;
            Store.State.LastGame = g.Id; Store.SaveState();
            foreach (GameTile t in gamesFlow.Controls) { t.Selected = t.Game == g; t.Invalidate(); }
            title.Text = g.Name;
            header.Image = Img.Logo(g.Header) ?? Img.Logo(g.Logo);
            bImport.Visible = !string.IsNullOrEmpty(g.ImportDir);
            if (fitToolbar != null) fitToolbar();
            RefreshBrandFilter();
            RefreshCards();
        }

        void RefreshBrandFilter()
        {
            string sel = brandFilter.SelectedItem as string;
            brandFilter.Items.Clear();
            brandFilter.Items.Add(L.T("all_brands", "Todas"));
            if (current != null) foreach (var b in Store.Profiles(current).Select(p => p.Brand ?? "").Distinct()) if (b != "") brandFilter.Items.Add(b);
            brandFilter.SelectedItem = (sel != null && brandFilter.Items.Contains(sel)) ? sel : L.T("all_brands", "Todas");
        }

        void RefreshCards()
        {
            cardsFlow.SuspendLayout();
            foreach (Control c in cardsFlow.Controls.Cast<Control>().ToList()) { if (c != empty) c.Dispose(); }
            cardsFlow.Controls.Clear();
            if (current == null) { cardsFlow.ResumeLayout(); return; }
            var all = Store.Profiles(current);
            string bf = brandFilter.SelectedItem as string;
            var list = all.Where(p => bf == null || bf == L.T("all_brands", "Todas") || string.Equals(p.Brand, bf, StringComparison.OrdinalIgnoreCase)).ToList();

            string curSig = null;
            try { curSig = Store.CurrentSignature(current); } catch { }
            string activeFolder = Store.ActiveFolderName(current);
            bool cmChanged = false; string cmPreset = null;
            try { cmPreset = Store.CmPresetName(current, out cmChanged); } catch { }
            // ---- qual cartão está "em uso"? ----
            var sigs = new Dictionary<ProfileMeta, string>();
            foreach (var p in all) { try { sigs[p] = Store.ProfileSignature(current, p); } catch { sigs[p] = null; } }
            var appActive = all.FirstOrDefault(p => string.Equals(Path.GetFileName(p.Folder), activeFolder, StringComparison.OrdinalIgnoreCase));
            var matches = all.Where(p => curSig != null && sigs[p] == curSig).ToList();
            var activeSet = new HashSet<ProfileMeta>(); bool modified = false;
            // Assetto Corsa: o preset que o Content Manager vai usar no carro selecionado vale mais que o controls.ini
            var cm = Cm.Read(current); cmStamp = Cm.Stamp(current); cmNote = null;
            var links = new Dictionary<ProfileMeta, string>();
            if (cm != null)
                foreach (var p in all)
                {
                    string pr = Cm.PresetPath(current, p); if (pr == null) continue;
                    links[p] = pr;
                    DateTime used;
                    if (cm.LastUsed.TryGetValue(pr, out used) && used > p.LastLoaded.AddMinutes(1)) { p.LastLoaded = used; try { Store.SaveMeta(p); } catch { } }
                }
            if (cm != null && cm.CarPreset != null)
            {
                foreach (var kv in links) if (string.Equals(kv.Value, cm.CarPreset, StringComparison.OrdinalIgnoreCase)) activeSet.Add(kv.Key);
                string pn = Path.GetFileNameWithoutExtension(cm.CarPreset);
                cmNote = activeSet.Count > 0 ? L.F("st_cm_car", "Content Manager: {0} usa “{1}”", Cm.CarName(cm.CarId), activeSet.First().Name)
                    : L.F("st_cm_missing", "Content Manager: {0} usa “{1}”, que ainda não está no app (clique em “Importar do jogo”)", Cm.CarName(cm.CarId), pn);
            }
            else if (matches.Count > 0)
            {
                // arquivos idênticos (ex.: cópia recém-criada): prefere o último carregado pelo app
                if (appActive != null && matches.Contains(appActive)) activeSet.Add(appActive);
                else foreach (var m in matches) activeSet.Add(m);
            }
            else
            {
                string appCm = null; try { if (appActive != null) appCm = Store.CmPresetOfProfile(current, appActive); } catch { }
                bool trustApp = appActive != null && (cmPreset == null || string.Equals(appCm, cmPreset, StringComparison.OrdinalIgnoreCase));
                if (trustApp) { activeSet.Add(appActive); modified = true; }
                else if (cmPreset != null)
                {
                    // perfil escolhido no Content Manager depois do último uso do app
                    foreach (var p in all)
                        if (string.Equals(p.Name, cmPreset, StringComparison.OrdinalIgnoreCase)
                            || (p.Notes ?? "").EndsWith("\\" + cmPreset + ".ini", StringComparison.OrdinalIgnoreCase)) activeSet.Add(p);
                    modified = cmChanged;
                }
            }
            // setup "em uso" mostrado no painel (usado pelo botão "Atualizar setup em uso")
            activeShown = activeSet.Count == 1 ? activeSet.First() : cmNote != null ? null : appActive;
            var scroll = cardsFlow.AutoScrollPosition;
            if (bUpdActive != null) bUpdActive.Enabled = activeShown != null;
            foreach (var p in list)
            {
                var card = new ProfileCard(p);
                card.Active = activeSet.Contains(p);
                card.ActiveModified = card.Active && modified;
                var pp = p;
                card.Tip = tip;
                string link; List<string> cars;
                if (links.TryGetValue(p, out link))
                {
                    card.CmChanged = Cm.ChangedInCm(current, p);
                    if (cm.CarsByPreset.TryGetValue(link, out cars))
                    {
                        card.Cars = card.Active && cm.CarPreset != null ? Cm.CarName(cm.CarId) : L.F("cm_cars", "carros no CM: {0}", cars.Count);
                        card.CarsTip = L.T("cm_cars_tip", "Carros que usam este setup no Content Manager:") + "\n• "
                            + string.Join("\n• ", cars.Take(12).Select(Cm.CarName).OrderBy(x => x)) + (cars.Count > 12 ? "\n… +" + (cars.Count - 12) : "");
                    }
                    if (card.Active && card.CmChanged) card.ActiveModified = true;
                }
                card.SaveChangesClicked += (s, e) => OverwriteFromGame(pp);
                card.UpdateClicked += (s, e) => OverwriteFromGame(pp);
                card.DeleteClicked += (s, e) => DeleteProfile(pp);
                card.LoadClicked += (s, e) => LoadProfile(pp);
                card.CopyClicked += (s, e) => DuplicateProfile(pp);
                card.RenameClicked += (s, e) => EditProfile(pp);
                card.ContextMenuStrip = CardMenu(pp);
                tip.SetToolTip(card, string.IsNullOrEmpty(p.Notes) ? p.Name : p.Name + "\n" + p.Notes);
                cardsFlow.Controls.Add(card);
            }
            if (list.Count == 0) cardsFlow.Controls.Add(empty);
            cardsFlow.ResumeLayout();
            if (scrollGame == current.Id) cardsFlow.AutoScrollPosition = new Point(-scroll.X, -scroll.Y);
            scrollGame = current.Id;
            // o setup em uso mudou (ex.: outro carro no Content Manager): mostra o cartão dele
            string act = current.Id + "|" + (activeShown == null ? "" : activeShown.Folder);
            if (act != scrollActive)
            {
                scrollActive = act;
                var ac = cardsFlow.Controls.OfType<ProfileCard>().FirstOrDefault(c => c.Active);
                if (ac != null) cardsFlow.ScrollControlIntoView(ac);
            }
            foreach (GameTile t in gamesFlow.Controls) t.Invalidate();
            UpdateStatus();
        }

        ContextMenuStrip CardMenu(ProfileMeta p)
        {
            var cm = new ContextMenuStrip();
            cm.Items.Add(L.T("m_load", "Carregar este setup no jogo"), null, (s, e) => LoadProfile(p));
            cm.Items.Add(L.T("m_update", "Atualizar com o setup atual do jogo"), null, (s, e) => OverwriteFromGame(p));
            cm.Items.Add(new ToolStripSeparator());
            cm.Items.Add(L.T("m_rename", "Renomear / editar marca, base e aro…"), null, (s, e) => EditProfile(p));
            cm.Items.Add(L.T("m_copy", "Copiar (duplicar com outro nome)…"), null, (s, e) => DuplicateProfile(p));
            cm.Items.Add(L.F("m_change_logo", "Trocar logo da marca “{0}”…", p.Brand), null, (s, e) => { if (ChangeBrandLogo(p.Brand)) RefreshCards(); });
            cm.Items.Add(L.T("m_open_folder", "Abrir pasta do setup"), null, (s, e) => Process.Start("explorer.exe", "\"" + p.Folder + "\""));
            cm.Items.Add(new ToolStripSeparator());
            cm.Items.Add(L.T("m_delete", "Excluir setup"), null, (s, e) => DeleteProfile(p));
            return cm;
        }

        void UpdateStatus()
        {
            if (current == null) { status.Text = ""; return; }
            var run = Store.RunningProcesses(current);
            if (run.Count > 0)
            {
                status.ForeColor = Theme.Amber;
                status.Text = L.F("st_running", "⚠ {0} está aberto. Feche o jogo antes de carregar um setup (ele regrava os controles ao sair).", current.Name);
                return;
            }
            int missing = current.Files.Count(f => !File.Exists(f));
            string act = Store.ActiveFolderName(current);
            var activeP = act == null ? null : Store.Profiles(current).FirstOrDefault(p => string.Equals(Path.GetFileName(p.Folder), act, StringComparison.OrdinalIgnoreCase));
            status.ForeColor = Theme.Muted;
            status.Text = (cmNote != null ? cmNote : activeP != null ? L.F("st_last", "Último setup aplicado/salvo: {0}", activeP.Name) : L.T("st_none", "Nenhum setup aplicado por este app ainda."))
                + "   ·   " + (missing > 0 ? L.F("st_missing", "{0} arquivo(s) de controle ainda não existem (rode o jogo uma vez).", missing) : L.T("st_ready", "Jogo fechado, pronto para carregar."));
        }

        bool EnsureClosed(string action)
        {
            var run = Store.RunningProcesses(current);
            if (run.Count == 0) return true;
            MessageBox.Show(this, L.F("msg_close_game", "{0} está aberto.\n\nFeche o jogo antes de {1}: ele grava os controles ao sair e desfaria a troca.", current.Name, action),
                L.T("cap_running", "Jogo em execução"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        void LoadProfile(ProfileMeta p)
        {
            if (current == null || !EnsureClosed(L.T("act_load", "carregar um setup"))) return;
            if (Store.StoredCount(current, p) == 0)
            {
                Err(L.F("err_empty_profile", "O setup “{0}” está vazio: não há arquivos de controle guardados nele.\n\nAjuste os controles no jogo, feche o jogo e clique em ⟳ (ou SALVAR) neste cartão para guardá-los.", p.Name));
                return;
            }
            try
            {
                int n = Store.LoadProfile(current, p);
                RefreshCards();
                if (!Store.GameMatches(current, p)) { Err(L.F("err_verify", "Não foi possível confirmar a gravação de “{0}”.\n\nFeche o jogo e programas que usem a pasta (OneDrive, antivírus) e tente de novo.", p.Name)); return; }
                status.ForeColor = Theme.Green;
                status.Text = L.F("st_loaded", "✔ “{0}” carregado ({1} arquivo(s)). Backup do anterior guardado. Pode abrir o jogo.", p.Name, n);
                var cm = Cm.Read(current);
                if (cm != null && cm.CarPreset != null && !string.Equals(cm.CarPreset, Cm.PresetPath(current, p), StringComparison.OrdinalIgnoreCase))
                    MessageBox.Show(this, L.F("msg_cm_override", "“{0}” foi carregado no jogo e vale para os carros sem controle específico.\n\nMas no Content Manager o carro {1} está com “{2}” fixo, e é esse que será usado com ele. Para trocar, escolha outro em “Controles específicos do carro” no Content Manager.", p.Name, Cm.CarName(cm.CarId), Path.GetFileNameWithoutExtension(cm.CarPreset)),
                        L.T("cap_attention", "Atenção"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (UnauthorizedAccessException ex) { Err(L.T("err_perm", "Sem permissão para gravar nos arquivos do jogo.") + "\n\n" + ex.Message); }
            catch (Exception ex) { Err(ex.Message); }
        }

        void SaveCurrent()
        {
            if (current == null) return;
            if (current.Files.Count == 0) { EditGame(current); return; }
            if (current.Files.All(f => !File.Exists(f))) { Err(L.F("err_no_files", "Nenhum arquivo de controle encontrado para {0}.\nAbra o jogo e configure os controles uma vez, ou ajuste os arquivos em “Configurar jogo”.", current.Name)); return; }
            if (Store.RunningProcesses(current).Count > 0 &&
                MessageBox.Show(this, L.F("msg_save_running", "{0} ainda está aberto e pode não ter gravado as últimas alterações dos controles.\n\nO ideal é fechar o jogo antes. Salvar mesmo assim?", current.Name), L.T("cap_running", "Jogo em execução"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            var meta = new ProfileMeta();
            using (var d = new ProfileDialog(meta, L.F("ttl_save", "Salvar setup atual — {0}", current.Name)))
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
            }
            try
            {
                List<string> missing;
                Store.CreateProfile(current, meta, out missing);
                RefreshBrandFilter(); RefreshCards();
                if (missing.Count > 0) MessageBox.Show(this, L.T("msg_saved_missing", "Setup salvo, mas estes arquivos não existiam e ficaram de fora:") + "\n\n" + string.Join("\n", missing), L.T("cap_attention", "Atenção"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) { Err(ex.Message); }
        }

        void ImportExisting()
        {
            if (current == null) return;
            if (string.IsNullOrEmpty(current.ImportDir) || !Directory.Exists(current.ImportDir))
            { Err(L.F("err_import_dir", "A pasta de perfis deste jogo não foi encontrada:\n{0}\n\nAjuste em “Configurar jogo”.", current.ImportDir)); return; }
            try
            {
                var r = Store.ImportExisting(current);
                RefreshBrandFilter(); RefreshCards();
                string msg = r.Imported.Count == 0 ? L.T("imp_none", "Nenhum perfil novo para importar.")
                    : L.F("imp_done", "{0} perfil(is) importado(s):", r.Imported.Count) + "\n\n• " + string.Join("\n• ", r.Imported);
                if (r.Skipped.Count > 0) msg += "\n\n" + L.F("imp_skipped", "{0} já existiam no app e foram mantidos.", r.Skipped.Count);
                msg += "\n\n" + L.F("imp_note", "Marca, base e aro foram deduzidos pelo nome: confira com botão direito > Renomear.\nOs originais em {0} não foram alterados.", current.ImportDir);
                MessageBox.Show(this, msg, L.F("ttl_import", "Importar perfis — {0}", current.Name), MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) { Err(ex.Message); }
        }

        void OverwriteFromGame(ProfileMeta p)
        {
            string preset = null;
            try { preset = Cm.UpdateSource(current, p); } catch { }
            if (preset != null)
            {
                if (MessageBox.Show(this, L.F("msg_update_cm", "Atualizar “{0}” com a versão salva no Content Manager?\n\nO Content Manager não é alterado.", p.Name), L.T("cap_save_changes", "Salvar ajustes"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                try
                {
                    bool ok = Store.UpdateProfileFromPreset(current, p, preset); RefreshCards();
                    if (!ok) { Err(L.F("err_verify", "Não foi possível confirmar a gravação de “{0}”.\n\nFeche o jogo e programas que usem a pasta (OneDrive, antivírus) e tente de novo.", p.Name)); return; }
                    status.ForeColor = Theme.Green;
                    status.Text = L.F("st_updated", "✔ “{0}” atualizado com o setup atual do jogo e pronto no painel.", p.Name);
                }
                catch (Exception ex) { Err(ex.Message); }
                return;
            }
            if (MessageBox.Show(this, L.F("msg_overwrite", "Salvar em “{0}” o setup que está no jogo agora (com os ajustes que você fez)?", p.Name), L.T("cap_save_changes", "Salvar ajustes"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            if (Store.RunningProcesses(current).Count > 0 &&
                MessageBox.Show(this, L.T("msg_running_continue", "O jogo está aberto e pode não ter gravado as últimas alterações. Continuar?"), L.T("cap_running", "Jogo em execução"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            try
            {
                Store.UpdateProfileFromGame(current, p); RefreshCards();
                if (!Store.GameMatches(current, p)) { Err(L.F("err_verify", "Não foi possível confirmar a gravação de “{0}”.\n\nFeche o jogo e programas que usem a pasta (OneDrive, antivírus) e tente de novo.", p.Name)); return; }
                status.ForeColor = Theme.Green;
                status.Text = L.F("st_updated", "✔ “{0}” atualizado com o setup atual do jogo e pronto no painel.", p.Name);
            }
            catch (Exception ex) { Err(ex.Message); }
        }

        void EditProfile(ProfileMeta p)
        {
            using (var d = new ProfileDialog(p, L.T("ttl_rename", "Renomear / editar setup"))) { if (d.ShowDialog(this) != DialogResult.OK) return; }
            p.Updated = DateTime.Now; Store.SaveMeta(p);
            try { Store.RenameFolderToName(current, p); }
            catch (Exception ex) { Err(L.T("err_rename_folder", "O nome foi trocado, mas a pasta não pôde ser renomeada (está aberta em outro programa?).") + "\n\n" + ex.Message); }
            RefreshBrandFilter(); RefreshCards();
        }

        void DuplicateProfile(ProfileMeta p)
        {
            // a cópia não herda a marca "Importado de" (senão o app a confundiria com o perfil original do jogo)
            string notes = (p.Notes ?? "").StartsWith("Importado de:") ? L.T("copy_of", "Cópia de:").TrimEnd() + " " + p.Name : p.Notes;
            var copy = new ProfileMeta { Name = p.Name + L.T("copy_suffix", " (cópia)"), Brand = p.Brand, Base = p.Base, Rim = p.Rim, Notes = notes };
            using (var d = new ProfileDialog(copy, L.T("ttl_copy", "Copiar setup — dê um nome à cópia"))) { if (d.ShowDialog(this) != DialogResult.OK) return; }
            var m = Store.Duplicate(current, p, copy.Name);
            m.Brand = copy.Brand; m.Base = copy.Base; m.Rim = copy.Rim; m.Notes = copy.Notes; Store.SaveMeta(m);
            RefreshBrandFilter(); RefreshCards();
            if (MessageBox.Show(this, L.F("msg_copy_done", "Cópia “{0}” criada.\n\nCarregar a cópia no jogo agora, para você ajustar os controles a partir dela?\n\nDepois de ajustar e fechar o jogo, clique em “ALTERADO · SALVAR” no cartão da cópia. O setup original não muda.", m.Name), L.T("cap_copy", "Copiar setup"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                LoadProfile(m);
        }

        void DeleteProfile(ProfileMeta p)
        {
            if (MessageBox.Show(this, L.F("msg_delete", "Excluir o setup “{0}”?\n\nIsto apaga só a cópia guardada pelo app (vai para a Lixeira); os arquivos do jogo não mudam.", p.Name), L.T("m_delete", "Excluir setup"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            try
            {
                Microsoft.VisualBasic.FileIO.FileSystem.DeleteDirectory(p.Folder, Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs, Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
                RefreshBrandFilter(); RefreshCards();
            }
            catch (Exception ex) { Err(ex.Message); }
        }

        void RestoreBackup()
        {
            if (current == null) return;
            var list = Store.Backups(current);
            if (list.Count == 0) { MessageBox.Show(this, L.F("msg_no_backups", "Ainda não há backups para {0}.\nEles são criados automaticamente a cada carregamento.", current.Name), "Backups"); return; }
            using (var d = new BackupDialog(list))
            {
                if (d.ShowDialog(this) != DialogResult.OK || d.Chosen == null) return;
                if (!EnsureClosed(L.T("act_restore", "restaurar um backup"))) return;
                try
                {
                    Store.Backup(current, "antes de restaurar");
                    Store.ApplyFiles(current, d.Chosen);
                    Store.SetActive(current, null);
                    RefreshCards();
                    status.ForeColor = Theme.Green; status.Text = L.F("st_restored", "✔ Backup restaurado: {0}", Path.GetFileName(d.Chosen));
                }
                catch (Exception ex) { Err(ex.Message); }
            }
        }

        void AddGameWithScan()
        {
            GameDef chosen = null; bool manual = false;
            using (var d = new ScanDialog())
            {
                var r = d.ShowDialog(this);
                if (r == DialogResult.Retry) manual = true;
                else if (r != DialogResult.OK || d.Result == null) return;
                chosen = d.Result;
            }
            if (manual) { EditGame(null); return; }
            using (var gd = new GameDialog(chosen, L.T("ttl_add_confirm", "Adicionar jogo — confira e salve"))) { if (gd.ShowDialog(this) != DialogResult.OK) return; }
            Store.Games.Add(chosen); current = chosen;
            Store.SaveGames(); Img.Invalidate(); BuildGames();
            if (!string.IsNullOrEmpty(chosen.ImportDir) && Directory.Exists(chosen.ImportDir) &&
                MessageBox.Show(this, L.F("msg_import_now", "{0} já tem perfis salvos pelo próprio jogo. Importar agora?", chosen.Name), L.T("cap_import", "Importar perfis"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                ImportExisting();
        }

        void EditGame(GameDef g)
        {
            bool isNew = g == null;
            var target = g ?? new GameDef();
            using (var d = new GameDialog(target)) { if (d.ShowDialog(this) != DialogResult.OK) return; }
            if (isNew) { target.Id = Store.NewGameId(target.Name); Store.Games.Add(target); current = target; }
            Store.SaveGames(); Img.Invalidate(); BuildGames();
        }

        void RemoveGame(GameDef g)
        {
            int n = Store.Profiles(g).Count;
            bool deleteSetups;
            using (var d = new RemoveGameDialog(g, n))
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                deleteSetups = d.DeleteSetups;
            }
            try { Store.RemoveGame(g, deleteSetups); }
            catch (Exception ex) { Err(L.T("err_remove_partial", "O jogo saiu da lista, mas nem tudo pôde ser apagado:") + "\n\n" + ex.Message); }
            if (current == g) current = null;
            BuildGames();
            status.ForeColor = Theme.Green;
            status.Text = deleteSetups ? L.F("st_removed_del", "✔ {0} removido (setups enviados para a Lixeira).", g.Name) : L.F("st_removed_keep", "✔ {0} removido. Os setups ficaram guardados: voltam se você adicionar o jogo de novo.", g.Name);
        }
        public static bool ChangeBrandLogo(string brand)
        {
            if (string.IsNullOrWhiteSpace(brand)) return false;
            using (var ofd = new OpenFileDialog { Title = L.F("ttl_brand_logo", "Escolha o logo da marca {0}", brand), Filter = L.T("flt_images", "Imagens") + "|*.png;*.jpg;*.jpeg;*.bmp;*.ico;*.gif" })
            {
                if (ofd.ShowDialog() != DialogResult.OK) return false;
                using (var im = Image.FromFile(ofd.FileName)) using (var bmp = new Bitmap(im)) bmp.Save(Img.BrandLogoPath(brand), System.Drawing.Imaging.ImageFormat.Png);
                Img.Invalidate();
                return true;
            }
        }

        void Err(string msg) { MessageBox.Show(this, msg, Program.AppName, MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    // ---------- base para diálogos ----------
    class DialogBase : Form
    {
        protected TableLayoutPanel grid;
        protected FlowLayoutPanel buttons;
        public DialogBase(string title, int w)
        {
            Theme.Style(this);
            Text = title; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Padding = new Padding(Theme.Px(16));
            ClientSize = new Size(Theme.Px(w), Theme.Px(300));
            grid = new TableLayoutPanel { ColumnCount = 2, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Dock = DockStyle.Top };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(0, Theme.Px(12), 0, 0) };
            Controls.Add(buttons); Controls.Add(grid);   // o último adicionado acopla primeiro (grade em cima)
        }
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            PerformLayout();
            ClientSize = new Size(ClientSize.Width, grid.Height + buttons.Height + Padding.Vertical);
        }
        protected T Row<T>(string label, T c) where T : Control
        {
            grid.Controls.Add(new Label { Text = label, AutoSize = true, ForeColor = Theme.Muted, Margin = new Padding(0, Theme.Px(8), Theme.Px(12), 0) });
            c.Dock = DockStyle.Fill; c.Margin = new Padding(Theme.Px(2), Theme.Px(4), 0, Theme.Px(4));
            c.BackColor = Theme.Card; c.ForeColor = Theme.Text;
            grid.Controls.Add(c);
            return c;
        }
        protected void OkCancel(string ok, Func<bool> validate)
        {
            var bOk = Theme.Btn(ok, true); var bCancel = Theme.Btn(L.T("btn_cancel", "Cancelar"));
            bOk.Click += (s, e) => { if (validate()) { DialogResult = DialogResult.OK; Close(); } };
            bCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
            buttons.Controls.Add(bOk); buttons.Controls.Add(bCancel);
            AcceptButton = bOk; CancelButton = bCancel;
        }
        protected static ComboBox Combo(IEnumerable<string> items, string value)
        {
            var c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDown, FlatStyle = FlatStyle.Flat, AutoCompleteMode = AutoCompleteMode.SuggestAppend, AutoCompleteSource = AutoCompleteSource.ListItems };
            foreach (var i in items) c.Items.Add(i);
            c.Text = value ?? "";
            return c;
        }
    }

    class ProfileDialog : DialogBase
    {
        public ProfileDialog(ProfileMeta m, string title) : base(title, 560)
        {
            var brands = Store.DefaultBrands.Concat(Store.KnownValues(p => p.Brand)).Distinct(StringComparer.OrdinalIgnoreCase);
            var bases = new[] { "T818", "T-GT II", "T300 RS", "R16 Ultra", "R12", "R9", "R5", "R21 Ultra" }.Concat(Store.KnownValues(p => p.Base)).Distinct(StringComparer.OrdinalIgnoreCase);
            var rims = new[] { "SF1000", "Hypercar", "488 GT3", "Formula Wheel Add-On", "KS Pro", "CS Pro", "GS V2P", "FSR2", "RS V2", "ES" }.Concat(Store.KnownValues(p => p.Rim)).Distinct(StringComparer.OrdinalIgnoreCase);

            var cBrand = Row(L.T("f_brand", "Marca"), Combo(brands, m.Brand));
            var cBase = Row(L.T("f_base", "Base"), Combo(bases, m.Base));
            var cRim = Row(L.T("f_rim", "Aro / volante"), Combo(rims, m.Rim));
            var tName = Row(L.T("f_setup_name", "Nome do setup"), new TextBox { Text = m.Name ?? "", BorderStyle = BorderStyle.FixedSingle });
            var tNotes = Row(L.T("f_notes", "Observações"), new TextBox { Text = m.Notes ?? "", Multiline = true, Height = Theme.Px(60), BorderStyle = BorderStyle.FixedSingle });

            var logoRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
            var pic = new PictureBox { Size = new Size(Theme.Px(48), Theme.Px(48)), SizeMode = PictureBoxSizeMode.Zoom };
            var bLogo = Theme.Btn(L.T("btn_change_logo", "Trocar logo da marca…"));
            logoRow.Controls.Add(pic); logoRow.Controls.Add(bLogo);
            Row(L.T("f_logo", "Logo"), logoRow).BackColor = Theme.Bg;
            Action upd = () => pic.Image = Img.Brand(cBrand.Text);
            upd();
            cBrand.TextChanged += (s, e) => upd();
            bLogo.Click += (s, e) => { if (MainForm.ChangeBrandLogo(cBrand.Text)) upd(); };

            // nome automático enquanto o usuário não digitar um
            bool userTyped = !string.IsNullOrEmpty(m.Name);
            bool setting = false;
            Action auto = () =>
            {
                if (userTyped) return;
                setting = true;
                tName.Text = string.Join(" + ", new[] { cBase.Text.Trim(), cRim.Text.Trim() }.Where(x => x != ""));
                setting = false;
            };
            cBase.TextChanged += (s, e) => auto(); cRim.TextChanged += (s, e) => auto();
            tName.TextChanged += (s, e) => { if (!setting) userTyped = tName.Text.Length > 0; };

            OkCancel(L.T("btn_save_dlg", "Salvar"), () =>
            {
                if (tName.Text.Trim() == "") { MessageBox.Show(this, L.T("val_setup_name", "Dê um nome ao setup (ex.: T818 + SF1000).")); return false; }
                m.Name = tName.Text.Trim(); m.Brand = cBrand.Text.Trim(); m.Base = cBase.Text.Trim(); m.Rim = cRim.Text.Trim(); m.Notes = tNotes.Text.Trim();
                return true;
            });
        }
    }

    class GameDialog : DialogBase
    {
        public GameDialog(GameDef g) : this(g, null) { }
        public GameDialog(GameDef g, string title) : base(title ?? (string.IsNullOrEmpty(g.Name) ? L.T("ttl_add_game", "Adicionar jogo") : L.F("ttl_edit_game", "Editar jogo — {0}", g.Name)), 760)
        {
            var tName = Row(L.T("f_name", "Nome"), new TextBox { Text = g.Name ?? "", BorderStyle = BorderStyle.FixedSingle });
            var tProc = Row(L.T("f_process", "Processo(s)"), new TextBox { Text = string.Join("; ", g.ProcessNames), BorderStyle = BorderStyle.FixedSingle });
            var procHint = new Label { Text = L.T("hint_process", "Nome do .exe do jogo, sem “.exe” (usado para avisar se o jogo está aberto). Separe vários com “;”."), AutoSize = true, ForeColor = Theme.Muted, Font = Theme.F(8) };
            grid.Controls.Add(new Label()); grid.Controls.Add(procHint);

            var files = new ListBox { Height = Theme.Px(120), BorderStyle = BorderStyle.FixedSingle, HorizontalScrollbar = true };
            foreach (var f in g.Files) files.Items.Add(f);
            Row(L.T("f_files", "Arquivos de controle"), files);
            var fb = new FlowLayoutPanel { AutoSize = true };
            var bAdd = Theme.Btn(L.T("btn_add_file", "Adicionar arquivo…")); var bRem = Theme.Btn(L.T("btn_remove_sel", "Remover selecionado")); var bExe = Theme.Btn(L.T("btn_pick_exe", "Pegar processo de um .exe…"));
            fb.Controls.AddRange(new Control[] { bAdd, bRem, bExe });
            grid.Controls.Add(new Label()); grid.Controls.Add(fb);
            bAdd.Click += (s, e) =>
            {
                using (var o = new OpenFileDialog { Title = L.T("ttl_pick_file", "Arquivo onde o jogo guarda os controles"), Multiselect = true })
                    if (o.ShowDialog(this) == DialogResult.OK) foreach (var f in o.FileNames) if (!files.Items.Contains(f)) files.Items.Add(f);
            };
            bRem.Click += (s, e) => { if (files.SelectedIndex >= 0) files.Items.RemoveAt(files.SelectedIndex); };
            bExe.Click += (s, e) =>
            {
                using (var o = new OpenFileDialog { Title = L.T("ttl_pick_exe", "Executável do jogo"), Filter = L.T("flt_programs", "Programas") + "|*.exe" })
                    if (o.ShowDialog(this) == DialogResult.OK)
                    {
                        string n = Path.GetFileNameWithoutExtension(o.FileName);
                        tProc.Text = tProc.Text.Trim() == "" ? n : tProc.Text.TrimEnd(';', ' ') + "; " + n;
                    }
            };

            var impRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
            var tImp = new TextBox { Text = g.ImportDir ?? "", Width = Theme.Px(420), BorderStyle = BorderStyle.FixedSingle, BackColor = Theme.Card, ForeColor = Theme.Text };
            var tPat = new TextBox { Text = string.IsNullOrEmpty(g.ImportPattern) ? "*.*" : g.ImportPattern, Width = Theme.Px(60), BorderStyle = BorderStyle.FixedSingle, BackColor = Theme.Card, ForeColor = Theme.Text };
            var bImp = Theme.Btn("…");
            impRow.Controls.AddRange(new Control[] { tImp, tPat, bImp });
            Row(L.T("f_import_dir", "Pasta de perfis\n(opcional)"), impRow).BackColor = Theme.Bg;
            var impHint = new Label { Text = L.T("hint_import_dir", "Onde o jogo / Content Manager guarda perfis prontos. Cada arquivo vira um setup no botão “Importar”."), AutoSize = true, ForeColor = Theme.Muted, Font = Theme.F(8) };
            grid.Controls.Add(new Label()); grid.Controls.Add(impHint);
            bImp.Click += (s, e) =>
            {
                using (var fb2 = new FolderBrowserDialog { Description = L.T("ttl_pick_import_dir", "Pasta onde o jogo guarda perfis de controle salvos"), SelectedPath = tImp.Text })
                    if (fb2.ShowDialog(this) == DialogResult.OK) tImp.Text = fb2.SelectedPath;
            };

            string logoFile = g.Logo, headerFile = g.Header;
            var lr = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
            var pic = new PictureBox { Size = new Size(Theme.Px(160), Theme.Px(60)), SizeMode = PictureBoxSizeMode.Zoom, Image = Img.Logo(g.Logo) };
            var bLogo = Theme.Btn(L.T("btn_pick_logo", "Escolher logo…"));
            var bHeader = Theme.Btn(L.T("btn_pick_banner", "Escolher banner…"));
            lr.Controls.AddRange(new Control[] { pic, bLogo, bHeader });
            Row(L.T("f_logo", "Logo"), lr).BackColor = Theme.Bg;
            Func<string, string> pickImg = (prefix) =>
            {
                using (var o = new OpenFileDialog { Title = L.T("ttl_image", "Imagem"), Filter = L.T("flt_images", "Imagens") + "|*.png;*.jpg;*.jpeg;*.bmp;*.ico;*.gif" })
                {
                    if (o.ShowDialog(this) != DialogResult.OK) return null;
                    string name = prefix + "_" + Store.Slug(tName.Text == "" ? "jogo" : tName.Text) + "_" + DateTime.Now.Ticks + Path.GetExtension(o.FileName).ToLowerInvariant();
                    File.Copy(o.FileName, Path.Combine(Store.LogosDir, name), true);
                    return name;
                }
            };
            bLogo.Click += (s, e) => { var n = pickImg("game"); if (n != null) { logoFile = n; pic.Image = Img.Logo(n); } };
            bHeader.Click += (s, e) => { var n = pickImg("header"); if (n != null) headerFile = n; };

            OkCancel(L.T("btn_save_dlg", "Salvar"), () =>
            {
                if (tName.Text.Trim() == "") { MessageBox.Show(this, L.T("val_game_name", "Informe o nome do jogo.")); return false; }
                if (files.Items.Count == 0) { MessageBox.Show(this, L.T("val_game_files", "Adicione ao menos um arquivo de controle do jogo.")); return false; }
                g.Name = tName.Text.Trim();
                g.ProcessNames = tProc.Text.Split(';').Select(x => x.Trim()).Where(x => x != "").Select(x => x.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? x.Substring(0, x.Length - 4) : x).ToList();
                g.Files = files.Items.Cast<string>().ToList();
                g.Logo = logoFile; g.Header = headerFile;
                g.ImportDir = tImp.Text.Trim() == "" ? null : tImp.Text.Trim();
                g.ImportPattern = tPat.Text.Trim() == "" ? "*.*" : tPat.Text.Trim();
                return true;
            });
        }
    }

    class BackupDialog : DialogBase
    {
        public string Chosen;
        public BackupDialog(List<string> dirs) : base(L.T("ttl_restore", "Restaurar backup"), 600)
        {
            var lb = new ListBox { Height = Theme.Px(260), BorderStyle = BorderStyle.FixedSingle };
            foreach (var d in dirs) lb.Items.Add(Path.GetFileName(d));
            if (lb.Items.Count > 0) lb.SelectedIndex = 0;
            Row("Backups", lb);
            OkCancel(L.T("btn_restore", "Restaurar"), () =>
            {
                if (lb.SelectedIndex < 0) return false;
                Chosen = dirs[lb.SelectedIndex];
                return MessageBox.Show(this, L.F("msg_restore", "Restaurar “{0}” nos arquivos do jogo?\n(O estado atual também vira backup antes.)", lb.SelectedItem), L.T("cap_confirm", "Confirmar"), MessageBoxButtons.YesNo) == DialogResult.Yes;
            });
        }
    }
}
