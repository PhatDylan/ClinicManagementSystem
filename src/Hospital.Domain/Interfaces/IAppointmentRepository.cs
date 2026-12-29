using Hospital.Domain.Entities;

namespace Hospital.Domain.Interfaces;

public interface IAppointmentRepository
{
    // ==================== DOCTORS / PATIENTS ====================

    Task<Doctor?> GetDoctorAsync(int id);

    Task<Patient?> GetPatientAsync(int id);

    Task<Patient?> GetPatientByUserAsync(int userId);

    Task<Doctor?> GetDoctorByUserAsync(int userId);

    Task<bool> IsActiveReceptionistAsync(int userId);

    // ==================== SCHEDULES ====================

    Task<List<DoctorSchedule>> GetAllSchedulesAsync();

    Task<DoctorSchedule?> GetScheduleAsync(int id);

    Task<List<DoctorSchedule>> GetSchedulesAsync(int doctorId);

    Task<DoctorScheduleOverride?> GetScheduleOverrideAsync(
        int scheduleId,
        DateOnly date);

    Task DeleteScheduleOverrideAsync(
        DoctorScheduleOverride scheduleOverride);

    Task<List<DoctorScheduleOverride>> GetScheduleOverridesAsync(
        int[] scheduleIds,
        DateOnly fromDate,
        DateOnly toDate);

    Task<List<DoctorScheduleOverride>>
        GetScheduleOverridesForDateAsync(DateOnly date);

    Task<List<Appointment>> GetScheduleAppointmentsAsync(
        int scheduleId,
        DateTime fromUtc,
        DateTime? toUtc);

    // ==================== APPOINTMENTS ====================

    Task<List<Appointment>> GetAppointmentsAsync(
        DateTime? from,
        DateTime? to);

    Task<List<Appointment>> GetMissedAppointmentCandidatesAsync(
        DateTime startUtc,
        DateTime endUtc);

    Task<List<Appointment>> GetPatientAppointmentsAsync(
        int patientId);

    Task<List<Appointment>> GetDoctorAppointmentsAsync(
        int doctorId);

    Task<Appointment?> GetAppointmentAsync(int id);

    // ==================== ROOM HISTORY ====================

    Task<List<AppointmentRoomHistory>> GetRoomHistoryAsync(
        int appointmentId);

    // ==================== FOLLOW-UP ====================

    Task<List<Appointment>> GetPendingFollowUpsAsync();

    Task<List<Appointment>> GetOccupiedAppointmentsAsync(
        int doctorId,
        int patientId,
        DateTime startUtc,
        DateTime endUtc,
        int? excludeId = null,
        int[]? roomIds = null,
        int[]? doctorIds = null);

    // ==================== VALIDATION ====================

    Task<bool> HasScheduleConflictAsync(
        int doctorId,
        DayOfWeek day,
        TimeOnly start,
        TimeOnly end,
        int? excludeId = null);

    Task<bool> IsDoctorAvailableAsync(
        int doctorId,
        DayOfWeek day,
        TimeOnly start,
        TimeOnly end);

    Task<bool> HasAppointmentConflictAsync(
        int doctorId,
        int patientId,
        DateTime startUtc,
        DateTime endUtc,
        int? excludeId = null,
        int? roomId = null);

    // ==================== CREATE ====================

    Task AddScheduleAsync(DoctorSchedule schedule);

    Task AddScheduleOverrideAsync(
        DoctorScheduleOverride scheduleOverride);

    Task AddAppointmentAsync(Appointment appointment);

    // ==================== SERVICES ====================

    Task<List<Service>> GetBookableServicesAsync();

    Task<List<DoctorScheduleOverride>> GetDoctorSubstituteOverridesAsync(int doctorId, DateOnly fromDate);


    // ==================== SAVE ====================

    Task SaveChangesAsync();

    Task<T> InTransactionAsync<T>(
        Func<Task<T>> action);
}