using System.ComponentModel.DataAnnotations;

using UP.Domain.Settings;

namespace UP.Api.Settings;

public sealed record UpdateUserSettingsRequest(
    [EnumDataType(typeof(Theme))] Theme Theme,
    [EnumDataType(typeof(InterfaceLanguage))] InterfaceLanguage InterfaceLanguage);
