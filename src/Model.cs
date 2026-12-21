// SimRig Setups - modelo de dados e operações de arquivo (C# 5 / .NET Framework 4.x)
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Xml.Serialization;

namespace SimRigSetups
{
    public class GameDef
    {
        public string Id;
        public string Name;
        public string Logo;      // arquivo em logos\ (wordmark transparente)
        public string Header;    // arquivo em logos\ (banner)
        public List<string> ProcessNames = new List<string>();
        public List<string> Files = new List<string>();  // caminhos completos dos arquivos de controle
        public string ImportDir;      // pasta onde o próprio jogo/Content Manager guarda perfis prontos (opcional)
        public string ImportPattern;  // ex.: *.ini  — cada arquivo vira um setup (equivale ao 1º arquivo da lista)
    }

    public class ProfileMeta
    {
        public string Name;
        public string Brand;
        public string Base;
        public string Rim;
        public string Notes;
        public DateTime Created;
        public DateTime Updated;
        public DateTime LastLoaded;
        [XmlIgnore] public string Folder;
        [XmlIgnore] public string GameId;
    }

    public class AppState
    {
        public List<string> ActiveKeys = new List<string>();   // "gameId|pastaDoPerfil"
        public string LastGame;
        public string Language;   // código do idioma escolhido (vazio = idioma do Windows)
        public string AccentColor; // cor de destaque (#RRGGBB); vazio = vermelho padrão
    }

    public static class Store
    {
        public static string Root;
        public static string LogosDir { get { return Path.Combine(Root, "logos"); } }
        public static string ProfilesDir { get { return Path.Combine(Root, "perfis"); } }
        public static string BackupsDir { get { return Path.Combine(Root, "backups"); } }
        static string GamesFile { get { return Path.Combine(Root, "jogos.xml"); } }
        static string StateFile { get { return Path.Combine(Root, "estado.xml"); } }
        public const string MetaName = "perfil.xml";
        public const string FilesSub = "arquivos";
        public const int MaxBackupsPerGame = 30;

        public static List<GameDef> Games = new List<GameDef>();
        public static AppState State = new AppState();

        public static string[] DefaultBrands { get { return Brands.Known; } }

