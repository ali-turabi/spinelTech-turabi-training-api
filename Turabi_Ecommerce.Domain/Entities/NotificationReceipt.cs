using Turabi_Ecommerce.Domain.Common;

namespace Turabi_Ecommerce.Domain.Entities;

public class NotificationReceipt
{
    public int NotificationId { get; set; }
    public int AdministratorId { get; set; }
    public DateTime ReadAt { get; set; }
}
