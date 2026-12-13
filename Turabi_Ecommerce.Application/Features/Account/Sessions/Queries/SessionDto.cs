namespace Turabi_Ecommerce.Application.Features.Account.Sessions.Queries;

public sealed record SessionDto(Guid Id, DateTime LoginAt, DateTime LastActivityAt, DateTime ExpiresAt, bool IsCurrent, string? UserAgent);
