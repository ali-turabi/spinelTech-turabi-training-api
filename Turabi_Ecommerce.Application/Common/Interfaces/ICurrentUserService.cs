namespace Turabi_Ecommerce.Application.Common.Interfaces;

public interface ICurrentUserService
{
    int? UserId { get; }
    bool IsAdmin { get; }
    bool IsAuthenticated { get; }
}