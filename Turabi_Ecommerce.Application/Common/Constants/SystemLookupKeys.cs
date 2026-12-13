using Microsoft.EntityFrameworkCore;
using Turabi_Ecommerce.Application.Common.Interfaces;
using Turabi_Ecommerce.Application.Common.Models;
using Turabi_Ecommerce.Domain.Entities;

namespace Turabi_Ecommerce.Application.Common.Constants;

public static class SystemLookupKeys
{
    public const string OrderStatusType = "ORDER_STATUS";
    public const string UserRoleType = "USER_ROLE";

    public const string Pending = "PENDING";
    public const string Confirmed = "CONFIRMED";
    public const string Shipped = "SHIPPED";
    public const string Delivered = "DELIVERED";
    public const string Cancelled = "CANCELLED";

    public const string Customer = "CUSTOMER";
    public const string Admin = "ADMIN";
}
