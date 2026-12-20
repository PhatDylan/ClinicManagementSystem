
namespace Hospital.Domain.Common;

public sealed class PendingInvoiceAppointmentReadModel
{
    public int AppointmentId { get; set; }

    public string PatientName { get; set; } = "";

    public string PatientPhone { get; set; } = "";

    public DateTime? CompletedAt { get; set; }

    public List<string> ServiceNames { get; set; } = [];
}
