using System;
using System.Collections.Generic;
using System.IO;

namespace Opn.Revit.UI
{
    /// <summary>
    /// Последние настройки окна в файле во временной папке, строки "ключ=значение".
    /// Если файл не читается или не пишется, команда работает без запоминания.
    /// </summary>
    internal static class SettingsStore
    {
        private static readonly string FilePath = Path.Combine(Path.GetTempPath(), "Opn_settings.txt");

        public static Dictionary<string, string> Load()
        {
            var values = new Dictionary<string, string>();
            try
            {
                foreach (string line in File.ReadAllLines(FilePath))
                {
                    int split = line.IndexOf('=');
                    if (split > 0)
                    {
                        values[line.Substring(0, split)] = line.Substring(split + 1);
                    }
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }

            return values;
        }

        public static void Save(Dictionary<string, string> values)
        {
            var lines = new List<string>();
            foreach (var pair in values)
            {
                lines.Add($"{pair.Key}={pair.Value}");
            }

            try
            {
                File.WriteAllLines(FilePath, lines);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
