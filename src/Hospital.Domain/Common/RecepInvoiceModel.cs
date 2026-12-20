using Hospital.Domain.Enums;

namespace Hospital.Domain.Common;

public sealed class ReceptionistInvoiceReadModel
{
    public int Id { get; set; }

    public int AppointmentId { get; set; }

    public string PatientName { get; set; } = "";

    public string PatientPhone { get; set; } = "";

    public decimal TotalAmount { get; set; }

    public decimal PaidAmount { get; set; }

    public InvoiceStatus Status { get; set; }

    public DateTime CreatedAt { get; set; }
}