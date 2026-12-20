// SimRig Setups - busca de jogos instalados (C# 5 / .NET Framework 4.x)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace SimRigSetups
{
    public class FoundGame
    {
        public string Name;
        public string InstallDir;
        public string SteamAppId;      // vazio quando não é Steam
        public string SteamRoot;       // pasta do Steam (para logos e userdata)
        public string MainExe;
        public bool Known;             // configuração conhecida pelo app
        public bool Racing;
        public string KnownNote;       // aviso específico do jogo
        public List<string> Files = new List<string>();
        public List<string> Processes = new List<string>();
        public string ImportDir, ImportPattern;
        public bool AlreadyAdded;
        public Image Thumb;            // miniatura para a lista
        public bool DetailsDone;
    }

    public static class Scanner
    {
        static readonly string Docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        static readonly string Local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        static readonly string Roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

        static readonly Regex RacingWords = new Regex(@"(?i)corsa|racing|race|rally|\bf1\b|f1[ _]|formula|kart|le mans|iracing|rfactor|automobilista|forza|dirt|\bwrc\b|beamng|raceroom|project cars|pcars|nascar|motorsport|grid|gran turismo|speed|drift|tourist trophy|truck|euro truck|richard burns|ride\b|motogp|wreckfest");
        static readonly Regex ExeBlacklist = new Regex(@"(?i)unins|crash|report|setup|redist|vcredist|dxsetup|installer|helper|anticheat|easyanticheat|launcher\.exe|bssndrpt|pluginsadapter|start_protected|egodumper|uninstall|update|server|editor|showroom|steamstatistics|wow_helper|ue4prereq|dotnet|vc_|cefprocess|bugsplat|patch");

        // ---------- base de jogos conhecidos ----------
        // devolve true quando sabe configurar o jogo sozinho
        static bool ApplyKnown(FoundGame f)
        {
            string id = f.SteamAppId ?? "";
            string dir = f.InstallDir;
            Func<string, string> D = rel => Path.Combine(dir, rel);
            switch (id)
            {
                case "2399420":
                    f.Name = "Le Mans Ultimate";
                    f.Files.Add(D(@"UserData\player\direct input.json")); f.Files.Add(D(@"UserData\player\current controls.json"));
                    f.Processes.Add("Le Mans Ultimate"); return true;
                case "3058630":
                    f.Name = "Assetto Corsa EVO";
                    string ace = Store.AceDir();
                    f.Files.Add(Path.Combine(ace, "input_devices.inputdeviceconfiguration"));
                    f.Files.Add(Path.Combine(ace, "input_keyboard.keyboardinputconfiguration"));
                    f.Files.Add(Path.Combine(ace, "input_settings.inputsettings"));
                    f.Processes.Add("AssettoCorsaEVO"); return true;
                case "805550":
                    f.Name = "Assetto Corsa Competizione";
                    f.Files.Add(Path.Combine(Docs, @"Assetto Corsa Competizione\Config\controls.json"));
                    f.Processes.Add("AC2-Win64-Shipping"); f.Processes.Add("acc");
                    f.ImportDir = Path.Combine(Docs, @"Assetto Corsa Competizione\Customs\Controls"); f.ImportPattern = "*.json"; return true;
                case "244210":
                    f.Name = "Assetto Corsa";
                    f.Files.Add(Path.Combine(Docs, @"Assetto Corsa\cfg\controls.ini"));
                    f.Processes.Add("acs"); f.Processes.Add("acs_x86");
                    f.ImportDir = Path.Combine(Docs, @"Assetto Corsa\cfg\controllers\savedsetups"); f.ImportPattern = "*.ini"; return true;
                case "406350":
                    f.Name = "KartKraft";
                    f.Files.Add(Path.Combine(Local, @"project_k\Saved\Config\WindowsNoEditor\Input.ini"));
                    f.Processes.Add("project_k-Win64-Shipping"); f.Processes.Add("project_k"); return true;
                case "3059520": case "2488620": case "2108330": case "1692250": case "1080110": case "928600":
                    // F1 (EA/Codemasters): os mapeamentos ficam no perfil do jogo, salvo pelo Steam
                    var prof = SteamUserFiles(f, "remote", "savegame@profile*");
                    if (prof.Count == 0) return false;
                    f.Files.AddRange(prof);
                    f.KnownNote = L.T("note_f1", "Nos jogos de F1 os controles ficam no perfil do jogo, que também guarda assistências e outras opções: cada setup troca o perfil inteiro. Deixe a Nuvem do Steam ligada só se carregar setups com o Steam aberto.");
                    return true;
            }
            // iRacing (fora do Steam)
            if (File.Exists(D("iRacingSim64DX11.exe")) || File.Exists(D("iRacingUI.exe")))
            {
                f.Name = "iRacing";
                f.Files.Add(Path.Combine(Docs, @"iRacing\controls.cfg")); f.Files.Add(Path.Combine(Docs, @"iRacing\joyCalib.yaml"));
                f.Processes.Add("iRacingSim64DX11"); f.Processes.Add("iRacingUI"); f.Racing = true; return true;
            }
            return false;
        }

        static List<string> SteamUserFiles(FoundGame f, string sub, string pattern)
        {
            var res = new List<string>();
            if (string.IsNullOrEmpty(f.SteamRoot)) return res;
            string ud = Path.Combine(f.SteamRoot, "userdata");
            if (!Directory.Exists(ud)) return res;
            // conta Steam usada mais recentemente com esse jogo
            var dirs = Directory.GetDirectories(ud).Select(u => Path.Combine(u, f.SteamAppId, sub)).Where(Directory.Exists)
                .OrderByDescending(Directory.GetLastWriteTime).ToList();
            if (dirs.Count == 0) return res;
            res.AddRange(Directory.GetFiles(dirs[0], pattern).OrderBy(x => x));
            return res;
        }

        // ---------- busca ----------
        public static List<FoundGame> ScanFolder(string root, Action<string> progress)
        {
            var found = new Dictionary<string, FoundGame>(StringComparer.OrdinalIgnoreCase);
            root = Path.GetFullPath(root);

            // 1) bibliotecas Steam dentro da pasta escolhida
            foreach (var lib in SteamLibrariesUnder(root))
            {
                if (progress != null) progress(L.F("scan_reading_lib", "Lendo biblioteca Steam: {0}", lib));
                string steamapps = Path.Combine(lib, "steamapps");
                string steamRoot = FindSteamRoot();
                foreach (var acf in SafeFiles(steamapps, "appmanifest_*.acf"))
                {
                    string txt; try { txt = File.ReadAllText(acf, Encoding.UTF8); } catch { continue; }
                    string id = Vdf(txt, "appid"), name = Vdf(txt, "name"), inst = Vdf(txt, "installdir");
                    if (id == null || inst == null || id == "228980") continue;   // redistribuíveis do Steam
                    string dir = Path.Combine(steamapps, "common", inst);
                    if (!Directory.Exists(dir) || found.ContainsKey(dir)) continue;
                    found[dir] = new FoundGame { Name = Clean(name ?? inst), InstallDir = dir, SteamAppId = id, SteamRoot = steamRoot };
                }
            }

            // 2) outras pastas com executáveis (jogos fora do Steam)
            if (progress != null) progress(L.F("scan_searching_in", "Procurando jogos em {0} …", root));
            foreach (var dir in CandidateDirs(root))
            {
                if (found.ContainsKey(dir) || found.Keys.Any(k => dir.StartsWith(k + "\\", StringComparison.OrdinalIgnoreCase))) continue;
                found[dir] = new FoundGame { Name = Path.GetFileName(dir), InstallDir = dir };
            }

            // 3) completa cada jogo
            var list = new List<FoundGame>();
            foreach (var f in found.Values)
            {
                if (progress != null) progress(L.F("scan_analyzing", "Analisando {0} …", f.Name));
                f.Known = ApplyKnown(f);
                f.Racing = f.Racing || f.Known || RacingWords.IsMatch(f.Name);
                f.AlreadyAdded = Store.Games.Any(g => string.Equals(g.Name, f.Name, StringComparison.OrdinalIgnoreCase)
                                                     || g.Files.Any(x => f.Files.Any(y => string.Equals(x, y, StringComparison.OrdinalIgnoreCase))));
                if (f.Racing) EnsureDetails(f);   // os demais só quando forem exibidos
                list.Add(f);
            }
            return list.OrderByDescending(x => x.Known).ThenByDescending(x => x.Racing).ThenBy(x => x.Name).ToList();
        }

        // executável principal, processo e miniatura (parte mais lenta da análise)
        public static void EnsureDetails(FoundGame f)
        {
            if (f.DetailsDone) return;
            f.DetailsDone = true;
            f.MainExe = MainExe(f.InstallDir);
            if (f.Processes.Count == 0 && f.MainExe != null) f.Processes.Add(Path.GetFileNameWithoutExtension(f.MainExe));
            f.Thumb = SmallLogo(f);
        }

        // pasta de instalação de um jogo Steam (qualquer biblioteca), ou null
        public static string SteamGameDir(string appId)
        {
            string sr = FindSteamRoot();
            if (sr == null) return null;
            var libs = new List<string> { sr };
            try { foreach (Match m in Regex.Matches(File.ReadAllText(Path.Combine(sr, @"steamapps\libraryfolders.vdf")), "\"path\"\\s+\"(.*?)\"")) libs.Add(m.Groups[1].Value.Replace("\\\\", "\\")); } catch { }
            foreach (var lib in libs.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                string acf = Path.Combine(lib, "steamapps", "appmanifest_" + appId + ".acf");
                if (!File.Exists(acf)) continue;
                string inst = null; try { inst = Vdf(File.ReadAllText(acf, Encoding.UTF8), "installdir"); } catch { }
                if (inst != null) { string dir = Path.Combine(lib, "steamapps", "common", inst); if (Directory.Exists(dir)) return dir; }
            }
            return null;
        }

        // jogos padrão sem logo/banner (instalação nova): copia a arte do cache do Steam do próprio usuário
        static readonly Dictionary<string, string> DefaultAppIds = new Dictionary<string, string> { { "lmu", "2399420" }, { "acevo", "3058630" }, { "acc", "805550" }, { "ac", "244210" } };
        public static void EnsureDefaultArt()
        {
            string sr = FindSteamRoot();
            if (sr == null) return;
            foreach (var g in Store.Games)
            {
                string appId;
                if (!DefaultAppIds.TryGetValue(g.Id, out appId)) continue;
                bool hasLogo = !string.IsNullOrEmpty(g.Logo) && File.Exists(Path.Combine(Store.LogosDir, g.Logo));
                bool hasHeader = !string.IsNullOrEmpty(g.Header) && File.Exists(Path.Combine(Store.LogosDir, g.Header));
                if (hasLogo && hasHeader) continue;
                var f = new FoundGame { Name = g.Name, SteamAppId = appId, SteamRoot = sr };
                string sl = SteamArt(f, "logo.png"), sh = SteamArt(f, "library_header.jpg") ?? SteamArt(f, "header.jpg");
                if (!hasLogo && sl != null && !string.IsNullOrEmpty(g.Logo)) File.Copy(sl, Path.Combine(Store.LogosDir, g.Logo), true);
                if (!hasHeader && sh != null && !string.IsNullOrEmpty(g.Header)) File.Copy(sh, Path.Combine(Store.LogosDir, g.Header), true);
            }
        }

        static string Clean(string s) { return s.Replace("™", "").Replace("®", "").Replace("  ", " ").Trim(); }

        static string Vdf(string txt, string key)
        {
            var m = Regex.Match(txt, "\"" + key + "\"\\s+\"(.*?)\"", RegexOptions.IgnoreCase);
            return m.Success ? m.Groups[1].Value.Replace("\\\\", "\\") : null;
        }

        public static string FindSteamRoot()
        {
            foreach (var p in new[] { @"C:\Program Files (x86)\Steam", @"C:\Program Files\Steam" })
                if (Directory.Exists(Path.Combine(p, "steamapps"))) return p;
            try
            {
                var v = Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string;
                if (!string.IsNullOrEmpty(v)) return v.Replace('/', '\\');
            }
            catch { }
            return null;
        }

        static IEnumerable<string> SteamLibrariesUnder(string root)
        {
            var libs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            // bibliotecas registradas no Steam
            string sr = FindSteamRoot();
            if (sr != null)
            {
                libs.Add(sr);
                string vdf = Path.Combine(sr, @"steamapps\libraryfolders.vdf");
                try { foreach (Match m in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s+\"(.*?)\"")) libs.Add(m.Groups[1].Value.Replace("\\\\", "\\")); } catch { }
            }
            // pastas comuns dentro da raiz escolhida
            foreach (var guess in new[] { "", "SteamLibrary", "Steam", @"Program Files (x86)\Steam", @"Program Files\Steam", @"Games\Steam", @"Games\SteamLibrary" })
                if (Directory.Exists(Path.Combine(root, guess, "steamapps"))) libs.Add(Path.GetFullPath(Path.Combine(root, guess)));
            // a própria pasta escolhida pode ser "steamapps" ou "common"
            string r = root.TrimEnd('\\');
            if (r.EndsWith("\\steamapps", StringComparison.OrdinalIgnoreCase)) libs.Add(Path.GetDirectoryName(r));
            if (r.EndsWith("\\steamapps\\common", StringComparison.OrdinalIgnoreCase)) libs.Add(Path.GetDirectoryName(Path.GetDirectoryName(r)));
            string rootSlash = r + "\\";
            // só as bibliotecas que estão dentro da pasta escolhida (ou que a contêm)
            return libs.Where(l => Directory.Exists(Path.Combine(l, "steamapps")) &&
                (l.StartsWith(rootSlash, StringComparison.OrdinalIgnoreCase) || string.Equals(l.TrimEnd('\\'), r, StringComparison.OrdinalIgnoreCase)
                 || rootSlash.StartsWith(l.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase)));
        }

        static readonly Regex SkipDirs = new Regex(@"(?i)^(windows|programdata|users|\$recycle\.bin|system volume information|recovery|perflogs|msocache|intel|amd|nvidia|nvidia corporation|microsoft.*|windowsapps|common files|internet explorer|windows .*|reference assemblies|dotnet|packages|drivers|onedrive|steamapps|steam|steamlibrary|config|temp|tmp|\.git|node_modules|backup.*|google|mozilla.*|adobe|autodesk|corel|hp|realtek|asus|razer|logitech|7-zip|winrar|java|python.*|git)$");
        static readonly Regex ContainerDirs = new Regex(@"(?i)^(program files|program files \(x86\)|games|jogos|epic games|ea games|gog games|gog galaxy|ubisoft|ubisoft game launcher|xboxgames|origin games|rockstar games|riot games|battle\.net|kunos simulazioni|codemasters|ea|electronic arts|studio 397|image space incorporated|reiza studios|iracing\.com motorsport simulations)$");

        // pastas que parecem ser jogos: filhas da raiz ou de "pastas-contêiner" (Program Files, Games, Epic Games…)
        static IEnumerable<string> CandidateDirs(string root)
        {
            var res = new List<string>();
            var queue = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>(root, 0) };
            while (queue.Count > 0)
            {
                var cur = queue[0]; queue.RemoveAt(0);
                foreach (var d in SafeDirs(cur.Key))
                {
                    string n = Path.GetFileName(d);
                    if (SkipDirs.IsMatch(n)) continue;
                    if (ContainerDirs.IsMatch(n) && cur.Value < 2) { queue.Add(new KeyValuePair<string, int>(d, cur.Value + 1)); continue; }
                    if (HasExe(d, 3)) res.Add(d);
                }
            }
            return res;
        }

        static bool HasExe(string dir, int depth)
        {
            if (SafeFiles(dir, "*.exe").Any(x => !ExeBlacklist.IsMatch(Path.GetFileName(x)))) return true;
            if (depth <= 0) return false;
            foreach (var d in SafeDirs(dir)) if (HasExe(d, depth - 1)) return true;
            return false;
        }

        // exe principal: prefere "*-Win64-Shipping", depois o maior executável que não seja utilitário
        public static string MainExe(string dir)
        {
            var exes = new List<string>();
            Collect(dir, "*.exe", 4, exes);
            exes = exes.Where(x => !ExeBlacklist.IsMatch(Path.GetFileName(x)) && x.IndexOf("\\Engine\\", StringComparison.OrdinalIgnoreCase) < 0
                                   && x.IndexOf("\\sdk\\", StringComparison.OrdinalIgnoreCase) < 0 && x.IndexOf("\\extension\\", StringComparison.OrdinalIgnoreCase) < 0
                                   && x.IndexOf("\\Support\\", StringComparison.OrdinalIgnoreCase) < 0).ToList();
            var ship = exes.FirstOrDefault(x => x.EndsWith("-Win64-Shipping.exe", StringComparison.OrdinalIgnoreCase));
            if (ship != null) return ship;
            return exes.OrderByDescending(x => { try { return new FileInfo(x).Length; } catch { return 0L; } }).FirstOrDefault();
        }

        static void Collect(string dir, string pattern, int depth, List<string> acc)
        {
            acc.AddRange(SafeFiles(dir, pattern));
            if (depth <= 0 || acc.Count > 400) return;
            foreach (var d in SafeDirs(dir)) Collect(d, pattern, depth - 1, acc);
        }

        static string[] SafeFiles(string dir, string pattern) { try { return Directory.GetFiles(dir, pattern); } catch { return new string[0]; } }
        static string[] SafeDirs(string dir)
        {
            try { return Directory.GetDirectories(dir).Where(d => (new DirectoryInfo(d).Attributes & (FileAttributes.ReparsePoint | FileAttributes.System)) == 0).ToArray(); }
            catch { return new string[0]; }
        }

        // ---------- sugestão de arquivos de controle para jogos desconhecidos ----------
        static readonly Regex CtrlName = new Regex(@"(?i)control|input|binding|joystick|wheel|keymap|actionmap|controller|mapping|ffb|forcefeedback");
        static readonly Regex CtrlExt = new Regex(@"(?i)^\.(ini|json|xml|cfg|yaml|yml|txt|dat|bin|sav|inputsettings|inputdeviceconfiguration|keyboardinputconfiguration)$");
        static readonly Regex NoiseDir = new Regex(@"(?i)\\(logs?|crash\w*|cache\w*|shadercache|webcache|screenshots?|replays?|telemetry|presets|defaults?|localization|movies|content|paks?|engine|redist\w*|support|sdk|plugins|binaries)\\");

        public static void SuggestFiles(FoundGame f)
        {
            if (f.Known) return;
            var roots = new List<string> { f.InstallDir };
            var names = new List<string> { f.Name, Path.GetFileName(f.InstallDir) };
            // projetos Unreal: <instalação>\<Projeto>\Binaries → %LOCALAPPDATA%\<Projeto>\Saved
            if (f.MainExe != null)
            {
                var bin = f.MainExe.IndexOf("\\Binaries\\", StringComparison.OrdinalIgnoreCase);
                if (bin > 0) names.Add(Path.GetFileName(f.MainExe.Substring(0, bin)));
                names.Add(Path.GetFileNameWithoutExtension(f.MainExe).Replace("-Win64-Shipping", ""));
            }
            foreach (var n in names.Distinct(StringComparer.OrdinalIgnoreCase))
                foreach (var b in new[] { Docs, Path.Combine(Docs, "My Games"), Local, Roaming, Path.Combine(Local, "..", "LocalLow") })
                {
                    string p = Path.Combine(b, n);
                    if (Directory.Exists(p)) roots.Add(Path.GetFullPath(p));
                }
            var cands = new List<KeyValuePair<string, int>>();
            foreach (var r in roots.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                var files = new List<string>(); Collect(r, "*.*", 5, files);
                foreach (var file in files)
                {
                    string fn = Path.GetFileName(file);
                    if (!CtrlName.IsMatch(fn) || !CtrlExt.IsMatch(Path.GetExtension(file)) || NoiseDir.IsMatch(file)) continue;
                    long len; try { len = new FileInfo(file).Length; } catch { continue; }
                    if (len < 10 || len > 2 * 1024 * 1024) continue;
                    int score = 0;
                    if (Regex.IsMatch(fn, @"(?i)control|binding|actionmap|keymap|mapping")) score += 3;
                    if (Regex.IsMatch(fn, @"(?i)input|controller|joystick|wheel")) score += 2;
                    if (file.StartsWith(f.InstallDir, StringComparison.OrdinalIgnoreCase)) score -= 1;   // pasta do jogo costuma ter arquivos padrão
                    if (Regex.IsMatch(file, @"(?i)\\(userdata|player|saved|config|cfg|settings)\\")) score += 2;
                    try { if (File.GetLastWriteTime(file) > DateTime.Now.AddYears(-1)) score += 1; } catch { }
                    cands.Add(new KeyValuePair<string, int>(file, score));
                }
            }
            foreach (var c in cands.OrderByDescending(c => c.Value).Take(6)) if (c.Value >= 3) f.Files.Add(c.Key);
        }

        // ---------- logos ----------
        public static string SteamArt(FoundGame f, string fileName)
        {
            if (string.IsNullOrEmpty(f.SteamAppId) || f.SteamRoot == null) return null;
            string d = Path.Combine(f.SteamRoot, @"appcache\librarycache", f.SteamAppId);
            if (!Directory.Exists(d)) return null;
            try { return Directory.GetFiles(d, fileName, SearchOption.AllDirectories).FirstOrDefault(); } catch { return null; }
        }

        static Image SmallLogo(FoundGame f)
        {
            string p = SteamArt(f, "library_header.jpg") ?? SteamArt(f, "header.jpg") ?? SteamArt(f, "logo.png");
            if (p != null) { try { using (var im = Image.FromFile(p)) return new Bitmap(im, new Size(184, 86)); } catch { } }
            if (f.MainExe != null) return ShellIcon.Get(f.MainExe, 96);
            return null;
        }

        // copia logo e banner para a pasta logos\ do app; devolve (logo, banner)
        public static string[] InstallArt(FoundGame f, string id)
        {
            string logo = null, header = null;
            string sl = SteamArt(f, "logo.png"), sh = SteamArt(f, "library_header.jpg") ?? SteamArt(f, "header.jpg");
            if (sl != null) { logo = "game_" + id + ".png"; File.Copy(sl, Path.Combine(Store.LogosDir, logo), true); }
            if (sh != null) { header = "header_" + id + ".jpg"; File.Copy(sh, Path.Combine(Store.LogosDir, header), true); }
            if (logo == null && f.MainExe != null)
            {
                var ic = ShellIcon.Get(f.MainExe, 256);
                if (ic != null) { logo = "game_" + id + ".png"; ic.Save(Path.Combine(Store.LogosDir, logo), ImageFormat.Png); }
            }
            return new[] { logo, header };
        }
    }

    // ícone em alta resolução de um .exe (mesmo método do Explorer)
    public static class ShellIcon
    {
        [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellItemImageFactory { void GetImage(SIZE size, int flags, out IntPtr phbm); }
        [StructLayout(LayoutKind.Sequential)] struct SIZE { public int cx, cy; public SIZE(int x, int y) { cx = x; cy = y; } }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
        static extern void SHCreateItemFromParsingName(string path, IntPtr pbc, [MarshalAs(UnmanagedType.LPStruct)] Guid riid, out IShellItemImageFactory ppv);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);

        public static Bitmap Get(string path, int size)
        {
            try
            {
                IShellItemImageFactory f;
                SHCreateItemFromParsingName(path, IntPtr.Zero, new Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), out f);
                IntPtr hb; f.GetImage(new SIZE(size, size), 0x1 | 0x4, out hb);
                using (var bmp = Image.FromHbitmap(hb))
                {
                    var bd = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.ReadOnly, bmp.PixelFormat);
                    Bitmap copy;
                    using (var withAlpha = new Bitmap(bmp.Width, bmp.Height, bd.Stride, PixelFormat.Format32bppArgb, bd.Scan0)) copy = new Bitmap(withAlpha);
                    bmp.UnlockBits(bd); DeleteObject(hb);
                    return copy;
                }
            }
            catch { return null; }
        }
    }
}
