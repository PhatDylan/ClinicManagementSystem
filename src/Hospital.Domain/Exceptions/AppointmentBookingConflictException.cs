namespace Hospital.Domain.Interfaces;

public sealed class AppointmentBookingConflictException : Exception
{
    public AppointmentBookingConflictException(Exception innerException) : base("Dữ liệu lịch hẹn đang được cập nhật.", innerException)
    {
        
    }
}