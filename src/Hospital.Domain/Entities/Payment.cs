using Hospital.Domain.Common;
using Hospital.Domain.Enums;

namespace Hospital.Domain.Entities;

public class Payment : BaseEntity
{
    public int InvoiceId { get; set; }

    public Invoice Invoice { get; set; } = null!;

    public int CollectedByUserId { get; set; }

    public User CollectedBy { get; set; } = null!;

    public PaymentMethod Method { get; set; } = PaymentMethod.Cash;

    public decimal Amount { get; set; }

    public decimal CashReceived { get; set; }

    public decimal ChangeGiven { get; set; }

    public DateTime PaidAt { get; set; } = DateTime.UtcNow;
    
    public string? Notes { get; set; }
}
