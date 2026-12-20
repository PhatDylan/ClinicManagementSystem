using Hospital.Domain.Common;
using Hospital.Domain.Enums;

namespace Hospital.Domain.Entities;

public class InvoiceDetail : BaseEntity
{
    public int InvoiceId { get; set; }

    public Invoice Invoice { get; set; } = null!;

    public InvoiceItemType ItemType { get; set; }

    public int? ReferenceId { get; set; }

    public string Description { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }
    
    public decimal LineTotal { get; set; }
}
