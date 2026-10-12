using System.Text.Json;
using Lab4.MAUI.SQLite.Models;

namespace Lab4.MAUI.SQLite.Services.Names
{
    internal static class HamsterNameCatalog
    {
        private static readonly HamsterName[] Names = LoadNames();
        private static readonly string[] MaleNames = Names
            .Where(name => name.Gender == "мужской" || name.Gender == "универсальный")
            .Select(name => name.Name)
            .Distinct()
            .ToArray();
        private static readonly string[] FemaleNames = Names
            .Where(name => name.Gender == "женский" || name.Gender == "универсальный")
            .Select(name => name.Name)
            .Distinct()
            .ToArray();

        public static string GetRandomName(HamsterSex sex)
        {
            var names = sex == HamsterSex.Male ? MaleNames : FemaleNames;
            return names[Random.Shared.Next(names.Length)];
        }

        private static HamsterName[] LoadNames()
        {
            using var stream = typeof(HamsterNameCatalog).Assembly
                .GetManifestResourceStream("Hamsterocalypse.HamsterNames.json")
                ?? throw new InvalidOperationException("Не найден список имён хомяков.");
            return JsonSerializer.Deserialize(stream, HamsterNameJsonContext.Default.HamsterNameArray)
                ?? throw new InvalidOperationException("Не удалось прочитать список имён хомяков.");
        }
    }
}
