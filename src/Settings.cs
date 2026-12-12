// SimRig Setups - Configurações (idioma e cor de destaque)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace SimRigSetups
{
    static class AccentPalette
    {
        // hex, chave de tradução, nome em pt-BR
        public static readonly string[][] Colors = {
            new[] { "#E62D2D", "c_red", "Vermelho" },
            new[] { "#F97316", "c_orange", "Laranja" },
            new[] { "#FACC15", "c_yellow", "Amarelo" },
            new[] { "#A3E635", "c_lime", "Verde-limão" },
            new[] { "#22C55E", "c_green", "Verde" },
            new[] { "#14B8A6", "c_teal", "Verde-azulado" },
            new[] { "#22D3EE", "c_cyan", "Ciano" },
            new[] { "#3B82F6", "c_blue", "Azul" },
            new[] { "#6366F1", "c_indigo", "Índigo" },
            new[] { "#A855F7", "c_purple", "Roxo" },
            new[] { "#EC4899", "c_pink", "Rosa" },
            new[] { "#E5E7EB", "c_silver", "Prata" },
        };
        public const string Default = "#E62D2D";
    }

    class SettingsDialog : Form
    {
        public bool NeedsRestart;
        Color chosen;
        readonly List<Control> swatches = new List<Control>();
        Button previewSave; Panel previewLoad;

        public SettingsDialog()
        {
            Theme.Style(this);
            Text = L.T("ttl_settings", "Configurações");
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent; AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(Theme.Px(20));
            chosen = Theme.Accent;

            var flow = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, Dock = DockStyle.Fill };
            Func<string, Label> H = t => new Label { Text = t, AutoSize = true, Font = Theme.F(11, FontStyle.Bold), ForeColor = Theme.Text, Margin = new Padding(0, Theme.Px(6), 0, Theme.Px(8)) };

            // idioma
            flow.Controls.Add(H(L.T("set_language", "Idioma")));
            var langBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, BackColor = Theme.Card, ForeColor = Theme.Text, Width = Theme.Px(300) };
            var langs = L.Available();
            foreach (var kv in langs) langBox.Items.Add(kv.Value);
            langBox.SelectedIndex = Math.Max(0, langs.FindIndex(kv => kv.Key == L.Code));
            flow.Controls.Add(langBox);

            // cor de destaque
            flow.Controls.Add(H(L.T("set_accent", "Cor de destaque")));
            var grid = new FlowLayoutPanel { AutoSize = true, MaximumSize = new Size(Theme.Px(460), 0), WrapContents = true, Margin = new Padding(0) };
            var tip = new ToolTip();
            foreach (var c in AccentPalette.Colors)
            {
                var col = ColorTranslator.FromHtml(c[0]);
                var sw = Swatch(col, false);
                tip.SetToolTip(sw, L.T(c[1], c[2]));
                grid.Controls.Add(sw);
            }
            var custom = Swatch(Color.Empty, true);
            tip.SetToolTip(custom, L.T("set_custom", "Personalizada…"));
            grid.Controls.Add(custom);
            flow.Controls.Add(grid);

            // prévia
            flow.Controls.Add(new Label { Text = L.T("set_preview", "Prévia"), AutoSize = true, ForeColor = Theme.Muted, Margin = new Padding(0, Theme.Px(12), 0, Theme.Px(4)) });
            var prev = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
            previewSave = Theme.Btn(L.T("btn_save", "💾  Salvar setup atual"), true);
            previewLoad = new Panel { Size = new Size(Theme.Px(120), Theme.Px(32)), Margin = new Padding(Theme.Px(10), Theme.Px(6), 0, 0) };
            previewLoad.Paint += (s, e) =>
            {
                var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Theme.Bg);
                var r = new Rectangle(0, 0, previewLoad.Width - 1, previewLoad.Height - 1);
                using (var p = Img.Rounded(r, Theme.Px(8))) using (var b = new SolidBrush(chosen)) g.FillPath(b, p);
                TextRenderer.DrawText(g, L.T("card_load", "CARREGAR"), Theme.F(9, FontStyle.Bold), r, Theme.OnColor(chosen), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            };
            prev.Controls.Add(previewSave); prev.Controls.Add(previewLoad);
            flow.Controls.Add(prev);
            flow.Controls.Add(new Label { Text = L.T("set_restart_note", "Ao aplicar, o app reinicia para usar as novas opções."), AutoSize = true, MaximumSize = new Size(Theme.Px(460), 0), ForeColor = Theme.Muted, Font = Theme.F(8.5f), Margin = new Padding(0, Theme.Px(12), 0, 0) });

            // botões
            var btns = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Width = Theme.Px(460), Margin = new Padding(0, Theme.Px(14), 0, 0) };
            var bApply = Theme.Btn(L.T("btn_apply", "Aplicar"), true);
            var bCancel = Theme.Btn(L.T("btn_cancel", "Cancelar"));
            var bDefault = Theme.Btn(L.T("set_default", "Cor padrão"));
            bApply.Click += (s, e) =>
            {
                string code = langs[Math.Max(0, langBox.SelectedIndex)].Key;
                string hex = ColorTranslator.ToHtml(chosen);
                bool changed = code != L.Code || !string.Equals(hex, ColorTranslator.ToHtml(Theme.Accent), StringComparison.OrdinalIgnoreCase);
                Store.State.Language = code; Store.State.AccentColor = hex; Store.SaveState();
                NeedsRestart = changed; DialogResult = DialogResult.OK; Close();
            };
            bCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
            bDefault.Click += (s, e) => Pick(ColorTranslator.FromHtml(AccentPalette.Default));
            btns.Controls.Add(bApply); btns.Controls.Add(bCancel); btns.Controls.Add(bDefault);
            flow.Controls.Add(btns);
            AcceptButton = bApply; CancelButton = bCancel;
            Controls.Add(flow);
            Pick(chosen);
        }

        Control Swatch(Color col, bool isCustom)
        {
            var p = new Panel { Size = new Size(Theme.Px(44), Theme.Px(44)), Margin = new Padding(0, 0, Theme.Px(8), Theme.Px(8)), Cursor = Cursors.Hand, Tag = isCustom ? (object)"custom" : col };
            p.Paint += (s, e) =>
            {
                var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Theme.Bg);
                var r = new Rectangle(Theme.Px(4), Theme.Px(4), p.Width - Theme.Px(9), p.Height - Theme.Px(9));
                bool sel;
                if (isCustom)
                {
                    using (var br = new LinearGradientBrush(r, Color.Red, Color.Blue, 45f))
                    {
                        var blend = new ColorBlend { Colors = new[] { Color.Red, Color.Yellow, Color.Lime, Color.Cyan, Color.Blue, Color.Magenta }, Positions = new[] { 0f, 0.2f, 0.4f, 0.6f, 0.8f, 1f } };
                        br.InterpolationColors = blend;
                        g.FillEllipse(br, r);
                    }
                    sel = !AccentPalette.Colors.Any(c => ColorTranslator.FromHtml(c[0]).ToArgb() == chosen.ToArgb());
                    TextRenderer.DrawText(g, "+", Theme.F(12, FontStyle.Bold), r, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
                else
                {
                    using (var br = new SolidBrush(col)) g.FillEllipse(br, r);
                    sel = col.ToArgb() == chosen.ToArgb();
                }
                if (sel) using (var pen = new Pen(Color.White, Theme.Px(3))) g.DrawEllipse(pen, Theme.Px(2), Theme.Px(2), p.Width - Theme.Px(5), p.Height - Theme.Px(5));
            };
            p.Click += (s, e) =>
            {
                if (!isCustom) { Pick(col); return; }
                using (var cd = new ColorDialog { Color = chosen, FullOpen = true })
                    if (cd.ShowDialog(this) == DialogResult.OK) Pick(cd.Color);
            };
            swatches.Add(p);
            return p;
        }

        void Pick(Color c)
        {
            chosen = Color.FromArgb(255, c);
            if (previewSave != null)
            {
                previewSave.BackColor = chosen; previewSave.ForeColor = Theme.OnColor(chosen);
                previewSave.FlatAppearance.BorderColor = chosen; previewSave.FlatAppearance.MouseOverBackColor = Theme.Hover(chosen);
                previewLoad.Invalidate();
            }
            foreach (var s in swatches) s.Invalidate();
        }
    }
}
