// SimRig Setups - idiomas
// Português (Brasil) é o texto embutido no código. Os outros idiomas ficam em "idiomas\<código>.txt",
// uma linha por texto:  chave = tradução   (\n = quebra de linha; linhas com # são comentários;
// a linha "#nome: Deutsch" dá o nome mostrado no seletor). Para criar um idioma novo basta copiar
// um arquivo, traduzir e salvar com outro código (ex.: ko.txt).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace SimRigSetups
{
    static class L
    {
        public const string BaseCode = "pt-BR";
        public const string BaseName = "Português (Brasil)";
        public static string Code = BaseCode;
        public static CultureInfo Culture = new CultureInfo(BaseCode);
        static Dictionary<string, string> map = new Dictionary<string, string>();
        static string dir;

        public static string Dir { get { return dir; } }

        public static void Init(string root, string chosen)
        {
            dir = Path.Combine(root, "idiomas");
            string code = chosen;
            if (string.IsNullOrEmpty(code)) code = FromSystem();
            Load(code);
        }

        // idioma do Windows, se houver tradução; senão inglês (ou o português, no Brasil)
        static string FromSystem()
        {
            var ui = CultureInfo.CurrentUICulture;
            var avail = Available().Select(a => a.Key).ToList();
            if (ui.Name.Equals("pt-BR", StringComparison.OrdinalIgnoreCase)) return BaseCode;
            if (avail.Contains(ui.Name, StringComparer.OrdinalIgnoreCase)) return avail.First(a => a.Equals(ui.Name, StringComparison.OrdinalIgnoreCase));
            var two = ui.TwoLetterISOLanguageName;
            var m = avail.FirstOrDefault(a => a.StartsWith(two, StringComparison.OrdinalIgnoreCase));
            if (m != null) return m;
            if (two == "pt") return BaseCode;
            return avail.Contains("en") ? "en" : BaseCode;
        }

        static void Load(string code)
        {
            map.Clear(); Code = BaseCode;
            if (code != BaseCode)
            {
                string f = Path.Combine(dir ?? "", code + ".txt");
                if (File.Exists(f))
                {
                    foreach (var raw in File.ReadAllLines(f, Encoding.UTF8))
                    {
                        string l = raw.TrimStart();
                        if (l.Length == 0 || l.StartsWith("#")) continue;
                        int i = l.IndexOf(" = ");
                        if (i <= 0) continue;
                        map[l.Substring(0, i).Trim()] = l.Substring(i + 3).Replace("\\n", "\n");
                    }
                    Code = code;
                }
            }
            try { Culture = new CultureInfo(Code); } catch { Culture = CultureInfo.InvariantCulture; }
        }

        public static string T(string key, string pt) { string v; return map.TryGetValue(key, out v) && v.Length > 0 ? v : pt; }
        public static string F(string key, string pt, params object[] args)
        {
            try { return string.Format(T(key, pt), args); } catch { return string.Format(pt, args); }
        }

        // idiomas disponíveis: código -> nome no próprio idioma
        public static List<KeyValuePair<string, string>> Available()
        {
            var res = new List<KeyValuePair<string, string>> { new KeyValuePair<string, string>(BaseCode, BaseName) };
            if (dir == null || !Directory.Exists(dir)) return res;
            foreach (var f in Directory.GetFiles(dir, "*.txt").OrderBy(x => x))
            {
                string code = Path.GetFileNameWithoutExtension(f), name = code;
                try
                {
                    var first = File.ReadLines(f, Encoding.UTF8).FirstOrDefault(x => x.StartsWith("#nome:", StringComparison.OrdinalIgnoreCase));
                    if (first != null) name = first.Substring(6).Trim();
                }
                catch { }
                res.Add(new KeyValuePair<string, string>(code, name));
            }
            return res;
        }

        public static string FontFamily
        {
            get
            {
                if (Code.StartsWith("ja")) return "Yu Gothic UI";
                if (Code.StartsWith("zh")) return "Microsoft YaHei UI";
                if (Code.StartsWith("ko")) return "Malgun Gothic";
                return "Segoe UI";
            }
        }
    }
}
