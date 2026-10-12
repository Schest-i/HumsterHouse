using System.Text.Json.Serialization;
using Lab4.MAUI.SQLite.Models;

namespace Lab4.MAUI.SQLite.Services.Names
{
    [JsonSerializable(typeof(HamsterName[]))]
    internal partial class HamsterNameJsonContext : JsonSerializerContext
    {
    }
}
