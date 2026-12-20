using Hospital.Domain.Entities;

namespace Hospital.Domain.Interfaces;

public interface IConsultationRoomRepository
{
    Task<List<ConsultationRoom>> GetAllAsync();

    Task<ConsultationRoom?> GetByIdAsync(int id);

    Task<bool> CodeExistsAsync(string code);

    Task AddAsync(ConsultationRoom room);

    Task<bool> HasActiveSchedulesAsync(int roomId);

    Task<bool> HasActiveAppointmentsAsync(int roomId);

    Task<List<DoctorSchedule>> GetRoomSchedulesAsync(
        DayOfWeek day,
        TimeOnly start,
        TimeOnly end,
        int? excludeScheduleId = null);

    Task SaveChangesAsync();

    Task<T> InTransactionAsync<T>(
        Func<Task<T>> action);
}