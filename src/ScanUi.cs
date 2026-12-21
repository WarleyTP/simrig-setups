// SimRig Setups - janela "Adicionar jogo" (busca) e "Novidades"
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("SimRig Setups")]
[assembly: AssemblyProduct("SimRig Setups")]
[assembly: AssemblyDescription("Perfis de volante por jogo")]
[assembly: AssemblyCompany("SimRig Setups")]
[assembly: AssemblyVersion("1.9.0.0")]
[assembly: AssemblyFileVersion("1.9.0.0")]

namespace SimRigSetups
{
    static class Changelog
    {
        // mais recente primeiro: { versão, data, itens separados por "|" }
        public static readonly string[][] Entries = {
            new[] { "1.9.0", "21/12/2026", "Assetto Corsa: o painel acompanha o Content Manager (só leitura) e mostra em uso o setup do carro selecionado lá|Cada cartão mostra quais carros usam aquele setup e o último uso registrado pelo Content Manager|Preset alterado no Content Manager aparece como “MUDOU NO CM · ⟳”" },
            new[] { "1.8.1", "20/12/2026", "AC EVO: o app agora usa a pasta onde o jogo grava os controles (Saved Games\\ACE) e ajusta sozinho quem já tinha o jogo|Salvar e atualizar setups ficou mais seguro: grava por cima, tenta de novo se o arquivo estiver em uso e confere o resultado|Carregar ou salvar só mostra ✔ quando o jogo e o setup ficam idênticos; setup vazio é avisado" },
            new[] { "1.8.0", "19/12/2026", "Botões ⟳ Atualizar e 🗑 Excluir em cada cartão de setup|O setup em uso mostra “EM USO · ⟳ ATUALIZAR”: um clique grava os ajustes finos feitos no jogo|Novo botão “⟳ Atualizar setup em uso” no topo, com confirmação no painel" },
            new[] { "1.7.1", "12/12/2026", "Pronto para baixar do GitHub: os dados vão para Documentos\\SimRig Setups quando a pasta do app não permite gravação|Jogos padrão localizados em qualquer biblioteca Steam, com banners buscados automaticamente" },
            new[] { "1.7.0", "12/12/2026", "Configurações (botão ⚙ ao lado do idioma): escolha a cor de destaque dos botões, com 12 cores ou uma personalizada|Logos de marcas: Fanatec e Moza vêm do software do fabricante instalado no PC|Selos novos para Logitech, Simagic, Simucube, Asetek, Cammus, PXN, Conspit, Turtle Beach e Heusinkveld" },
            new[] { "1.6.0", "12/12/2026", "Novo nome: SimRig Setups|Novo ícone (volante com LEDs de rotação)" },
            new[] { "1.5.1", "12/12/2026", "Doações pelo PayPal ativadas no botão “Apoie o projeto” (conta PayPal ou cartão)" },
            new[] { "1.5.0", "12/12/2026", "Idiomas: português (Brasil e Portugal), inglês, espanhol, francês, alemão, holandês, italiano, japonês e chinês|Seletor de idioma no painel; novos idiomas podem ser criados com um arquivo na pasta “idiomas”|Botão “Apoie o projeto” para doações voluntárias (Pix, Buy Me a Coffee, Ko-fi, PayPal)" },
            new[] { "1.4.1", "10/12/2026", "Botão “− Remover” ao lado de “Adicionar jogo”|Ao remover, escolha se apaga os setups do jogo (vão para a Lixeira) ou se ficam guardados|Setups guardados voltam sozinhos quando o jogo é adicionado de novo" },
            new[] { "1.4.0", "10/12/2026", "“Adicionar jogo” procura os jogos numa pasta ou partição escolhida e preenche nome, banner, processo e arquivos de controle|Jogos conhecidos configurados sozinhos: LMU, AC EVO, ACC, AC, KartKraft, F1 (2020 a 25) e iRacing|Para outros jogos, sugere os arquivos de controle encontrados|Versão e histórico de novidades no painel" },
            new[] { "1.3.0", "10/12/2026", "Botões COPIAR e RENOMEAR em cada cartão|Selo “ALTERADO · SALVAR” para gravar ajustes feitos no jogo|Logos da Thrustmaster e da Razer" },
            new[] { "1.2.0", "10/12/2026", "Novo nome e novo ícone do app" },
            new[] { "1.1.0", "10/12/2026", "Importar perfis do Assetto Corsa (Content Manager) e do ACC|Reconhece o perfil ativo escolhido no Content Manager" },
            new[] { "1.0.0", "10/12/2026", "Primeira versão: salvar e carregar setups por jogo, com backup automático|Le Mans Ultimate, Assetto Corsa EVO, ACC e Assetto Corsa" },
        };
    }

