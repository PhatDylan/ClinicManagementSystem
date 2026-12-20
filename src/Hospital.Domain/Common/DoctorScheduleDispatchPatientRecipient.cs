namespace Hospital.Domain.Common;

public sealed record DoctorScheduleDispatchPatientRecipient(
    int UserId,
    int AppointmentId,
    DateOnly AppointmentDate);
