using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Xml;
using System.Xml.Serialization;

namespace UPPowerTray
{
    public enum Language { English, Portuguese }

    internal static class Translation
    {
        public static string Pick(this Language language, string english, string portuguese)
        {
            return language == Language.Portuguese ? portuguese : english;
        }

        public static readonly string[] IconsEn = { "Gamepad", "Joystick", "Trophy", "Lightning", "Leaf", "Battery",
            "Briefcase", "Laptop", "Monitor", "Wi-Fi", "Network", "Moon" };
        public static readonly string[] IconsPt = { "Controle", "Joystick", "Troféu", "Raio", "Folha", "Bateria",
            "Maleta", "Notebook", "Monitor", "Wi-Fi", "Rede", "Lua" };
        public static readonly string[] ColorsEn = { "Purple", "Indigo", "Blue", "Cyan", "Teal", "Green",
            "Yellow", "Orange", "Red", "Pink", "Gray", "Custom color" };
        public static readonly string[] ColorsPt = { "Roxo", "Índigo", "Azul", "Ciano", "Verde-água", "Verde",
            "Amarelo", "Laranja", "Vermelho", "Rosa", "Cinza", "Cor personalizada" };
    }

    public static class PowerPlans
    {
        internal static Language Locale;
        [DllImport("powrprof.dll")]
        private static extern uint PowerEnumerate(IntPtr root, IntPtr scheme, IntPtr subgroup,
            uint access, uint index, out Guid result, ref uint size);

        public static List<Plan> Enumerate()
        {
            var result = new List<Plan>();
            const uint AccessScheme = 16, NoMoreItems = 259;
            for (uint index = 0; ; index++)
            {
                Guid id;
                uint size = 16;
                uint error = PowerEnumerate(IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, AccessScheme, index, out id, ref size);
                if (error == NoMoreItems) break;
                if (error != 0) throw new Win32Exception((int)error);
                string name;
                try { name = GetName(id); }
                catch (Win32Exception) { name = id.ToString(); }
                result.Add(Plan.Default(id, name));
            }
            return result;
        }

        [DllImport("powrprof.dll")] private static extern uint PowerGetActiveScheme(IntPtr root, out IntPtr scheme);
        [DllImport("powrprof.dll")] private static extern uint PowerSetActiveScheme(IntPtr root, ref Guid scheme);
        [DllImport("powrprof.dll")] private static extern uint PowerReadFriendlyName(IntPtr root, ref Guid scheme,
            IntPtr subgroup, IntPtr setting, byte[] buffer, ref uint size);
        [DllImport("kernel32.dll")] private static extern IntPtr LocalFree(IntPtr memory);

        public static Guid GetActive()
        {
            IntPtr pointer;
            uint error = PowerGetActiveScheme(IntPtr.Zero, out pointer);
            if (error != 0) throw new Win32Exception((int)error, Locale.Pick("Could not read the active power plan.", "Não foi possível consultar o plano de energia."));
            try { return (Guid)Marshal.PtrToStructure(pointer, typeof(Guid)); }
            finally { LocalFree(pointer); }
        }

        public static string GetName(Guid scheme)
        {
            uint size = 0;
            uint error = PowerReadFriendlyName(IntPtr.Zero, ref scheme, IntPtr.Zero, IntPtr.Zero, null, ref size);
            if (error != 0 && error != 234) throw new Win32Exception((int)error, Locale.Pick("Power plan not found.", "Plano de energia não encontrado."));
            if (size == 0 || size > 65536) throw new InvalidOperationException(Locale.Pick("Invalid power plan name.", "Nome do plano de energia inválido."));
            byte[] buffer = new byte[size];
            error = PowerReadFriendlyName(IntPtr.Zero, ref scheme, IntPtr.Zero, IntPtr.Zero, buffer, ref size);
            if (error != 0) throw new Win32Exception((int)error, Locale.Pick("Power plan not found.", "Plano de energia não encontrado."));
            return System.Text.Encoding.Unicode.GetString(buffer).TrimEnd('\0');
        }

