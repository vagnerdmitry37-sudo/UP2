using System.ComponentModel.DataAnnotations;

namespace UP.Api.ContentLanguages;

public sealed record UpdateDefaultContentLanguageRequest([Required] Guid LanguageId);
