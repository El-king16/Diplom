using System.Collections.Generic;
using System.IO;
using System.Text;

namespace BoilerAutomation
{
    ///  Паспорт устройства (котёл / насос). 
    public class DeviceInfo
    {
        public string DeviceId        { get; set; } = "";
        public string DisplayName     { get; set; } = "";
        public string CommissionDate  { get; set; } = "";       // дата ввода в эксплуатацию
        public string LastServiceDate { get; set; } = "";       // дата последнего обслуживания
        public string ServiceType     { get; set; } = "Плановое"; // Плановое / Внеплановое
        public string Comments        { get; set; } = "";
    }

    ///  Хранит паспорта устройств в файле devices.cfg (простой INI-формат).
    public static class DeviceInfoStore
    {
        private const string CfgFile = "devices.cfg";
        private static readonly Dictionary<string, DeviceInfo> _store = new();

        static DeviceInfoStore() => Load();

        public static DeviceInfo Get(string id)
        {
            if (_store.TryGetValue(id, out var v)) return v;
            var di = new DeviceInfo { DeviceId = id };
            _store[id] = di;
            return di;
        }

        public static void Save(DeviceInfo di)
        {
            _store[di.DeviceId] = di;
            Persist();
        }

        private static void Load()
        {
            if (!File.Exists(CfgFile)) return;
            DeviceInfo? cur = null;
            foreach (var raw in File.ReadAllLines(CfgFile))
            {
                var line = raw.Trim();
                if (string.IsNullOrEmpty(line)) { cur = null; continue; }
                if (line.StartsWith("[") && line.EndsWith("]"))
                {
                    cur = new DeviceInfo { DeviceId = line[1..^1] };
                    _store[cur.DeviceId] = cur;
                    continue;
                }
                if (cur == null) continue;
                var kv = line.Split('=', 2);
                if (kv.Length != 2) continue;
                switch (kv[0].Trim())
                {
                    case "DisplayName":     cur.DisplayName     = kv[1].Trim(); break;
                    case "CommissionDate":  cur.CommissionDate  = kv[1].Trim(); break;
                    case "LastServiceDate": cur.LastServiceDate = kv[1].Trim(); break;
                    case "ServiceType":     cur.ServiceType     = kv[1].Trim(); break;
                    case "Comments":        cur.Comments        = kv[1].Trim().Replace("\\n", "\n"); break;
                }
            }
        }

        private static void Persist()
        {
            var sb = new StringBuilder();
            foreach (var di in _store.Values)
            {
                sb.AppendLine($"[{di.DeviceId}]");
                sb.AppendLine($"DisplayName={di.DisplayName}");
                sb.AppendLine($"CommissionDate={di.CommissionDate}");
                sb.AppendLine($"LastServiceDate={di.LastServiceDate}");
                sb.AppendLine($"ServiceType={di.ServiceType}");
                sb.AppendLine($"Comments={di.Comments.Replace("\n", "\\n")}");
                sb.AppendLine();
            }
            File.WriteAllText(CfgFile, sb.ToString());
        }
    }
}
