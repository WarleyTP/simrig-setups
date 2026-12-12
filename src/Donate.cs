// SimRig Setups - botão "Apoie o projeto" (doações voluntárias)
// Os links ficam em "doacao.txt" na pasta do app (chave = valor). O que estiver vazio não aparece.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace SimRigSetups
{
    static class DonateConfig
    {
        public static string FilePath { get { return Path.Combine(Store.Root, "doacao.txt"); } }

        const string Template =
@"# Links de doação mostrados no botão ""Apoie o projeto"" do SimRig Setups.
# Preencha só o que usar; linhas vazias não aparecem para quem usa o app.
# Os links precisam começar com https://
buymeacoffee =
kofi =
paypal = https://www.paypal.com/donate/?hosted_button_id=FFBQFLBQYPTZN
livepix =
# Pix: chave (e-mail, telefone, CPF/CNPJ ou chave aleatória) e o nome que aparece no Pix
pix =
pix_nome =
# Outro link qualquer (ex.: apoia.se, Patreon): nome e link
outro_nome =
outro_link =
";

        public static Dictionary<string, string> Load()
        {
            var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (!File.Exists(FilePath)) File.WriteAllText(FilePath, Template, new UTF8Encoding(false));
                foreach (var raw in File.ReadAllLines(FilePath, Encoding.UTF8))
                {
                    string l = raw.Trim();
                    if (l.Length == 0 || l.StartsWith("#")) continue;
                    int i = l.IndexOf('=');
                    if (i <= 0) continue;
                    string v = l.Substring(i + 1).Trim();
                    if (v.Length > 0) d[l.Substring(0, i).Trim()] = v;
                }
            }
            catch { }
            return d;
        }
    }

    class DonateDialog : Form
    {
        public DonateDialog()
        {
            Theme.Style(this);
            Text = L.T("ttl_donate", "Apoie o projeto");
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent; AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(Theme.Px(20));

            var cfg = DonateConfig.Load();
            var flow = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, Dock = DockStyle.Fill };
            int w = Theme.Px(460);
            flow.Controls.Add(new Label { Text = "☕  " + L.T("ttl_donate", "Apoie o projeto"), Font = Theme.F(15, FontStyle.Bold), ForeColor = Theme.Text, AutoSize = true });
            flow.Controls.Add(new Label { AutoSize = true, MaximumSize = new Size(w, 0), ForeColor = Theme.Muted, Font = Theme.F(10), Margin = new Padding(0, Theme.Px(8), 0, Theme.Px(14)),
                Text = L.T("donate_msg", "O SimRig Setups é gratuito. Se ele te ajuda, considere pagar um café para o desenvolvedor: qualquer valor ajuda a manter o app atualizado e com novos jogos.") });

            int shown = 0;
            Action<string, string> link = (label, key) =>
            {
                string url; if (!cfg.TryGetValue(key, out url) || !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) return;
                var b = Theme.Btn(label, shown == 0); b.AutoSize = false; b.Size = new Size(w, Theme.Px(42)); b.Margin = new Padding(0, 0, 0, Theme.Px(8));
                b.Click += (s, e) => { try { Process.Start(url); } catch (Exception ex) { MessageBox.Show(this, ex.Message); } };
                flow.Controls.Add(b); shown++;
            };
            link("☕  Buy Me a Coffee", "buymeacoffee");
            link("❤  Ko-fi", "kofi");
            link("PayPal", "paypal");
            link("LivePix", "livepix");
            string otherName; if (cfg.TryGetValue("outro_nome", out otherName)) link(otherName, "outro_link");

            string pix;
            if (cfg.TryGetValue("pix", out pix))
            {
                string pixName; cfg.TryGetValue("pix_nome", out pixName);
                var box = new Panel { Size = new Size(w, Theme.Px(92)), BackColor = Theme.Card, Margin = new Padding(0, Theme.Px(4), 0, Theme.Px(8)) };
                var t1 = new Label { Text = "Pix" + (string.IsNullOrEmpty(pixName) ? "" : " · " + pixName), Font = Theme.F(10, FontStyle.Bold), ForeColor = Theme.Text, AutoSize = true, Location = new Point(Theme.Px(12), Theme.Px(10)) };
                var t2 = new TextBox { Text = pix, ReadOnly = true, BorderStyle = BorderStyle.None, BackColor = Theme.Card, ForeColor = Theme.Text, Font = Theme.F(10), Location = new Point(Theme.Px(12), Theme.Px(38)), Width = w - Theme.Px(170) };
                var bc = Theme.Btn(L.T("donate_copy_pix", "Copiar chave Pix")); bc.Location = new Point(w - Theme.Px(150), Theme.Px(28));
                bc.Click += (s, e) => { try { Clipboard.SetText(pix); bc.Text = L.T("donate_copied", "✔ Copiada!"); } catch { } };
                box.Controls.Add(t1); box.Controls.Add(t2); box.Controls.Add(bc);
                flow.Controls.Add(box); shown++;
            }

            if (shown == 0)
            {
                flow.Controls.Add(new Label { AutoSize = true, MaximumSize = new Size(w, 0), ForeColor = Theme.Amber, Font = Theme.F(10),
                    Text = L.T("donate_not_set", "Os links de doação ainda não foram configurados.") });
                var be = Theme.Btn(L.T("donate_edit_file", "Configurar links (doacao.txt)…")); be.Margin = new Padding(0, Theme.Px(10), 0, 0);
                be.Click += (s, e) => { try { Process.Start("notepad.exe", "\"" + DonateConfig.FilePath + "\""); Close(); } catch { } };
                flow.Controls.Add(be);
            }

            flow.Controls.Add(new Label { AutoSize = true, MaximumSize = new Size(w, 0), ForeColor = Theme.Muted, Font = Theme.F(8.5f), Margin = new Padding(0, Theme.Px(10), 0, 0),
                Text = L.T("donate_thanks", "Obrigado! As doações são voluntárias e não liberam recursos extras: o app é completo para todos.") });
            var close = Theme.Btn(L.T("btn_close", "Fechar")); close.Margin = new Padding(0, Theme.Px(12), 0, 0);
            close.Click += (s, e) => Close(); CancelButton = close;
            flow.Controls.Add(close);
            Controls.Add(flow);
        }
    }
}
