using System.ComponentModel.DataAnnotations;

namespace UP.Api.Languages;

public sealed record UpdateDefaultLanguageRequest([Required] Guid LanguageId);
