using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace BoilerAutomation
{
    public class SensorReading
    {
        public DateTime Timestamp          { get; set; }
        public double   Boiler1Temp        { get; set; }
        public double   Boiler2Temp        { get; set; }
        public double   Boiler1Pressure    { get; set; }
        public double   Boiler2Pressure    { get; set; }
        public double   Pump1Pressure      { get; set; }
        public double   Pump2Pressure      { get; set; }
        public double   Pump3Pressure      { get; set; }
        public double   Pump4Pressure      { get; set; }
    }

    public static class SensorDataReader
    {
        public static List<SensorReading> ReadAll(string path)
        {
            var list = new List<SensorReading>();
            if (!File.Exists(path)) return list;

            foreach (var line in File.ReadAllLines(path))
            {
                if (string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith("#"))
                    continue;

                var p = line.Split('|');
                if (p.Length < 9) continue;

                try
                {
                    list.Add(new SensorReading
                    {
                        Timestamp       = DateTime.ParseExact(p[0].Trim(), "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
                        Boiler1Temp     = double.Parse(p[1].Trim(), CultureInfo.InvariantCulture),
                        Boiler2Temp     = double.Parse(p[2].Trim(), CultureInfo.InvariantCulture),
                        Boiler1Pressure = double.Parse(p[3].Trim(), CultureInfo.InvariantCulture),
                        Boiler2Pressure = double.Parse(p[4].Trim(), CultureInfo.InvariantCulture),
                        Pump1Pressure   = double.Parse(p[5].Trim(), CultureInfo.InvariantCulture),
                        Pump2Pressure   = double.Parse(p[6].Trim(), CultureInfo.InvariantCulture),
                        Pump3Pressure   = double.Parse(p[7].Trim(), CultureInfo.InvariantCulture),
                        Pump4Pressure   = double.Parse(p[8].Trim(), CultureInfo.InvariantCulture),
                    });
                }
                catch {}
            }
            return list;
        }

        public static SensorReading? GetLatest(string path)
        {
            var all = ReadAll(path);
            return all.Count > 0 ? all[^1] : null;
        }

        /// Дописывает симулированную строку в файл (для демо).
        public static void AppendSimulated(string path, SensorReading prev)
        {
            var rnd = new Random();
            double V(double v, double d = 0.3)
                => Math.Round(v + (rnd.NextDouble() - 0.5) * d * 2, 2);

            var ci = CultureInfo.InvariantCulture;
            var next = new SensorReading
            {
                Timestamp       = DateTime.Now,
                Boiler1Temp     = Math.Clamp(V(prev.Boiler1Temp,  1.2), 60, 98),
                Boiler2Temp     = Math.Clamp(V(prev.Boiler2Temp,  1.2), 60, 98),
                Boiler1Pressure = Math.Clamp(V(prev.Boiler1Pressure, 0.15), 0.8, 4.5),
                Boiler2Pressure = Math.Clamp(V(prev.Boiler2Pressure, 0.15), 0.8, 4.5),
                Pump1Pressure   = Math.Clamp(V(prev.Pump1Pressure,   0.15), 0.8, 4.5),
                Pump2Pressure   = Math.Clamp(V(prev.Pump2Pressure,   0.15), 0.8, 4.5),
                Pump3Pressure   = Math.Clamp(V(prev.Pump3Pressure,   0.15), 0.8, 4.5),
                Pump4Pressure   = Math.Clamp(V(prev.Pump4Pressure,   0.15), 0.8, 4.5),
            };

            var line =
                $"{next.Timestamp:yyyy-MM-dd HH:mm:ss}|" +
                $"{next.Boiler1Temp.ToString(ci)}|{next.Boiler2Temp.ToString(ci)}|" +
                $"{next.Boiler1Pressure.ToString(ci)}|{next.Boiler2Pressure.ToString(ci)}|" +
                $"{next.Pump1Pressure.ToString(ci)}|{next.Pump2Pressure.ToString(ci)}|" +
                $"{next.Pump3Pressure.ToString(ci)}|{next.Pump4Pressure.ToString(ci)}";

            File.AppendAllLines(path, new[] { line });
        }
    }
}
