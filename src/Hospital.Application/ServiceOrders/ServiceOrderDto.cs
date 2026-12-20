using System.ComponentModel.DataAnnotations;
using Hospital.Domain.Enums;

namespace Hospital.Application.ServiceOrders;


public sealed class CreateServiceOrderDto
{
    [Range(1, int.MaxValue)]
    public int MedicalRecordId { get; set; }

    [Range(1, int.MaxValue)]
    public int ServiceId { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }
}

public sealed class ServiceOrderDto
{
    public int Id { get; set; }

    public int MedicalRecordId { get; set; }

    public int ServiceId { get; set; }

    public string ServiceName { get; set; } = "";

    public bool RequiresLabResult { get; set; }

    public decimal UnitPrice { get; set; }

    public ServiceOrderStatus Status { get; set; }

    public DateTime OrderedAt { get; set; }

    public string? Notes { get; set; }
    public int? LabRequestId { get; set; }
}


public sealed class TechnicianDashboardDto
{
    // Tổng số phiếu được lập trong ngày.
    public int TodayRequestCount { get; set; }

    // Tổng số công việc xét nghiệm chưa hoàn thành.
    public int WaitingCount { get; set; }

    // Số kết quả đã xác nhận trong ngày.
    public int ConfirmedTodayCount { get; set; }

    // Tối đa 7 chỉ định cần xử lý.
    public List<TechnicianDashboardOrderDto> PendingOrders
        { get; set; } = [];
}

public sealed class TechnicianDashboardOrderDto
{
    public int ServiceOrderId { get; set; }

    public int? LabRequestId { get; set; }

    public int MedicalRecordId { get; set; }

    public string PatientName { get; set; } = "";

    public string DoctorName { get; set; } = "";

    public string ServiceName { get; set; } = "";

    public DateTime OrderedAt { get; set; }

    public string Status { get; set; } = "";
}