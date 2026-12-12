// SimRig Setups - logos de marcas de volante
// Ordem: 1) imagem escolhida pelo usuário (logos\brand_<marca>.png)
//        2) logo montado a partir do software do fabricante instalado no PC (nada é distribuído com o app)
//        3) selo desenhado com o nome e a cor da marca
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;

namespace SimRigSetups
{
    static class Brands
    {
        // nome exibido, cor de fundo, cor de destaque (cores apenas inspiradas nas marcas)
        public static readonly string[] Known = { "Thrustmaster", "Moza", "Fanatec", "Logitech", "Simagic", "Simucube", "Asetek", "Cammus", "PXN", "Conspit", "Turtle Beach", "Heusinkveld", "Razer", "Outro" };

        static void Style(string slug, out Color bg, out Color accent)
        {
            switch (slug)
            {
                case "thrustmaster": bg = Color.FromArgb(0, 70, 140); accent = Color.FromArgb(120, 190, 255); return;
                case "moza": bg = Color.FromArgb(17, 19, 24); accent = Color.FromArgb(230, 230, 235); return;
                case "fanatec": bg = Color.FromArgb(12, 12, 14); accent = Color.FromArgb(220, 30, 40); return;
                case "logitech": case "logitechg": bg = Color.FromArgb(8, 26, 44); accent = Color.FromArgb(0, 184, 252); return;
                case "simagic": bg = Color.FromArgb(18, 18, 20); accent = Color.FromArgb(255, 70, 50); return;
                case "simucube": bg = Color.FromArgb(14, 28, 36); accent = Color.FromArgb(46, 196, 182); return;
                case "asetek": case "asetecsimsports": bg = Color.FromArgb(20, 20, 22); accent = Color.FromArgb(255, 107, 0); return;
                case "cammus": bg = Color.FromArgb(12, 26, 44); accent = Color.FromArgb(30, 136, 229); return;
                case "pxn": bg = Color.FromArgb(22, 14, 16); accent = Color.FromArgb(229, 57, 53); return;
                case "conspit": bg = Color.FromArgb(14, 22, 30); accent = Color.FromArgb(0, 200, 220); return;
                case "turtlebeach": bg = Color.FromArgb(16, 22, 18); accent = Color.FromArgb(60, 200, 110); return;
                case "heusinkveld": bg = Color.FromArgb(20, 20, 22); accent = Color.FromArgb(255, 150, 0); return;
                case "razer": bg = Color.FromArgb(10, 14, 10); accent = Color.FromArgb(68, 214, 44); return;
                default:
                    // marca desconhecida: cor estável derivada do nome
                    int h = 0; foreach (char c in slug) h = h * 31 + c;
                    double hue = Math.Abs(h % 360);
                    accent = FromHsl(hue, 0.65, 0.58); bg = FromHsl(hue, 0.35, 0.12); return;
            }
        }

        static Color FromHsl(double h, double s, double l)
        {
            double c = (1 - Math.Abs(2 * l - 1)) * s, x = c * (1 - Math.Abs(h / 60 % 2 - 1)), m = l - c / 2;
            double r = 0, g = 0, b = 0;
            if (h < 60) { r = c; g = x; } else if (h < 120) { r = x; g = c; } else if (h < 180) { g = c; b = x; }
            else if (h < 240) { g = x; b = c; } else if (h < 300) { r = x; b = c; } else { r = c; b = x; }
            return Color.FromArgb((int)((r + m) * 255), (int)((g + m) * 255), (int)((b + m) * 255));
        }

