using System.Text.Json.Serialization;

namespace UP.Api.Users;

public sealed record UpdateUserStatusRequest([property: JsonRequired] bool IsActive);