        public static void SetActive(Guid scheme)
        {
            GetName(scheme); // Verify the existing plan; never create or modify its settings.
            uint error = PowerSetActiveScheme(IntPtr.Zero, ref scheme);
            if (error == 5) throw new Win32Exception((int)error,
                Locale.Pick("Access denied. Run UP PowerTray as administrator if needed.",
                    "Acesso negado ao mudar o plano de energia. Execute o UP PowerTray como administrador se necessário."));
            if (error != 0) throw new Win32Exception((int)error,
                Locale.Pick("Windows could not change the power plan. ", "O Windows não permitiu mudar o plano de energia. ") + new Win32Exception((int)error).Message);
            if (GetActive() != scheme) throw new InvalidOperationException(Locale.Pick("Windows did not confirm the plan change.", "O Windows não confirmou a troca do plano."));
        }
    }

    public enum Symbol { Gamepad, Joystick, Trophy, Bolt, Leaf, Battery, Briefcase, Laptop, Monitor, Wifi, Network, Moon }

    public class Plan
    {
        [XmlAttribute] public Guid Id;
        [XmlAttribute] public bool Enabled;
        [XmlAttribute] public Symbol Icon;
        [XmlAttribute] public int Rgb;
        [XmlIgnore] public string Name;
        [XmlIgnore] public Color Background { get { return Color.FromArgb(Rgb | unchecked((int)0xff000000)); } }
        public override string ToString() { return Name; }
        public Plan Copy() { return (Plan)MemberwiseClone(); }

        public static Plan Default(Guid id, string name)
        {
            var plan = new Plan { Id = id, Name = name, Icon = Symbol.Bolt, Rgb = 0x505e70 };
            if (id == new Guid("8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c"))
            { plan.Icon = Symbol.Gamepad; plan.Rgb = 0x703edc; }
            else if (id == new Guid("381b4222-f694-41f0-9685-ff5bb260df2e"))
            { plan.Icon = Symbol.Briefcase; plan.Rgb = 0x197bea; }
            else if (id == new Guid("a1841308-3541-4fab-bc81-f71556f20b4a"))
            { plan.Icon = Symbol.Battery; plan.Rgb = 0x008e83; }
            else if (name.IndexOf("idle", StringComparison.OrdinalIgnoreCase) >= 0)
            { plan.Icon = Symbol.Leaf; plan.Rgb = 0x0f8258; }
            return plan;
        }
    }

    public class Preferences
    {
        public Language Locale = Language.English;
        public bool DoubleClick = true;
        public List<Plan> Plans = new List<Plan>();

        // Names and availability come from Windows. Only order and appearance are local.
        public Preferences Match(List<Plan> installed, Guid? active)
        {
            var result = new Preferences { DoubleClick = DoubleClick, Locale = Locale };
            var byId = installed.ToDictionary(p => p.Id);
            foreach (var saved in Plans)
            {
                Plan found;
                if (saved == null || !byId.TryGetValue(saved.Id, out found)) continue;
                var row = saved.Copy();
                row.Name = found.Name;
                result.Plans.Add(row);
                byId.Remove(saved.Id);
            }
            foreach (var plan in installed)
                if (byId.ContainsKey(plan.Id)) result.Plans.Add(plan.Copy());

            var list = result.Plans;
            if (list.Count > 0 && !list.Any(p => p.Enabled))
            {
                var idle = list.Find(p => p.Icon == Symbol.Leaf);
                var game = list.Find(p => p.Icon == Symbol.Gamepad);
                var first = (idle != null && game != null ? idle : list.Find(p => p.Id == active)) ?? list[0];
                var second = (game != first ? game : null) ?? list.Find(p => p != first);
                first.Enabled = true;
                if (second != null) second.Enabled = true;
                list.Remove(first);
                list.Insert(0, first);
                if (second != null) { list.Remove(second); list.Insert(1, second); }
            }
            return result;
        }

        public Guid? Next(Guid current)
        {
            var selected = Plans.Where(p => p.Enabled).Select(p => p.Id).ToList();
            if (selected.Count == 0) return null;
            return selected[(selected.IndexOf(current) + 1) % selected.Count];
        }

        public static readonly string FilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "UPPowerTray", "config.xml");

        public static Preferences Load(string path)
        {
            if (path == FilePath && !File.Exists(path))
                path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "GamingTray", "config.xml");
            if (!File.Exists(path)) return new Preferences();
            using (var reader = XmlReader.Create(path, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null }))
                return (Preferences)new XmlSerializer(typeof(Preferences)).Deserialize(reader);
        }

        public void Save(string path, Action beforeCommit)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var output = File.Create(temp))
                    new XmlSerializer(typeof(Preferences)).Serialize(output, this);
                beforeCommit();
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
    }
}