        // selo: fundo em degradê, nome da marca centralizado e faixa na cor de destaque
        public static Image Badge(string brand)
        {
            string name = string.IsNullOrWhiteSpace(brand) ? "?" : brand.Trim().ToUpperInvariant();
            Color bg, ac; Style(Store.Slug(brand), out bg, out ac);
            var bmp = new Bitmap(256, 256);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                var r = new Rectangle(4, 4, 248, 248);
                using (var path = Img.Rounded(r, 44))
                {
                    using (var br = new LinearGradientBrush(new Point(0, 0), new Point(0, 256), Lighten(bg, 0.10f), bg)) g.FillPath(br, path);
                    g.SetClip(path);
                    // volante estilizado ao fundo (marca-d'água)
                    using (var pen = new Pen(Color.FromArgb(28, ac), 18)) g.DrawEllipse(pen, 46, 22, 164, 164);
                    using (var pen = new Pen(Color.FromArgb(28, ac), 14)) { g.DrawLine(pen, 52, 112, 204, 112); g.DrawLine(pen, 128, 112, 128, 180); }
                    using (var br = new SolidBrush(ac)) g.FillRectangle(br, 0, 206, 256, 14);
                    g.ResetClip();
                    using (var pen = new Pen(Color.FromArgb(60, 255, 255, 255), 2)) g.DrawPath(pen, path);
                }
                float size = 58;
                Font f = new Font("Segoe UI Black", size, FontStyle.Regular, GraphicsUnit.Pixel);
                while (g.MeasureString(name, f).Width > 222 && size > 16) { f.Dispose(); size -= 2; f = new Font("Segoe UI Black", size, FontStyle.Regular, GraphicsUnit.Pixel); }
                var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString(name, f, Brushes.White, new RectangleF(0, 70, 256, 90), sf);
                f.Dispose();
            }
            return bmp;
        }

        static Color Lighten(Color c, float t)
        {
            return Color.FromArgb((int)(c.R + (255 - c.R) * t), (int)(c.G + (255 - c.G) * t), (int)(c.B + (255 - c.B) * t));
        }

        // ---------- logos a partir de software instalado ----------
        static readonly Dictionary<string, Image> fromSoftware = new Dictionary<string, Image>();

        public static Image FromSoftware(string brand)
        {
            string slug = Store.Slug(brand);
            Image im;
            if (fromSoftware.TryGetValue(slug, out im)) return im;
            try
            {
                if (slug == "moza") im = Moza();
                else if (slug == "fanatec") im = Fanatec();
            }
            catch { im = null; }
            fromSoftware[slug] = im;
            return im;
        }

        static IEnumerable<string> ProgramDirs()
        {
            yield return Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            yield return Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            yield return @"C:\Program Files";
            yield return @"C:\Program Files (x86)";
        }

        static Image Moza()
        {
            foreach (var d in ProgramDirs())
            {
                string exe = Path.Combine(d, @"MOZA Pit House\MOZA Pit House.exe");
                if (File.Exists(exe)) { var b = ShellIcon.Get(exe, 256); if (b != null) return b; }
            }
            return null;
        }

        // Fanatec: emblema "F" (ícone do app oficial) + logotipo em texto, ambos do software Fanatec instalado
        static Image Fanatec()
        {
            foreach (var d in ProgramDirs())
            {
                string assets = Path.Combine(d, @"Fanatec\FanatecUI\UI\data\flutter_assets\assets");
                string word = Path.Combine(assets, @"common\logo_w.png"), ico = Path.Combine(assets, @"windows\app_icon.ico");
                if (!File.Exists(word)) continue;
                var bmp = new Bitmap(256, 256);
                using (var g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    using (var path = Img.Rounded(new Rectangle(4, 4, 248, 248), 44))
                    {
                        using (var br = new LinearGradientBrush(new Point(0, 0), new Point(0, 256), Color.FromArgb(30, 30, 34), Color.FromArgb(8, 8, 10))) g.FillPath(br, path);
                        using (var pen = new Pen(Color.FromArgb(60, 255, 255, 255), 2)) g.DrawPath(pen, path);
                    }
                    if (File.Exists(ico))
                        using (var icon = new Icon(ico, 64, 64)) using (var ib = icon.ToBitmap()) g.DrawImage(ib, 68, 34, 120, 120);
                    using (var w = Image.FromFile(word))
                    {
                        float s = 200f / w.Width;
                        g.DrawImage(w, (256 - 200) / 2f, 176, 200, w.Height * s);
                    }
                }
                return bmp;
            }
            return null;
        }
    }
}