        // Onde guardar os dados: na pasta do app (modo portátil) se der para gravar nela,
        // senão em Documentos\SimRig Setups (ex.: app instalado em "Arquivos de Programas").
        public static string ChooseDataRoot(string exeDir)
        {
            if (File.Exists(Path.Combine(exeDir, "jogos.xml")) || Directory.Exists(Path.Combine(exeDir, "perfis"))) return exeDir;
            try
            {
                string probe = Path.Combine(exeDir, ".gravavel.tmp");
                File.WriteAllText(probe, "ok"); File.Delete(probe);
                return exeDir;
            }
            catch
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "SimRig Setups");
            }
        }

        public static void Init(string root)
        {
            Root = root;
            Directory.CreateDirectory(LogosDir);
            Directory.CreateDirectory(ProfilesDir);
            Directory.CreateDirectory(BackupsDir);
            if (File.Exists(GamesFile)) Games = Load<List<GameDef>>(GamesFile) ?? new List<GameDef>();
            else { Games = DefaultGames(); SaveGames(); }
            if (File.Exists(StateFile)) State = Load<AppState>(StateFile) ?? new AppState();
            if (ApplyImportDefaults()) SaveGames();
            if (FixKnownPaths()) SaveGames();
            try { Scanner.EnsureDefaultArt(); } catch { }
        }

        // pastas de perfis já conhecidas (também atualiza jogos.xml criados por versões anteriores)
        static bool ApplyImportDefaults()
        {
            string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            bool changed = false;
            foreach (var g in Games)
            {
                if (!string.IsNullOrEmpty(g.ImportDir)) continue;
                if (g.Id == "ac") { g.ImportDir = Path.Combine(docs, @"Assetto Corsa\cfg\controllers\savedsetups"); g.ImportPattern = "*.ini"; changed = true; }
                if (g.Id == "acc") { g.ImportDir = Path.Combine(docs, @"Assetto Corsa Competizione\Customs\Controls"); g.ImportPattern = "*.json"; changed = true; }
            }
            return changed;
        }

        // ---------- importação de perfis existentes ----------
        public class ImportResult { public List<string> Imported = new List<string>(); public List<string> Skipped = new List<string>(); }

        public static ImportResult ImportExisting(GameDef g)
        {
            var res = new ImportResult();
            if (string.IsNullOrEmpty(g.ImportDir) || !Directory.Exists(g.ImportDir) || g.Files.Count == 0) return res;
            var existing = Profiles(g);
            foreach (var f in Directory.GetFiles(g.ImportDir, string.IsNullOrEmpty(g.ImportPattern) ? "*.*" : g.ImportPattern).OrderBy(x => x))
            {
                string name = Path.GetFileNameWithoutExtension(f);
                string tag = "Importado de: " + f;
                if (existing.Any(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase) || (p.Notes ?? "").Contains(tag)))
                { res.Skipped.Add(name); continue; }

                var meta = GuessMeta(name);
                meta.Notes = tag;
                string baseDir = GameProfilesDir(g);
                Directory.CreateDirectory(baseDir);
                string folder = Path.Combine(baseDir, Safe(name)); int n = 2;
                while (Directory.Exists(folder)) folder = Path.Combine(baseDir, Safe(name) + " (" + (n++) + ")");
                string fd = Path.Combine(folder, FilesSub);
                Directory.CreateDirectory(fd);
                File.Copy(f, Path.Combine(fd, StoredName(g, 0)), true);
                meta.Created = meta.Updated = File.GetLastWriteTime(f);
                meta.Folder = folder; meta.GameId = g.Id;
                Save(Path.Combine(folder, MetaName), meta);
                res.Imported.Add(name);
            }
            return res;
        }

        // Content Manager (Assetto Corsa) anota no controls.ini qual preset está carregado:
        // [__LAUNCHER_CM] PRESET_NAME=savedsetups\X.ini  PRESET_CHANGED=0/1
        public static string CmPresetName(GameDef g, out bool changed)
        {
            changed = false;
            if (g.Files.Count == 0) return null;
            return CmPresetFromFile(g.Files[0], out changed);
        }
        // mesmo dado, lido do arquivo guardado num setup do app
        public static string CmPresetOfProfile(GameDef g, ProfileMeta p)
        {
            bool ch;
            if (g.Files.Count == 0) return null;
            return CmPresetFromFile(Path.Combine(p.Folder, FilesSub, StoredName(g, 0)), out ch);
        }
        public static string CmPresetFromFile(string path, out bool changed)
        {
            changed = false;
            if (!path.EndsWith(".ini", StringComparison.OrdinalIgnoreCase) || !File.Exists(path)) return null;
            string name = null; bool inSec = false;
            foreach (var raw in File.ReadAllLines(path))
            {
                string l = raw.Trim();
                if (l.StartsWith("[")) { inSec = l.Equals("[__LAUNCHER_CM]", StringComparison.OrdinalIgnoreCase); continue; }
                if (!inSec) continue;
                if (l.StartsWith("PRESET_NAME=", StringComparison.OrdinalIgnoreCase)) name = l.Substring(12).Trim();
                else if (l.StartsWith("PRESET_CHANGED=", StringComparison.OrdinalIgnoreCase)) changed = l.Substring(15).Trim() == "1";
            }
            return string.IsNullOrEmpty(name) ? null : Path.GetFileNameWithoutExtension(name);
        }

        // tenta deduzir marca / base / aro pelo nome do perfil (o usuário pode editar depois)
        public static ProfileMeta GuessMeta(string name)
        {
            var m = new ProfileMeta { Name = name };
            string u = " " + name.ToUpperInvariant() + " ";
            string[][] bases = {
                new[]{"Moza","R16 Ultra","R16"}, new[]{"Moza","R21 Ultra","R21"}, new[]{"Moza","R12","R12"}, new[]{"Moza","R9","R9"}, new[]{"Moza","R5","R5"},
                new[]{"Thrustmaster","T818","T818"}, new[]{"Thrustmaster","T-GT II","T-GT"}, new[]{"Thrustmaster","T300 RS","T300"}, new[]{"Thrustmaster","T500 RS","T500"},
                new[]{"Fanatec","CSL DD","CSL DD"}, new[]{"Fanatec","DD Pro","DD PRO"}, new[]{"Fanatec","ClubSport DD","CLUBSPORT DD"},
                new[]{"Logitech","G923","G923"}, new[]{"Logitech","G29","G29"}, new[]{"Logitech","G920","G920"},
                new[]{"Simagic","Alpha","ALPHA"}, new[]{"Razer","Wolverine","WOLVERINE"}
            };
            foreach (var b in bases) if (u.Contains(b[2])) { m.Brand = b[0]; m.Base = b[1]; break; }
            if (m.Brand == null)
            {
                if (u.Contains("MOZA")) m.Brand = "Moza";
                else if (u.Contains("THRUSTMASTER")) m.Brand = "Thrustmaster";
                else if (u.Contains("FANATEC")) m.Brand = "Fanatec";
                else if (u.Contains("RAZER")) m.Brand = "Razer";
                else if (u.Contains("LOGITECH")) m.Brand = "Logitech";
                else if (u.Contains("SIMAGIC")) m.Brand = "Simagic";
                else if (u.Contains("SIMUCUBE")) m.Brand = "Simucube";
                else if (u.Contains("ASETEK")) m.Brand = "Asetek";
                else if (u.Contains("CAMMUS")) m.Brand = "Cammus";
                else if (u.Contains(" PXN")) m.Brand = "PXN";
                else if (u.Contains("CONSPIT")) m.Brand = "Conspit";
                else if (u.Contains("TURTLE BEACH")) m.Brand = "Turtle Beach";
                else if (u.Contains("HEUSINKVELD")) m.Brand = "Heusinkveld";
                else if (u.Contains("XBOX") || u.Contains("GAMEPAD")) m.Brand = "Outro";
            }
            string[][] rims = {
                new[]{"SF1000","SF1000"}, new[]{"HYPER CAR","Hypercar"}, new[]{"HYPERCAR","Hypercar"}, new[]{"KS PRO","KS Pro"}, new[]{"CS PRO","CS Pro"},
                new[]{"FSR 2","FSR2"}, new[]{"FSR2","FSR2"}, new[]{"GS V2","GS V2P"}, new[]{" ES ","ES"},new[]{"EVO R32","EVO R32"}, new[]{"F1 2011","F1 2011"},
                new[]{"458","Ferrari 458 Italia"}, new[]{"488","Ferrari 488 Challenge"}, new[]{"GTRS","GT RS"}, new[]{"GT3","GT3"}, new[]{"WOLVERINE","Wolverine V3 Pro"}
            };
            foreach (var r in rims) if (u.Contains(r[0])) { m.Rim = r[1]; break; }
            return m;
        }

        // AC EVO: versões recentes gravam em "Saved Games\ACE" (antes era Documentos\ACE).
        // Usa a pasta cujos controles foram gravados por último.
        public static string AceDir()
        {
            string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            string saved = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Saved Games");
            string best = null; DateTime bt = DateTime.MinValue;
            foreach (var d in new[] { Path.Combine(saved, "ACE"), Path.Combine(docs, "ACE") })
            {
                string f = Path.Combine(d, "input_devices.inputdeviceconfiguration");
                try { if (File.Exists(f) && File.GetLastWriteTime(f) > bt) { bt = File.GetLastWriteTime(f); best = d; } } catch { }
            }
            return best ?? Path.Combine(saved, "ACE");
        }

        // jogos cujos arquivos de controle mudaram de lugar numa atualização do próprio jogo
        public static List<string> PathFixes = new List<string>();
        static bool FixKnownPaths()
        {
            bool changed = false;
            string ace = null;
            foreach (var g in Games)
                for (int i = 0; i < g.Files.Count; i++)
                {
                    string f = g.Files[i] ?? "", dir = Path.GetDirectoryName(f) ?? "", fn = Path.GetFileName(f);
                    if (!string.Equals(Path.GetFileName(dir), "ACE", StringComparison.OrdinalIgnoreCase) || !fn.StartsWith("input_", StringComparison.OrdinalIgnoreCase)) continue;
                    if (ace == null) ace = AceDir();
                    if (string.Equals(dir.TrimEnd('\\'), ace.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) continue;
                    g.Files[i] = Path.Combine(ace, fn); changed = true;
                    if (!PathFixes.Contains(g.Name + "|" + ace)) PathFixes.Add(g.Name + "|" + ace);
                }
            return changed;
        }

        static List<GameDef> DefaultGames()
        {
            string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            var l = new List<GameDef>();
            var lmu = new GameDef { Id = "lmu", Name = "Le Mans Ultimate", Logo = "game_lmu.png", Header = "header_lmu.jpg" };
            lmu.ProcessNames.Add("Le Mans Ultimate");
            // LMU guarda os controles na própria pasta do jogo: procura em todas as bibliotecas Steam
            string lmuDir = Scanner.SteamGameDir("2399420") ?? @"C:\Program Files (x86)\Steam\steamapps\common\Le Mans Ultimate";
            lmu.Files.Add(Path.Combine(lmuDir, @"UserData\player\direct input.json"));
            lmu.Files.Add(Path.Combine(lmuDir, @"UserData\player\current controls.json"));
            l.Add(lmu);
            var evo = new GameDef { Id = "acevo", Name = "Assetto Corsa EVO", Logo = "game_acevo.png", Header = "header_acevo.jpg" };
            evo.ProcessNames.Add("AssettoCorsaEVO");
            string aceDir = AceDir();
            evo.Files.Add(Path.Combine(aceDir, "input_devices.inputdeviceconfiguration"));
            evo.Files.Add(Path.Combine(aceDir, "input_keyboard.keyboardinputconfiguration"));
            evo.Files.Add(Path.Combine(aceDir, "input_settings.inputsettings"));
            l.Add(evo);
            var acc = new GameDef { Id = "acc", Name = "Assetto Corsa Competizione", Logo = "game_acc.png", Header = "header_acc.jpg" };
            acc.ProcessNames.Add("AC2-Win64-Shipping"); acc.ProcessNames.Add("acc");
            acc.Files.Add(Path.Combine(docs, @"Assetto Corsa Competizione\Config\controls.json"));
            l.Add(acc);
            var ac = new GameDef { Id = "ac", Name = "Assetto Corsa", Logo = "game_ac.png", Header = "header_ac.jpg" };
            ac.ProcessNames.Add("acs"); ac.ProcessNames.Add("acs_x86");
            ac.Files.Add(Path.Combine(docs, @"Assetto Corsa\cfg\controls.ini"));
            l.Add(ac);
            return l;
        }

        // ---------- XML ----------
        public static T Load<T>(string path) where T : class
        {
            try { using (var s = File.OpenRead(path)) return (T)new XmlSerializer(typeof(T)).Deserialize(s); }
            catch { return null; }
        }
        public static void Save<T>(string path, T obj)
        {
            string tmp = path + ".tmp";
            using (var s = File.Create(tmp)) new XmlSerializer(typeof(T)).Serialize(s, obj);
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
        }
        public static void SaveGames() { Save(GamesFile, Games); }
        public static void SaveState() { Save(StateFile, State); }

        // ---------- utilidades ----------
        public static string Safe(string name)
        {
            var bad = Path.GetInvalidFileNameChars();
            var sb = new StringBuilder();
            foreach (char c in name.Trim()) sb.Append(bad.Contains(c) ? '_' : c);
            string r = sb.ToString().Trim('.', ' ');
            return r.Length == 0 ? "perfil" : r;
        }
        public static string Slug(string s)
        {
            var sb = new StringBuilder();
            foreach (char c in (s ?? "").ToLowerInvariant()) if (char.IsLetterOrDigit(c)) sb.Append(c);
            return sb.Length == 0 ? "x" : sb.ToString();
        }
        const string RemovedMarker = "_jogo-removido.txt";

        // remove o jogo da lista; os arquivos do próprio jogo nunca são tocados
        public static void RemoveGame(GameDef g, bool deleteSetups)
        {
            Games.Remove(g); SaveGames();
            State.ActiveKeys.RemoveAll(k => k.StartsWith(g.Id + "|"));
            if (State.LastGame == g.Id) State.LastGame = null;
            SaveState();
            string pd = GameProfilesDir(g), bd = Path.Combine(BackupsDir, g.Id);
            if (deleteSetups)
            {
                foreach (var d in new[] { pd, bd })
                    if (Directory.Exists(d))
                        Microsoft.VisualBasic.FileIO.FileSystem.DeleteDirectory(d, Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs, Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
            }
            else if (Directory.Exists(pd))
                File.WriteAllText(Path.Combine(pd, RemovedMarker), g.Name, Encoding.UTF8);   // permite reencontrar os setups depois
        }

        public static string NewGameId(string name)
        {
            // jogo removido antes com os setups guardados: reaproveita a mesma pasta
            if (Directory.Exists(ProfilesDir))
                foreach (var d in Directory.GetDirectories(ProfilesDir))
                {
                    string id0 = Path.GetFileName(d), mk = Path.Combine(d, RemovedMarker);
                    if (Games.Any(g => g.Id == id0) || !File.Exists(mk)) continue;
                    try { if (string.Equals(File.ReadAllText(mk).Trim(), name.Trim(), StringComparison.OrdinalIgnoreCase)) { File.Delete(mk); return id0; } } catch { }
                }
            string b = Slug(name), id = b; int i = 2;
            while (Games.Any(g => g.Id == id)) id = b + (i++);
            return id;
        }

        public static string GameProfilesDir(GameDef g) { return Path.Combine(ProfilesDir, g.Id); }

        public static List<ProfileMeta> Profiles(GameDef g)
        {
            var res = new List<ProfileMeta>();
            string dir = GameProfilesDir(g);
            if (!Directory.Exists(dir)) return res;
            foreach (var d in Directory.GetDirectories(dir))
            {
                var m = Load<ProfileMeta>(Path.Combine(d, MetaName));
                if (m == null) continue;
                m.Folder = d; m.GameId = g.Id;
                res.Add(m);
            }
            return res.OrderBy(p => p.Brand ?? "").ThenBy(p => p.Name).ToList();
        }

        public static List<string> RunningProcesses(GameDef g)
        {
            var r = new List<string>();
            foreach (var n in g.ProcessNames)
            {
                if (string.IsNullOrWhiteSpace(n)) continue;
                try { if (Process.GetProcessesByName(Path.GetFileNameWithoutExtension(n.Trim())).Length > 0) r.Add(n); } catch { }
            }
            return r;
        }

        // nome do arquivo dentro do perfil (prefixo evita colisão de nomes iguais em pastas diferentes)
        static string StoredName(GameDef g, int idx)
        {
            string fn = Path.GetFileName(g.Files[idx]);
            bool dup = g.Files.Where((f, i) => i != idx && Path.GetFileName(f).Equals(fn, StringComparison.OrdinalIgnoreCase)).Any();
            return dup ? (idx + "_" + fn) : fn;
        }

        // lê mesmo que o jogo, o OneDrive ou o antivírus esteja com o arquivo aberto
        public static byte[] ReadShared(string path)
        {
            for (int a = 0; ; a++)
            {
                try
                {
                    using (var s = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    using (var ms = new MemoryStream()) { s.CopyTo(ms); return ms.ToArray(); }
                }
                catch (IOException) { if (a >= 5) throw; Thread.Sleep(300); }
            }
        }

        // grava por cima (sem apagar a pasta antes: no OneDrive a exclusão pode terminar depois
        // da cópia e levar os arquivos novos junto) e confere o que ficou gravado
        static void WriteVerified(string dst, byte[] data)
        {
            for (int a = 0; ; a++)
            {
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(dst));
                    if (File.Exists(dst)) File.SetAttributes(dst, FileAttributes.Normal);
                    File.WriteAllBytes(dst, data);
                    if (File.Exists(dst) && ReadShared(dst).SequenceEqual(data)) return;
                }
                catch (IOException) { if (a >= 5) throw; }
                catch (UnauthorizedAccessException) { if (a >= 5) throw; }
                if (a >= 5) throw new IOException("Não foi possível confirmar a gravação de " + dst);
                Thread.Sleep(400);
            }
        }

        // copia os arquivos atuais do jogo para uma pasta; devolve os que não existiam
        static List<string> CopyGameFilesTo(GameDef g, string destFilesDir)
        {
            var missing = new List<string>();
            Directory.CreateDirectory(destFilesDir);
            for (int i = 0; i < g.Files.Count; i++)
            {
                string src = g.Files[i], dst = Path.Combine(destFilesDir, StoredName(g, i));
                if (!File.Exists(src))
                {
                    missing.Add(src);
                    if (File.Exists(dst)) { File.SetAttributes(dst, FileAttributes.Normal); File.Delete(dst); }
                    continue;
                }
                WriteVerified(dst, ReadShared(src));
            }
            return missing;
        }

        // quantos arquivos o setup tem guardados (0 = setup vazio)
        public static int StoredCount(GameDef g, ProfileMeta p)
        {
            string fd = Path.Combine(p.Folder, FilesSub); int n = 0;
            for (int i = 0; i < g.Files.Count; i++)
                if (File.Exists(Path.Combine(fd, StoredName(g, i))) || File.Exists(Path.Combine(fd, Path.GetFileName(g.Files[i])))) n++;
            return n;
        }

        // o que está no jogo agora é exatamente o que está guardado no setup?
        public static bool GameMatches(GameDef g, ProfileMeta p)
        {
            try { return StoredCount(g, p) > 0 && CurrentSignature(g) == ProfileSignature(g, p); } catch { return false; }
        }

        public static ProfileMeta CreateProfile(GameDef g, ProfileMeta meta, out List<string> missing)
        {
            string baseDir = GameProfilesDir(g);
            Directory.CreateDirectory(baseDir);
            string folder = Path.Combine(baseDir, Safe(meta.Name)); int n = 2;
            while (Directory.Exists(folder)) folder = Path.Combine(baseDir, Safe(meta.Name) + " (" + (n++) + ")");
            Directory.CreateDirectory(folder);
            missing = CopyGameFilesTo(g, Path.Combine(folder, FilesSub));
            meta.Created = meta.Updated = DateTime.Now;
            meta.Folder = folder; meta.GameId = g.Id;
            Save(Path.Combine(folder, MetaName), meta);
            SetActive(g, meta);
            return meta;
        }

        // traz para o app a versão do preset salva no Content Manager (o preset só é lido); devolve se conferiu
        public static bool UpdateProfileFromPreset(GameDef g, ProfileMeta p, string preset)
        {
            string dst = Path.Combine(p.Folder, FilesSub, StoredName(g, 0));
            WriteVerified(dst, ReadShared(preset));
            p.Updated = DateTime.Now; SaveMeta(p);
            return Cm.Same(preset, dst);
        }

        public static List<string> UpdateProfileFromGame(GameDef g, ProfileMeta p)
        {
            string fd = Path.Combine(p.Folder, FilesSub);
            var missing = CopyGameFilesTo(g, fd);
            p.Updated = DateTime.Now;
            SaveMeta(p);
            SetActive(g, p);
            return missing;
        }

        public static void SaveMeta(ProfileMeta p) { Save(Path.Combine(p.Folder, MetaName), p); }

        public static string Backup(GameDef g, string reason)
        {
            string dir = Path.Combine(BackupsDir, g.Id, DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss") + (string.IsNullOrEmpty(reason) ? "" : " - " + Safe(reason)));
            CopyGameFilesTo(g, dir);
            // mantém só os mais recentes
            var all = Directory.GetDirectories(Path.Combine(BackupsDir, g.Id)).OrderByDescending(d => d).ToList();
            foreach (var old in all.Skip(MaxBackupsPerGame)) { try { Directory.Delete(old, true); } catch { } }
            return dir;
        }

        // aplica uma pasta de arquivos (perfil ou backup) ao jogo
        public static int ApplyFiles(GameDef g, string filesDir)
        {
            int count = 0;
            for (int i = 0; i < g.Files.Count; i++)
            {
                string src = Path.Combine(filesDir, StoredName(g, i));
                if (!File.Exists(src)) src = Path.Combine(filesDir, Path.GetFileName(g.Files[i]));
                if (!File.Exists(src)) continue;
                string dst = g.Files[i];
                Directory.CreateDirectory(Path.GetDirectoryName(dst));
                WriteVerified(dst, ReadShared(src));
                count++;
            }
            return count;
        }

        public static int LoadProfile(GameDef g, ProfileMeta p)
        {
            Backup(g, "antes de " + p.Name);
            int n = ApplyFiles(g, Path.Combine(p.Folder, FilesSub));
            p.LastLoaded = DateTime.Now;
            SaveMeta(p);
            SetActive(g, p);
            return n;
        }

        public static List<string> Backups(GameDef g)
        {
            string d = Path.Combine(BackupsDir, g.Id);
            if (!Directory.Exists(d)) return new List<string>();
            return Directory.GetDirectories(d).OrderByDescending(x => x).ToList();
        }

        public static void SetActive(GameDef g, ProfileMeta p)
        {
            State.ActiveKeys.RemoveAll(k => k.StartsWith(g.Id + "|"));
            if (p != null) State.ActiveKeys.Add(g.Id + "|" + Path.GetFileName(p.Folder));
            SaveState();
        }
        public static string ActiveFolderName(GameDef g)
        {
            var k = State.ActiveKeys.FirstOrDefault(x => x.StartsWith(g.Id + "|"));
            return k == null ? null : k.Substring(g.Id.Length + 1);
        }

        // ---------- comparação: o que está no jogo agora é igual a qual perfil? ----------
        static string HashFile(string path)
        {
            byte[] data = ReadShared(path);
            // Assetto Corsa: o Content Manager reescreve comentários e formato dos números; isso não é alteração
            if (Path.GetFileName(path).Equals("controls.ini", StringComparison.OrdinalIgnoreCase)) data = Encoding.UTF8.GetBytes(Cm.Normalize(data));
            using (var sha = SHA1.Create())
                return BitConverter.ToString(sha.ComputeHash(data));
        }
        public static string CurrentSignature(GameDef g)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < g.Files.Count; i++)
                sb.Append(File.Exists(g.Files[i]) ? HashFile(g.Files[i]) : "-").Append('|');
            return sb.ToString();
        }
        public static string ProfileSignature(GameDef g, ProfileMeta p)
        {
            var sb = new StringBuilder();
            string fd = Path.Combine(p.Folder, FilesSub);
            for (int i = 0; i < g.Files.Count; i++)
            {
                string f = Path.Combine(fd, StoredName(g, i));
                sb.Append(File.Exists(f) ? HashFile(f) : "-").Append('|');
            }
            return sb.ToString();
        }

        public static void CopyDir(string src, string dst)
        {
            Directory.CreateDirectory(dst);
            foreach (var f in Directory.GetFiles(src)) File.Copy(f, Path.Combine(dst, Path.GetFileName(f)), true);
            foreach (var d in Directory.GetDirectories(src)) CopyDir(d, Path.Combine(dst, Path.GetFileName(d)));
        }

        // renomeia a pasta do setup para acompanhar o nome (mantém o "ativo" apontando para ela)
        public static void RenameFolderToName(GameDef g, ProfileMeta p)
        {
            string want = Safe(p.Name);
            string oldName = Path.GetFileName(p.Folder);
            if (string.Equals(oldName, want, StringComparison.Ordinal)) return;
            string baseDir = Path.GetDirectoryName(p.Folder);
            string target = Path.Combine(baseDir, want); int n = 2;
            // mudança só de maiúsculas/minúsculas: o Windows exige passar por um nome temporário
            bool caseOnly = string.Equals(oldName, want, StringComparison.OrdinalIgnoreCase);
            while (!caseOnly && Directory.Exists(target)) target = Path.Combine(baseDir, want + " (" + (n++) + ")");
            if (caseOnly) { string tmp = p.Folder + ".tmp-rename"; Directory.Move(p.Folder, tmp); Directory.Move(tmp, target); }
            else Directory.Move(p.Folder, target);
            bool wasActive = string.Equals(ActiveFolderName(g), oldName, StringComparison.OrdinalIgnoreCase);
            p.Folder = target;
            if (wasActive) SetActive(g, p);
        }

        public static ProfileMeta Duplicate(GameDef g, ProfileMeta p, string newName)
        {
            string baseDir = GameProfilesDir(g);
            string folder = Path.Combine(baseDir, Safe(newName)); int n = 2;
            while (Directory.Exists(folder)) folder = Path.Combine(baseDir, Safe(newName) + " (" + (n++) + ")");
            CopyDir(p.Folder, folder);
            var m = Load<ProfileMeta>(Path.Combine(folder, MetaName));
            m.Name = newName; m.Folder = folder; m.GameId = g.Id; m.Created = m.Updated = DateTime.Now; m.LastLoaded = DateTime.MinValue;
            SaveMeta(m);
            return m;
        }

        public static IEnumerable<string> KnownValues(Func<ProfileMeta, string> sel)
        {
            var set = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var g in Games) foreach (var p in Profiles(g)) { var v = sel(p); if (!string.IsNullOrWhiteSpace(v)) set.Add(v.Trim()); }
            return set;
        }
    }
}
