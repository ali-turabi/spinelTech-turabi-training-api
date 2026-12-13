
using Turabi_Ecommerce.Domain.Common;

namespace Turabi_Ecommerce.Domain.Entities;

public class CartItem : BaseEntity
{
    public int Id { get; set; }

    public int CartId { get; set; }
    public Cart Cart { get; set; } = null!;

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public int Quantity { get; set; }
}
