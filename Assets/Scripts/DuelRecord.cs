using System;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace ParryHero
{
    static class DuelRecord
    {
        public static void Save(Duel duel)
        {
            string directory = Application.isBatchMode ? Application.temporaryCachePath : Application.persistentDataPath;
            string file = Path.Combine(directory, "duels.csv");
            try
            {
                bool needsHeader = !File.Exists(file) || new FileInfo(file).Length == 0;
                using (var writer = new StreamWriter(file, true))
                {
                    if (needsHeader)
                        writer.WriteLine("utc,result,seconds,hp,balance,heavy_misses,flurry_misses,successful,perfect,mean_absolute_error_ms");
                    writer.WriteLine(string.Format(CultureInfo.InvariantCulture,
                        "{0:O},{1},{2:F3},{3},{4:F3},{5},{6},{7},{8},{9}",
                        DateTime.UtcNow, duel.State, duel.ElapsedUs / Duel.UsPerSecond,
                        duel.Health, duel.Balance, duel.HeavyMisses, duel.FlurryMisses,
                        duel.Successes, duel.Perfects,
                        duel.Successes == 0 ? "" : duel.MeanErrorMs.ToString("F3", CultureInfo.InvariantCulture)));
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                Debug.LogWarning("결투 기록을 저장할 수 없습니다. " + ex.Message);
            }
        }
    }
}
