// Ponte de SOMENTE LEITURA com o Content Manager (Assetto Corsa).
// Nada aqui grava em arquivos do Content Manager: só lê qual preset cada carro usa,
// qual carro está selecionado e quando cada preset foi usado.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace SimRigSetups
{
    public class CmInfo
    {
        public string CarId;        // carro selecionado em Correr > Rápida
        public string CarPreset;    // preset (caminho) desse carro, se "Controles específicos do carro" estiver ligado
        public string GlobalPreset; // nome do preset em controls.ini (vale para os demais carros)
        public Dictionary<string, List<string>> CarsByPreset = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, DateTime> LastUsed = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
    }

    public static class Cm
    {
        // pode ser trocado nos testes
        public static string DataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AcTools Content Manager");
        static string ValuesFile { get { return Path.Combine(DataDir, "Values.data"); } }

        public static bool Applies(GameDef g)
        {
            return g != null && g.Files.Count > 0 && !string.IsNullOrEmpty(g.ImportDir)
                && g.Files[0].EndsWith(@"\Assetto Corsa\cfg\controls.ini", StringComparison.OrdinalIgnoreCase)
                && File.Exists(ValuesFile);
        }

        // muda quando algo relevante muda (usado para atualizar o painel sozinho)
        public static string Stamp(GameDef g)
        {
            if (!Applies(g)) return "";
            try
            {
                var sb = new StringBuilder();
                sb.Append(File.GetLastWriteTimeUtc(ValuesFile).Ticks).Append('|').Append(File.GetLastWriteTimeUtc(g.Files[0]).Ticks);
                if (Directory.Exists(g.ImportDir))
                    foreach (var f in new DirectoryInfo(g.ImportDir).GetFiles("*.ini")) sb.Append('|').Append(f.Name).Append(f.LastWriteTimeUtc.Ticks);
                return sb.ToString();
            }
            catch { return ""; }
        }

        static string cacheKey; static CmInfo cache;
        public static CmInfo Read(GameDef g)
        {
            if (!Applies(g)) return null;
            string key = Stamp(g);
            if (cache != null && key.Length > 0 && key == cacheKey) return cache;
            try
            {
                var r = new CmInfo();
                bool ch; r.GlobalPreset = Store.CmPresetFromFile(g.Files[0], out ch);
                var on = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var preset = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                const string pre = "CarObject:", s1 = ":SpecificControlsPreset", s2 = ":ControlsPresetFilename";
                // o arquivo tem outros dados do Content Manager: só estas chaves são interpretadas
                foreach (var line in Decode(Store.ReadShared(ValuesFile)).Split('\n'))
                {
                    int t = line.IndexOf('\t'); if (t <= 0) continue;
                    string k = line.Substring(0, t);
                    if (k == "__QuickDrive_Main")
                    {
                        var m = Regex.Match(line, "\"CarId\":\"([^\"]+)\"");
                        if (m.Success) r.CarId = m.Groups[1].Value;
                    }
                    else if (k.StartsWith(pre, StringComparison.Ordinal))
                    {
                        string v = line.Substring(t + 1).Trim();
                        if (k.EndsWith(s1, StringComparison.Ordinal)) { if (v == "1") on.Add(k.Substring(pre.Length, k.Length - pre.Length - s1.Length)); }
                        else if (k.EndsWith(s2, StringComparison.Ordinal)) preset[k.Substring(pre.Length, k.Length - pre.Length - s2.Length)] = v.Replace(@"\\", @"\");
                    }
                }
                foreach (var kv in preset)
                {
                    if (!on.Contains(kv.Key) || !File.Exists(kv.Value)) continue;
                    if (!r.CarsByPreset.ContainsKey(kv.Value)) r.CarsByPreset[kv.Value] = new List<string>();
                    r.CarsByPreset[kv.Value].Add(kv.Key);
                    if (string.Equals(kv.Key, r.CarId, StringComparison.OrdinalIgnoreCase)) r.CarPreset = kv.Value;
                }
                try { ReadLogs(r); } catch { }
                cache = r; cacheKey = key;
                return r;
            }
            catch { return null; }   // formato mudou ou arquivo em uso: o app segue como antes
        }

        // Values.data: 1 byte de marca (0x0b) + LZF; versões sem compressão são texto puro
        static string Decode(byte[] a)
        {
            if (a.Length == 0 || a[0] != 0x0b) return Encoding.UTF8.GetString(a);
            var o = new List<byte>(a.Length * 5); int i = 1;
            while (i < a.Length)
            {
                int c = a[i++];
                if (c < 32) { for (int n = 0; n <= c; n++) o.Add(a[i++]); }
                else
                {
                    int len = c >> 5; int r = o.Count - ((c & 31) << 8) - 1;
                    if (len == 7) len += a[i++];
                    r -= a[i++];
                    for (int n = 0; n < len + 2; n++) o.Add(o[r++]);
                }
            }
            return Encoding.UTF8.GetString(o.ToArray());
        }

        // "15:50:00.603: … Apply(): …\savedsetups\X.ini → …\controls.ini"  (a data vem do nome do log)
        static void ReadLogs(CmInfo r)
        {
            string dir = Path.Combine(DataDir, "Logs");
            if (!Directory.Exists(dir)) return;
            foreach (var f in Directory.GetFiles(dir, "Main Log_*.log"))
            {
                DateTime start;
                var fm = Regex.Match(Path.GetFileName(f), @"_(\d{6}_\d{6})");
                if (!fm.Success || !DateTime.TryParseExact(fm.Groups[1].Value, "yyMMdd_HHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out start)) continue;
                DateTime day = start.Date; TimeSpan last = start.TimeOfDay;
                foreach (var line in Encoding.UTF8.GetString(Store.ReadShared(f)).Split('\n'))
                {
                    TimeSpan ts;
                    if (line.Length < 12 || !TimeSpan.TryParseExact(line.Substring(0, 12), @"hh\:mm\:ss\.fff", CultureInfo.InvariantCulture, out ts)) continue;
                    if (ts < last - TimeSpan.FromHours(12)) day = day.AddDays(1);   // passou da meia-noite
                    last = ts;
                    var m = Regex.Match(line, @"Apply\(\): (.+?\.ini) → .+\\controls\.ini\s*$");
                    if (!m.Success) continue;
                    DateTime old, when = day + ts;
                    if (!r.LastUsed.TryGetValue(m.Groups[1].Value, out old) || when > old) r.LastUsed[m.Groups[1].Value] = when;
                }
            }
        }

        // preset do Content Manager que corresponde a um setup do app (null = setup só do app)
        public static string PresetPath(GameDef g, ProfileMeta p)
        {
            if (!Applies(g)) return null;
            const string tag = "Importado de: ";
            string notes = p.Notes ?? ""; int i = notes.IndexOf(tag, StringComparison.Ordinal);
            if (i >= 0)
            {
                string f = notes.Substring(i + tag.Length).Split('\r', '\n')[0].Trim();
                try { if (File.Exists(f)) return f; } catch { }
            }
            string n = Path.Combine(g.ImportDir, Store.Safe(p.Name) + ".ini");
            return File.Exists(n) ? n : null;
        }

        static string Stored(GameDef g, ProfileMeta p) { return Path.Combine(p.Folder, Store.FilesSub, Path.GetFileName(g.Files[0])); }

        // o preset foi alterado no Content Manager depois da cópia guardada no app?
        public static bool ChangedInCm(GameDef g, ProfileMeta p)
        {
            try
            {
                string pr = PresetPath(g, p), st = Stored(g, p);
                if (pr == null) return false;
                if (!File.Exists(st)) return true;
                return File.GetLastWriteTimeUtc(pr) > File.GetLastWriteTimeUtc(st) && !Same(pr, st);
            }
            catch { return false; }
        }

        // de onde vem a versão mais nova deste setup: o preset do Content Manager ou o controls.ini do jogo (null)
        public static string UpdateSource(GameDef g, ProfileMeta p)
        {
            string pr = PresetPath(g, p);
            if (pr == null) return null;
            var info = Read(g); string ini = g.Files[0];
            bool global = info != null && string.Equals(info.GlobalPreset, Path.GetFileNameWithoutExtension(pr), StringComparison.OrdinalIgnoreCase);
            bool racing = File.Exists(ini + "_backup_cm_carspec");   // durante a corrida o controls.ini é temporário
            if (!global || racing || !File.Exists(ini)) return pr;
            string st = Stored(g, p);
            if (File.Exists(st) && Same(ini, st)) return pr;
            if (File.Exists(st) && Same(pr, st)) return null;
            return File.GetLastWriteTimeUtc(ini) > File.GetLastWriteTimeUtc(pr) ? null : pr;
        }

        public static bool Same(string a, string b) { return Normalize(Store.ReadShared(a)) == Normalize(Store.ReadShared(b)); }

        // conteúdo que importa: sem comentários, sem ordem, "0" igual a "0.000000" e sem a marca do próprio CM
        public static string Normalize(byte[] data)
        {
            var o = new List<string>(); string sec = "";
            foreach (var raw in Encoding.UTF8.GetString(data).Split('\n'))
            {
                string l = raw.Trim().TrimStart('\uFEFF');
                if (l.StartsWith("[")) { int e = l.IndexOf(']'); sec = e > 0 ? l.Substring(1, e - 1) : l; continue; }
                if (sec == "__LAUNCHER_CM") continue;
                int c = l.IndexOf(';'); if (c >= 0) l = l.Substring(0, c);
                int q = l.IndexOf('='); if (q <= 0) continue;
                string v = l.Substring(q + 1).Trim(); double d;
                if (double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out d)) v = d.ToString("R", CultureInfo.InvariantCulture);
                if (v.Length > 0) o.Add(sec + "|" + l.Substring(0, q).Trim() + "=" + v);
            }
            o.Sort(StringComparer.Ordinal);
            return string.Join("\n", o);
        }

        // nome do carro como aparece no jogo
        static readonly Dictionary<string, string> names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        static string acDir;
        public static string CarName(string id)
        {
            if (string.IsNullOrEmpty(id)) return "";
            string n; if (names.TryGetValue(id, out n)) return n;
            n = id;
            try
            {
                if (acDir == null) acDir = Scanner.SteamGameDir("244210") ?? "";
                string f = Path.Combine(acDir, @"content\cars", id, @"ui\ui_car.json");
                if (acDir.Length > 0 && File.Exists(f))
                {
                    var m = Regex.Match(Encoding.UTF8.GetString(Store.ReadShared(f)), "\"name\"\\s*:\\s*\"([^\"]+)\"");
                    if (m.Success) n = m.Groups[1].Value.Trim();
                }
            }
            catch { }
            names[id] = n; return n;
        }
    }
}