    class ChangelogDialog : Form
    {
        public ChangelogDialog()
        {
            Theme.Style(this);
            Text = SimRigSetups.L.T("ttl_whats_new", "Novidades") + " — " + Program.AppName; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent; ClientSize = new Size(Theme.Px(560), Theme.Px(480));
            var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(Theme.Px(18)), BackColor = Theme.Bg };
            int tw = Theme.Px(500);
            Func<string, Font, Color, int, Label> L = (t, fo, co, top) => new Label { Text = t, Font = fo, ForeColor = co, AutoSize = true, MaximumSize = new Size(tw, 0), Margin = new Padding(0, top, 0, 0) };
            foreach (var e in Changelog.Entries)
            {
                bool cur = e[0] == Program.Version;
                flow.Controls.Add(L("v" + e[0] + (cur ? "  " + SimRigSetups.L.T("installed", "(instalada)") : ""), Theme.F(11.5f, FontStyle.Bold), cur ? Theme.Accent : Theme.Text, Theme.Px(10)));
                flow.Controls.Add(L(e[1], Theme.F(8.5f), Theme.Muted, 0));
                foreach (var it in SimRigSetups.L.T("cl_" + e[0], e[2]).Split('|')) flow.Controls.Add(L("•  " + it, Theme.F(10), Theme.Text, Theme.Px(4)));
            }
            var pad = flow;            var ok = Theme.Btn(SimRigSetups.L.T("btn_close", "Fechar"), true); ok.Dock = DockStyle.Bottom; ok.AutoSize = false; ok.Height = Theme.Px(40);
            ok.Click += (s, e) => Close(); CancelButton = ok;
            Controls.Add(pad); Controls.Add(ok);
        }
    }

    class RemoveGameDialog : DialogBase
    {
        public bool DeleteSetups;
        public RemoveGameDialog(GameDef g, int setups) : base(L.F("ttl_remove_game", "Remover jogo — {0}", g.Name), 560)
        {
            var msg = new Label { AutoSize = true, MaximumSize = new Size(Theme.Px(500), 0), ForeColor = Theme.Text, Font = Theme.F(10), Margin = new Padding(0, 0, 0, Theme.Px(10)),
                Text = L.F("msg_remove_game", "Remover “{0}” da lista do app?\n\nOs arquivos e controles do próprio jogo não são alterados.", g.Name) };
            grid.Controls.Add(msg); grid.SetColumnSpan(msg, 2);
            var chk = new CheckBox { AutoSize = true, ForeColor = Theme.Text, Enabled = setups > 0,
                Text = setups > 0 ? L.F("chk_delete_setups", "Apagar também os {0} setup(s) salvos e os backups (vão para a Lixeira)", setups) : L.T("no_setups", "Este jogo não tem setups salvos") };
            grid.Controls.Add(chk); grid.SetColumnSpan(chk, 2);
            var hint = new Label { AutoSize = true, MaximumSize = new Size(Theme.Px(500), 0), ForeColor = Theme.Muted, Font = Theme.F(8.5f), Margin = new Padding(Theme.Px(20), Theme.Px(2), 0, 0),
                Text = L.T("hint_keep_setups", "Deixando desmarcado, os setups ficam guardados e voltam sozinhos se você adicionar o jogo de novo.") };
            if (setups > 0) { grid.Controls.Add(hint); grid.SetColumnSpan(hint, 2); }
            OkCancel(L.T("btn_remove_dlg", "Remover"), () =>
            {
                DeleteSetups = chk.Checked;
                if (DeleteSetups && MessageBox.Show(this, L.F("msg_recycle_setups", "Mandar os {0} setup(s) de {1} para a Lixeira?", setups, g.Name), L.T("cap_confirm", "Confirmar"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return false;
                return true;
            });
        }
    }

    class ScanDialog : Form
    {
        public GameDef Result;
        TextBox path; Button bScan; CheckBox onlyRacing; Label status; ListView lv; Button bAdd;
        List<FoundGame> results = new List<FoundGame>();
        ImageList thumbs;

        public ScanDialog()
        {
            Theme.Style(this);
            Text = L.T("ttl_scan", "Adicionar jogo — procurar no computador"); try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { } StartPosition = FormStartPosition.CenterParent; ShowInTaskbar = false;
            MinimizeBox = false; ClientSize = new Size(Theme.Px(860), Theme.Px(620)); MinimumSize = new Size(Theme.Px(700), Theme.Px(480));
            Padding = new Padding(Theme.Px(16));

            var intro = new Label { Dock = DockStyle.Top, Height = Theme.Px(30), ForeColor = Theme.Text, Font = Theme.F(10),
                Text = L.T("scan_steps", "1) Escolha onde procurar   2) Clique no jogo   3) Confira e salve") };

            // atalhos: bibliotecas Steam e partições
            var quick = new FlowLayoutPanel { Dock = DockStyle.Top, Height = Theme.Px(44), WrapContents = false, AutoScroll = true };
            var steamRoot = Scanner.FindSteamRoot();
            if (steamRoot != null)
            {
                var bs = Theme.Btn(L.T("btn_steam_libs", "Bibliotecas Steam")); bs.Click += (s, e) => { path.Text = steamRoot; StartScan(); };
                quick.Controls.Add(bs);
            }
            foreach (var dr in DriveInfo.GetDrives().Where(d => d.IsReady && d.DriveType == DriveType.Fixed))
            {
                string label = dr.Name.TrimEnd('\\') + (string.IsNullOrEmpty(dr.VolumeLabel) ? "" : " " + dr.VolumeLabel);
                var b = Theme.Btn(L.T("disk", "Disco") + " " + label); var root = dr.RootDirectory.FullName;
                b.Click += (s, e) => { path.Text = root; StartScan(); };
                quick.Controls.Add(b);
            }

            var row = new TableLayoutPanel { Dock = DockStyle.Top, Height = Theme.Px(44), ColumnCount = 3 };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize)); row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            path = new TextBox { Dock = DockStyle.Fill, BorderStyle = BorderStyle.FixedSingle, BackColor = Theme.Card, ForeColor = Theme.Text, Margin = new Padding(Theme.Px(4), Theme.Px(9), Theme.Px(4), 0), Text = steamRoot ?? @"C:\" };
            var bBrowse = Theme.Btn(L.T("btn_pick_folder", "Escolher pasta…"));
            bBrowse.Click += (s, e) =>
            {
                using (var fb = new FolderBrowserDialog { Description = L.T("ttl_pick_games_folder", "Pasta ou partição onde os jogos estão instalados"), SelectedPath = path.Text })
                    if (fb.ShowDialog(this) == DialogResult.OK) { path.Text = fb.SelectedPath; StartScan(); }
            };
            bScan = Theme.Btn(L.T("btn_search", "Procurar"), true); bScan.Click += (s, e) => StartScan();
            row.Controls.Add(path, 0, 0); row.Controls.Add(bBrowse, 1, 0); row.Controls.Add(bScan, 2, 0);

            var opts = new Panel { Dock = DockStyle.Top, Height = Theme.Px(34) };
            onlyRacing = new CheckBox { Text = L.T("chk_only_racing", "Mostrar só jogos de corrida"), Checked = true, AutoSize = true, ForeColor = Theme.Text, Location = new Point(Theme.Px(6), Theme.Px(8)) };
            onlyRacing.CheckedChanged += (s, e) => Fill();
            status = new Label { AutoSize = true, ForeColor = Theme.Muted, Location = new Point(Theme.Px(260), Theme.Px(9)), Text = L.T("scan_idle", "Escolha um local e clique em Procurar.") };
            opts.Controls.Add(onlyRacing); opts.Controls.Add(status);

            thumbs = new ImageList { ImageSize = new Size(Theme.Px(92), Theme.Px(43)), ColorDepth = ColorDepth.Depth32Bit };
            lv = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, MultiSelect = false, HideSelection = false,
                BackColor = Theme.Card, ForeColor = Theme.Text, BorderStyle = BorderStyle.None, SmallImageList = thumbs, HeaderStyle = ColumnHeaderStyle.Nonclickable };
            lv.Columns.Add(L.T("col_game", "Jogo"), Theme.Px(330)); lv.Columns.Add(L.T("col_config", "Configuração"), Theme.Px(200)); lv.Columns.Add(L.T("col_folder", "Pasta"), Theme.Px(400));
            lv.DoubleClick += (s, e) => AddSelected();
            lv.SelectedIndexChanged += (s, e) => { bAdd.Enabled = lv.SelectedItems.Count > 0; };

            var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = Theme.Px(56), FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, Theme.Px(8), 0, 0) };
            bAdd = Theme.Btn(L.T("btn_add_selected", "Adicionar jogo selecionado"), true); bAdd.Enabled = false; bAdd.Click += (s, e) => AddSelected();
            var bCancel = Theme.Btn(L.T("btn_cancel", "Cancelar")); bCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
            var bManual = Theme.Btn(L.T("btn_add_manual", "Adicionar manualmente…")); bManual.Click += (s, e) => { DialogResult = DialogResult.Retry; Close(); };
            bottom.Controls.Add(bAdd); bottom.Controls.Add(bCancel); bottom.Controls.Add(bManual);
            CancelButton = bCancel;

            Controls.Add(lv); Controls.Add(opts); Controls.Add(row); Controls.Add(quick); Controls.Add(intro); Controls.Add(bottom);
        }

        void StartScan()
        {
            string root = path.Text.Trim();
            if (!Directory.Exists(root)) { MessageBox.Show(this, L.T("err_folder_not_found", "Pasta não encontrada:") + "\n" + root, Text); return; }
            bScan.Enabled = false; lv.Items.Clear(); thumbs.Images.Clear(); Cursor = Cursors.WaitCursor;
            status.ForeColor = Theme.Muted; status.Text = L.T("scan_searching", "Procurando…");
            var t = new Thread(() =>
            {
                List<FoundGame> list = null; string err = null;
                try { list = Scanner.ScanFolder(root, msg => { try { BeginInvoke((Action)(() => status.Text = msg)); } catch { } }); }
                catch (Exception ex) { err = ex.Message; }
                try
                {
                    BeginInvoke((Action)(() =>
                    {
                        bScan.Enabled = true; Cursor = Cursors.Default;
                        if (err != null) { status.Text = L.T("err_prefix", "Erro:").TrimEnd() + " " + err; return; }
                        results = list; Fill();
                    }));
                }
                catch { }
            });
            t.IsBackground = true; t.SetApartmentState(ApartmentState.STA); t.Start();
        }

        void Fill()
        {
            lv.BeginUpdate(); lv.Items.Clear(); thumbs.Images.Clear();
            var show = results.Where(r => !onlyRacing.Checked || r.Racing).ToList();
            if (show.Any(r => !r.DetailsDone)) { Cursor = Cursors.WaitCursor; status.Text = L.T("scan_icons", "Carregando ícones…"); status.Refresh(); }
            foreach (var r in show)
            {
                Scanner.EnsureDetails(r);
                int img = -1;
                if (r.Thumb != null) { thumbs.Images.Add(Fit(r.Thumb, thumbs.ImageSize)); img = thumbs.Images.Count - 1; }
                string cfg = r.AlreadyAdded ? L.T("cfg_added", "✔ Já está no app") : r.Known ? L.T("cfg_known", "★ Configuração automática") : L.T("cfg_suggested", "Arquivos sugeridos");
                var it = new ListViewItem(new[] { r.Name, cfg, r.InstallDir }, img) { Tag = r };
                if (r.AlreadyAdded) it.ForeColor = Theme.Muted;
                else if (r.Known) it.ForeColor = Theme.Green;
                lv.Items.Add(it);
            }
            lv.EndUpdate(); Cursor = Cursors.Default;
            int hidden = results.Count - show.Count;
            status.ForeColor = show.Count > 0 ? Theme.Text : Theme.Amber;
            status.Text = show.Count == 0
                ? (results.Count == 0 ? L.T("scan_none", "Nenhum jogo encontrado nesse local.") : L.F("scan_no_racing", "Nenhum jogo de corrida aqui ({0} outros: desmarque o filtro).", results.Count))
                : L.F("scan_found", "{0} jogo(s) encontrado(s)", show.Count) + (hidden > 0 ? " · " + L.F("scan_hidden", "{0} outros ocultos pelo filtro", hidden) : "") + ". " + L.T("scan_dblclick", "Clique duas vezes para adicionar.");
        }

        static Image Fit(Image src, Size box)
        {
            var b = new Bitmap(box.Width, box.Height);
            using (var g = Graphics.FromImage(b))
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                float s = Math.Min((float)box.Width / src.Width, (float)box.Height / src.Height);
                int w = (int)(src.Width * s), h = (int)(src.Height * s);
                g.DrawImage(src, (box.Width - w) / 2, (box.Height - h) / 2, w, h);
            }
            return b;
        }

        void AddSelected()
        {
            if (lv.SelectedItems.Count == 0) return;
            var f = (FoundGame)lv.SelectedItems[0].Tag;
            if (f.AlreadyAdded && MessageBox.Show(this, L.F("msg_already_added", "{0} já está no app. Adicionar outra vez mesmo assim?", f.Name), Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            Cursor = Cursors.WaitCursor;
            try
            {
                Scanner.EnsureDetails(f);
                if (!f.Known) Scanner.SuggestFiles(f);
                var g = new GameDef { Id = Store.NewGameId(f.Name), Name = f.Name, ImportDir = f.ImportDir, ImportPattern = f.ImportPattern };
                g.ProcessNames.AddRange(f.Processes.Distinct(StringComparer.OrdinalIgnoreCase));
                g.Files.AddRange(f.Files.Distinct(StringComparer.OrdinalIgnoreCase));
                var art = Scanner.InstallArt(f, g.Id);
                g.Logo = art[0]; g.Header = art[1];
                Img.Invalidate();
                Result = g;
            }
            finally { Cursor = Cursors.Default; }

            string msg = null;
            if (f.KnownNote != null) msg = f.KnownNote;
            else if (!f.Known)
                msg = Result.Files.Count > 0
                    ? L.F("msg_unknown_suggested", "Este jogo não está na lista de jogos conhecidos.\n\nO app sugeriu {0} arquivo(s) com cara de configuração de controles. Na próxima tela, remova os que não forem de controles e, se faltar algum, use “Adicionar arquivo…”.", Result.Files.Count)
                    : L.T("msg_unknown_none", "Este jogo não está na lista de jogos conhecidos e nenhum arquivo de controles foi encontrado automaticamente.\n\nDica: configure os controles no jogo uma vez, feche-o e procure de novo; ou use “Adicionar arquivo…” na próxima tela.");
            if (msg != null) MessageBox.Show(this, msg, f.Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
            DialogResult = DialogResult.OK; Close();
        }
    }
}
