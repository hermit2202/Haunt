using System.Text.Json.Serialization;
using Haunt.Core.Models;

namespace Haunt.Core.Services;

/// <summary>
/// Код сериализации конфига генерируется при компиляции, а не строится через рефлексию
/// при первом чтении. Формат файла тот же: отступы и перечисления строками.
/// </summary>
[JsonSourceGenerationOptions(WriteIndented = true, UseStringEnumConverter = true)]
[JsonSerializable(typeof(AppConfig))]
internal partial class ConfigJsonContext : JsonSerializerContext
{
}
