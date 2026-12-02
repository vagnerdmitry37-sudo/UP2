using System.Data;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Query.SqlExpressions;
using Microsoft.EntityFrameworkCore.Storage;

namespace UP.Infrastructure.Translations;

internal static class TranslatedTextFunctions
{
    private const string ValueSeparator = "chr(10)";

    private static readonly StringTypeMapping TextArrayMapping = new("text[]", DbType.Object);
    private static readonly StringTypeMapping TextMapping = new("text", DbType.String);

    public static string InLanguage(Dictionary<string, string> texts, string languageId) =>
        throw new InvalidOperationException($"{nameof(InLanguage)} runs only in database queries.");

    public static string AllLanguages(Dictionary<string, string> texts) =>
        throw new InvalidOperationException($"{nameof(AllLanguages)} runs only in database queries.");

    public static void Register(ModelBuilder builder)
    {
        builder.HasDbFunction(() => InLanguage(default!, default!)).HasName("fetchval").IsBuiltIn();

        builder.HasDbFunction(() => AllLanguages(default!)).HasTranslation(arguments =>
            new SqlFunctionExpression(
                "array_to_string",
                [
                    new SqlFunctionExpression(
                        "avals",
                        arguments,
                        nullable: true,
                        argumentsPropagateNullability: [true],
                        typeof(string[]),
                        TextArrayMapping),
                    new SqlFragmentExpression(ValueSeparator, typeof(string), TextMapping),
                ],
                nullable: true,
                argumentsPropagateNullability: [true, false],
                typeof(string),
                TextMapping));
    }
}
