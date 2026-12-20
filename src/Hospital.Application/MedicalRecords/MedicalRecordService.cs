using Hospital.Application.Common;
using Hospital.Domain.Entities;
using Hospital.Domain.Enums;
using Hospital.Domain.Interfaces;

namespace Hospital.Application.MedicalRecords;

public sealed class MedicalRecordService(
    IMedicalRecordRepository repo,
    IAppointmentRepository appointmentRepo
) : IMedicalRecordService
{
    private static readonly TimeZoneInfo VietnamTime =
        TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh");

    private const int FollowUpDurationMinutes = 30;

    private const string DoctorWithdrawalReason =
        "Bác sĩ hủy chỉ định tái khám.";

    // ==================== HELPERS ====================

    private static string? Clean(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }

    private static DateTime Utc(DateTime value)
    {
        return DateTime.SpecifyKind(
            value, DateTimeKind.Utc);
    }

    private static DateTime? UtcNullable(DateTime? value)
    {
        return value.HasValue
            ? Utc(value.Value)
            : null;
    }

    private static DateOnly VietnamToday =>
        DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.UtcNow, VietnamTime));

    private static bool IsEditable(MedicalRecord record)
    {
        return record.Status == MedicalRecordStatus.Draft &&
               record.Appointment.Status ==
                   AppointmentStatus.InProgress;
    }

    private static bool HasActiveFollowUp(Appointment? item)
    {
        return item is not null &&
               item.Status != AppointmentStatus.Cancelled &&
               item.Status != AppointmentStatus.Missed;
    }

    // =====================================================
    // FOLLOW-UP - CREATE / UPDATE / CANCEL
    // =====================================================

    private async Task<ApiResponse<bool>> ApplyFollowUpAsync(
        MedicalRecord record,
        bool? requiresFollowUp,
        DateOnly? proposedDate,
        string? notes,
        bool isFree,
        CancellationToken ct)
    {
        // Frontend cũ chưa gửi thuộc tính tái khám:
        // không tự động hủy hoặc thay đổi chỉ định hiện tại.

        if (!requiresFollowUp.HasValue)
        {
            return ApiResponse<bool>.Ok(true);
        }

        var existing = record.FollowUpAppointment;

        // ==================== DOCTOR WITHDRAWS FOLLOW-UP ====================

        if (!requiresFollowUp.Value)
        {
            if (existing is null)
            {
                return ApiResponse<bool>.Ok(true);
            }

            if (existing.Status is
                AppointmentStatus.Cancelled or
                AppointmentStatus.Missed)
            {
                return ApiResponse<bool>.Ok(true);
            }

            if (existing.Status !=
                AppointmentStatus.PendingFollowUp)
            {
                return ApiResponse<bool>.Fail(
                    "Lịch tái khám đã được xác nhận hoặc xử lý. " +
                    "Không thể hủy bằng cách bỏ chỉ định.",
                    409);
            }

            existing.Status = AppointmentStatus.Cancelled;

            existing.CancellationReason =
                DoctorWithdrawalReason;

            return ApiResponse<bool>.Ok(
                true, "Đã hủy đề xuất tái khám.");
        }

        // ==================== VALIDATE INPUT ====================

        if (!proposedDate.HasValue)
        {
            return ApiResponse<bool>.Fail(
                "Vui lòng chọn ngày dự kiến tái khám.", 400);
        }

        if (notes?.Length > 2000)
        {
            return ApiResponse<bool>.Fail(
                "Ghi chú tái khám tối đa 2000 ký tự.", 400);
        }

        var selectedDate = proposedDate.Value;

        var cleanedNotes = Clean(notes);

        // ==================== EXISTING FOLLOW-UP ====================

        if (existing is not null)
        {
            var sameProposal =
                existing.FollowUpProposedDate == selectedDate &&
                existing.FollowUpNotes == cleanedNotes &&
                existing.IsFreeFollowUp == isFree;

            if (existing.Status != AppointmentStatus.PendingFollowUp &&
                existing.Status != AppointmentStatus.Cancelled)
            {
                // Cho phép lưu các thông tin bệnh án khác nếu
                // chỉ định tái khám không bị thay đổi.

                if (existing.Status != AppointmentStatus.Missed &&
                    sameProposal)
                {
                    return ApiResponse<bool>.Ok(true);
                }

                return ApiResponse<bool>.Fail(
                    "Lịch tái khám đã được xác nhận hoặc xử lý. " +
                    "Không thể thay đổi chỉ định trực tiếp.",
                    409);
            }

            if (existing.Status == AppointmentStatus.Cancelled &&
                existing.CancellationReason !=
                    DoctorWithdrawalReason)
            {
                return ApiResponse<bool>.Fail(
                    "Lịch tái khám đã bị hủy bởi bệnh nhân, " +
                    "lễ tân hoặc hệ thống. Không thể tự động mở lại.",
                    409);
            }
        }

        // ==================== VALIDATE DATE ====================

        if (selectedDate <= VietnamToday ||
            selectedDate == DateOnly.MaxValue)
        {
            return ApiResponse<bool>.Fail(
                "Ngày dự kiến tái khám phải sau ngày hiện tại.",
                400);
        }

        // ==================== VALIDATE DOCTOR ====================

        ct.ThrowIfCancellationRequested();

        var doctor = await appointmentRepo.GetDoctorAsync(
            record.Appointment.DoctorId);

        if (doctor is null || !doctor.IsActive)
        {
            return ApiResponse<bool>.Fail(
                "Bác sĩ không còn hoạt động.", 409);
        }

        // ==================== VALIDATE WORK SCHEDULE ====================

        var schedules = await appointmentRepo.GetSchedulesAsync(
            record.Appointment.DoctorId);

        var hasSchedule = schedules.Any(s =>
            s.IsActive &&
            s.DayOfWeek == selectedDate.DayOfWeek &&
            s.StartTime < s.EndTime &&
            (s.EndTime.ToTimeSpan() -
             s.StartTime.ToTimeSpan()).TotalMinutes
                >= FollowUpDurationMinutes);

        if (!hasSchedule)
        {
            return ApiResponse<bool>.Fail(
                $"Bác sĩ không có ca làm việc phù hợp vào ngày " +
                $"{selectedDate:dd/MM/yyyy}. " +
                "Vui lòng chọn ngày khác.",
                409);
        }

        // Lịch đang chờ không có giờ khám chính thức.
        // AppointmentDate tạm lưu 00:00 giờ Việt Nam.
        // Không được dùng giá trị này để giữ khung giờ.

        var localPlaceholder = selectedDate.ToDateTime(
            TimeOnly.MinValue,
            DateTimeKind.Unspecified);

        var placeholderUtc =
            TimeZoneInfo.ConvertTimeToUtc(
                localPlaceholder, VietnamTime);

        // ==================== CREATE NEW FOLLOW-UP ====================

        if (existing is null)
        {
            var followUp = new Appointment
            {
                PatientId = record.Appointment.PatientId,

                DoctorId = record.Appointment.DoctorId,

                PreviousMedicalRecord = record,

                AppointmentDate = placeholderUtc,

                DurationMinutes = FollowUpDurationMinutes,

                Status = AppointmentStatus.PendingFollowUp,

                FollowUpProposedDate = selectedDate,

                FollowUpNotes = cleanedNotes,

                IsFreeFollowUp = isFree,

                FollowUpRequestedAt = DateTime.UtcNow
            };

            record.FollowUpAppointment = followUp;

            // Nếu record đã tồn tại thì add Appointment mới.
            // Nếu record đang được tạo, repo.AddAsync(record)
            // sẽ thêm cả graph và tự gán Foreign Key khi SaveChanges.

            if (record.Id > 0)
            {
                await appointmentRepo.AddAppointmentAsync(
                    followUp);
            }

            return ApiResponse<bool>.Ok(
                true, "Đã tạo đề xuất tái khám.");
        }

        // ==================== NO CHANGES ====================

        if (existing.Status == AppointmentStatus.PendingFollowUp &&
            existing.FollowUpProposedDate == selectedDate &&
            existing.FollowUpNotes == cleanedNotes &&
            existing.IsFreeFollowUp == isFree)
        {
            return ApiResponse<bool>.Ok(true);
        }

        // ==================== UPDATE EXISTING FOLLOW-UP ====================

        // Chỉ cập nhật đúng Appointment cũ.
        // Không insert thêm bản ghi thứ hai.

        existing.AppointmentDate = placeholderUtc;

        existing.FollowUpProposedDate = selectedDate;

        existing.FollowUpNotes = cleanedNotes;

        existing.IsFreeFollowUp = isFree;

        existing.DurationMinutes = FollowUpDurationMinutes;

        existing.Status = AppointmentStatus.PendingFollowUp;

        existing.FollowUpRequestedAt = DateTime.UtcNow;

        existing.FollowUpConfirmedAt = null;

        existing.FollowUpConfirmedByUserId = null;

        existing.FollowUpReminderSentAt = null;

        existing.CheckedInAt = null;

        existing.CancellationReason = null;

        return ApiResponse<bool>.Ok(
            true, "Đã cập nhật đề xuất tái khám.");
    }

    // ==================== MAP SERVICE ORDER ====================

    private static MedicalRecordServiceOrderDto MapOrder(
        ServiceOrder order)
    {
        return new MedicalRecordServiceOrderDto
        {
            Id = order.Id,

            MedicalRecordId = order.MedicalRecordId,

            ServiceId = order.ServiceId,

            LabRequestId = order.LabRequestId,

            ServiceName = order.Service.Name,

            RequiresLabResult =
                order.Service.RequiresLabResult,

            UnitPrice = order.UnitPrice,

            Status = order.Status,

            OrderedAt = Utc(order.OrderedAt),

            Notes = order.Notes,

            LabResultId =
                order.LabResult?.Status ==
                    LabResultStatus.Confirmed
                    ? order.LabResult.Id
                    : null,

            HasConfirmedResult =
                order.LabResult?.Status ==
                    LabResultStatus.Confirmed
        };
    }

    // ==================== MAP LAB RESULT ====================

    private static MedicalRecordLabResultDto MapLabResult(
        ServiceOrder order)
    {
        var result = order.LabResult!;

        return new MedicalRecordLabResultDto
        {
            Id = result.Id,

            ServiceOrderId = order.Id,

            MedicalRecordId = order.MedicalRecordId,

            ServiceName = order.Service.Name,

            ResultText = result.ResultText,

            Status = result.Status,

            CreatedAt = Utc(result.CreatedAt),

            ConfirmedAt =
                UtcNullable(result.ConfirmedAt)
        };
    }

    // ==================== MAP PRESCRIPTION ====================

    private static MedicalRecordPrescriptionDto MapPrescription(
        Prescription prescription)
    {
        var details = prescription.Details

            .OrderBy(d => d.Id)

            .Select(d => new MedicalRecordPrescriptionDetailDto
            {
                Id = d.Id,

                MedicationId = d.MedicationId,

                MedicationName = d.Medication.Name,

                Unit = d.Medication.Unit,

                Quantity = d.Quantity,

                Dosage = d.Dosage,

                UnitPrice = d.UnitPrice,

                TotalAmount = d.UnitPrice * d.Quantity
            })
            .ToList();

        var isDispensed =
            prescription.Details.Count > 0 &&

            prescription.Details.All(d =>
                d.Quantity > 0 &&

                d.Dispensations.Sum(
                    x => (long)x.QuantityDispensed)
                    >= d.Quantity);

        return new MedicalRecordPrescriptionDto
        {
            Id = prescription.Id,

            MedicalRecordId = prescription.MedicalRecordId,

            Status = prescription.Status,

            CreatedAt = Utc(prescription.CreatedAt),

            Notes = prescription.Notes,

            IsDispensed = isDispensed,

            Details = details,

            TotalAmount = details.Sum(d => d.TotalAmount)
        };
    }

    // ==================== MAP MEDICAL RECORD ====================

    private static MedicalRecordDto Map(
        MedicalRecord record,
        bool patientView = false)
    {
        var appointment = record.Appointment;

        var patient = appointment.Patient;

        var followUp = record.FollowUpAppointment;

        var activeOrders = record.ServiceOrders
            .Where(o =>
                o.Status != ServiceOrderStatus.Cancelled)
            .ToList();

        var hasLabOrders = activeOrders.Any(o =>
            o.Service.RequiresLabResult);

        var hasPendingLabOrders = activeOrders.Any(o =>
            o.Service.RequiresLabResult &&
            (
                o.Status != ServiceOrderStatus.Completed ||
                o.LabResult is null ||
                o.LabResult.Status != LabResultStatus.Confirmed
            ));

        var hasPendingServiceOrders = activeOrders.Any(o =>
            o.Status != ServiceOrderStatus.Completed);

        var hasUnconfirmedPrescription =
            record.Prescription?.Status ==
                PrescriptionStatus.Draft;

        var visibleOrders = record.ServiceOrders

            .Where(o =>
                !patientView ||
                o.Status == ServiceOrderStatus.Completed)

            .OrderBy(o => o.OrderedAt)

            .ThenBy(o => o.Id)

            .ToList();

        var labResults = visibleOrders

            .Where(o =>
                o.Status == ServiceOrderStatus.Completed &&
                o.Service.RequiresLabResult &&
                o.LabResult is not null &&
                o.LabResult.Status == LabResultStatus.Confirmed)

            .Select(MapLabResult)

            .ToList();

        var prescription = record.Prescription;

        if (patientView &&
            prescription?.Status != PrescriptionStatus.Confirmed)
        {
            prescription = null;
        }

        var canComplete =
            !patientView &&
            IsEditable(record) &&
            !string.IsNullOrWhiteSpace(record.Diagnosis) &&
            !string.IsNullOrWhiteSpace(record.Treatment) &&
            !hasPendingLabOrders &&
            !hasPendingServiceOrders &&
            !hasUnconfirmedPrescription;

        return new MedicalRecordDto
        {
            Id = record.Id,

            AppointmentId = record.AppointmentId,

            PatientId = appointment.PatientId,

            DoctorId = appointment.DoctorId,

            Symptoms = record.Symptoms,

            Diagnosis = record.Diagnosis,

            Treatment = record.Treatment,

            Status = record.Status,

            CreatedAt = Utc(record.CreatedAt),

            // ==================== PATIENT ====================

            PatientName = patient?.FullName ?? "",

            PatientPhone = patient?.Phone,

            PatientDateOfBirth = patient?.DateOfBirth,

            PatientGender = patient?.Gender,

            // ==================== DOCTOR ====================

            DoctorName = appointment.Doctor?.FullName ?? "",

            AppointmentDate = Utc(appointment.AppointmentDate),

            // ==================== WORKFLOW ====================

            HasLabOrders = patientView
                ? visibleOrders.Any(o =>
                    o.Service.RequiresLabResult)
                : hasLabOrders,

            HasPrescription = prescription is not null,

            HasPendingLabOrders = hasPendingLabOrders,

            HasPendingServiceOrders = hasPendingServiceOrders,

            HasUnconfirmedPrescription =
                !patientView && hasUnconfirmedPrescription,

            IsReadOnly =
                patientView || !IsEditable(record),

            CanComplete = canComplete,

            // ==================== PREVIOUS RECORD ====================

            PreviousMedicalRecordId =
                appointment.PreviousMedicalRecordId,

            // ==================== NEXT FOLLOW-UP ====================

            RequiresFollowUp =
                HasActiveFollowUp(followUp),

            FollowUpAppointmentId =
                followUp?.Id,

            FollowUpProposedDate =
                followUp?.FollowUpProposedDate,

            FollowUpNotes =
                followUp?.FollowUpNotes,

            IsFreeFollowUp =
                followUp?.IsFreeFollowUp ?? false,

            FollowUpStatus =
                followUp?.Status,

            FollowUpRequestedAt =
                UtcNullable(followUp?.FollowUpRequestedAt),

            FollowUpConfirmedAt =
                UtcNullable(followUp?.FollowUpConfirmedAt),

            FollowUpAppointmentDate =
                followUp is not null &&
                followUp.FollowUpConfirmedAt.HasValue
                    ? Utc(followUp.AppointmentDate)
                    : null,

            FollowUpCancellationReason =
                followUp?.CancellationReason,

            // ==================== REGISTERED SERVICES ====================

            RegisteredServices = appointment.RegisteredServices

                .Select(r => new RegisteredServiceInfoDto
                {
                    ServiceId = r.ServiceId,

                    ServiceName = r.Service.Name,

                    RequiresLabResult =
                        r.Service.RequiresLabResult,

                    ReferencePrice = r.Service.Price
                })
                .OrderBy(r => r.ServiceName)
                .ToList(),

            // ==================== SERVICE ORDERS ====================

            ServiceOrders = visibleOrders
                .Select(MapOrder)
                .ToList(),

            // ==================== LAB RESULTS ====================

            LabResults = labResults,

            // ==================== PRESCRIPTION ====================

            Prescription = prescription is not null
                ? MapPrescription(prescription)
                : null
        };
    }

    // =====================================================
    // CREATE MEDICAL RECORD
    // =====================================================

    public async Task<ApiResponse<MedicalRecordDto>>
        CreateAsync(
            int doctorUserId,
            CreateMedicalRecordDto dto,
            CancellationToken ct = default)
    {
        if (dto is null || dto.AppointmentId <= 0)
        {
            return ApiResponse<MedicalRecordDto>.Fail(
                "Thông tin hồ sơ khám không hợp lệ.", 400);
        }

        if (dto.Symptoms?.Length > 2000 ||
            dto.Diagnosis?.Length > 2000 ||
            dto.Treatment?.Length > 2000)
        {
            return ApiResponse<MedicalRecordDto>.Fail(
                "Mỗi trường hồ sơ tối đa 2000 ký tự.", 400);
        }

        return await repo.InTransactionAsync(async token =>
        {
            var appointment = await repo.GetAppointmentAsync(
                dto.AppointmentId, token);

            if (appointment is null)
            {
                return ApiResponse<MedicalRecordDto>.Fail(
                    "Không tìm thấy lịch khám.", 404);
            }

            if (!await repo.IsAssignedDoctorAsync(
                doctorUserId,
                appointment.Id,
                token))
            {
                return ApiResponse<MedicalRecordDto>.Fail(
                    "Bạn không phải bác sĩ được phân công.", 403);
            }

            if (appointment.Status != AppointmentStatus.InProgress)
            {
                return ApiResponse<MedicalRecordDto>.Fail(
                    "Chỉ được tạo hồ sơ khi đang khám.", 409);
            }

            var existing =
                await repo.GetByAppointmentIdAsync(
                    appointment.Id, token);

            if (existing is not null)
            {
                return ApiResponse<MedicalRecordDto>.Fail(
                    "Lịch khám đã có hồ sơ khám bệnh.", 409);
            }

            var record = new MedicalRecord
            {
                AppointmentId = appointment.Id,

                Appointment = appointment,

                Symptoms = Clean(dto.Symptoms),

                Diagnosis = Clean(dto.Diagnosis),

                Treatment = Clean(dto.Treatment),

                Status = MedicalRecordStatus.Draft,

                CreatedAt = DateTime.UtcNow
            };

            // ==================== FOLLOW-UP ====================

            var followUpResult = await ApplyFollowUpAsync(
                record,
                dto.RequiresFollowUp,
                dto.FollowUpProposedDate,
                dto.FollowUpNotes,
                dto.IsFreeFollowUp,
                token);

            if (!followUpResult.Success)
            {
                return ApiResponse<MedicalRecordDto>.Fail(
                    followUpResult.Message ??
                        "Chỉ định tái khám không hợp lệ.",
                    followUpResult.StatusCode);
            }

            // Lưu bệnh án và lịch tái khám trong cùng transaction.

            await repo.AddAsync(record, token);

            await repo.SaveChangesAsync(token);

            return ApiResponse<MedicalRecordDto>.Ok(
                Map(record),
                HasActiveFollowUp(record.FollowUpAppointment)
                    ? "Tạo hồ sơ khám và đề xuất tái khám thành công."
                    : "Tạo hồ sơ khám thành công.");

        }, ct);
    }

    // ==================== GET BY ID ====================

    public async Task<ApiResponse<MedicalRecordDto>>
        GetByIdAsync(
            int actorUserId,
            int id,
            CancellationToken ct = default)
    {
        var record = await repo.GetByIdAsync(id, ct);

        return await ReadRecordAsync(
            actorUserId, record, ct);
    }

    // ==================== GET BY APPOINTMENT ====================

    public async Task<ApiResponse<MedicalRecordDto>>
        GetByAppointmentIdAsync(
            int actorUserId,
            int appointmentId,
            CancellationToken ct = default)
    {
        var record = await repo.GetByAppointmentIdAsync(
            appointmentId, ct);

        return await ReadRecordAsync(
            actorUserId, record, ct);
    }

    // ==================== READ AUTHORIZATION ====================

    private async Task<ApiResponse<MedicalRecordDto>>
        ReadRecordAsync(
            int actorUserId,
            MedicalRecord? record,
            CancellationToken ct)
    {
        if (record is null)
        {
            return ApiResponse<MedicalRecordDto>.Fail(
                "Không tìm thấy hồ sơ khám.", 404);
        }

        if (await repo.IsAssignedDoctorAsync(
            actorUserId, record.AppointmentId, ct))
        {
            return ApiResponse<MedicalRecordDto>.Ok(
                Map(record));
        }

        if (record.Status == MedicalRecordStatus.Completed &&
            record.Appointment.Status == AppointmentStatus.Completed &&
            await repo.IsPatientOwnerAsync(
                actorUserId,
                record.AppointmentId,
                ct))
        {
            return ApiResponse<MedicalRecordDto>.Ok(
                Map(record, patientView: true));
        }

        return ApiResponse<MedicalRecordDto>.Fail(
            "Không tìm thấy hồ sơ trong phạm vi được truy cập.",
            404);
    }

    // =====================================================
    // GET PREVIOUS MEDICAL RECORD
    // =====================================================

    public async Task<ApiResponse<MedicalRecordDto>>
        GetPreviousMedicalRecordAsync(
            int doctorUserId,
            int medicalRecordId,
            CancellationToken ct = default)
    {
        var current = await repo.GetByIdAsync(
            medicalRecordId, ct);

        if (current is null)
        {
            return ApiResponse<MedicalRecordDto>.Fail(
                "Không tìm thấy hồ sơ khám hiện tại.", 404);
        }

        // Kiểm tra bác sĩ phụ trách ca tái khám hiện tại.

        if (!await repo.IsAssignedDoctorAsync(
            doctorUserId,
            current.AppointmentId,
            ct))
        {
            return ApiResponse<MedicalRecordDto>.Fail(
                "Không tìm thấy hồ sơ trong phạm vi được truy cập.",
                404);
        }

        var previousId =
            current.Appointment.PreviousMedicalRecordId;

        if (!previousId.HasValue)
        {
            return ApiResponse<MedicalRecordDto>.Fail(
                "Hồ sơ này không có bệnh án lần trước được liên kết.",
                404);
        }

        var previous = await repo.GetByIdAsync(
            previousId.Value, ct);

        if (previous is null ||
            previous.Id == current.Id ||
            previous.Appointment.PatientId !=
                current.Appointment.PatientId ||
            previous.Appointment.DoctorId !=
                current.Appointment.DoctorId ||
            previous.Status != MedicalRecordStatus.Completed ||
            previous.Appointment.Status !=
                AppointmentStatus.Completed)
        {
            return ApiResponse<MedicalRecordDto>.Fail(
                "Không tìm thấy bệnh án lần trước hợp lệ.",
                404);
        }

        if (!await repo.IsAssignedDoctorAsync(
            doctorUserId,
            previous.AppointmentId,
            ct))
        {
            return ApiResponse<MedicalRecordDto>.Fail(
                "Không có quyền truy cập bệnh án lần trước.", 403);
        }

        var result = Map(previous);

        // Bệnh án cũ chỉ dùng để đối chiếu, không chỉnh sửa.

        result.IsReadOnly = true;

        result.CanComplete = false;

        return ApiResponse<MedicalRecordDto>.Ok(
            result,
            "Lấy bệnh án lần trước thành công.");
    }

    // ==================== DOCTOR RECORDS ====================

    public async Task<ApiResponse<List<MedicalRecordDto>>>
        GetDoctorRecordsAsync(
            int doctorUserId,
            CancellationToken ct = default)
    {
        var records = await repo.GetDoctorRecordsAsync(
            doctorUserId, ct);

        return ApiResponse<List<MedicalRecordDto>>.Ok(
            records.Select(r => Map(r)).ToList(),
            "Lấy danh sách hồ sơ khám thành công.");
    }

    // ==================== PATIENT HISTORY ====================

    public async Task<ApiResponse<List<MedicalRecordDto>>>
        GetPatientHistoryAsync(
            int patientUserId,
            CancellationToken ct = default)
    {
        var records = await repo.GetPatientRecordsAsync(
            patientUserId, ct);

        return ApiResponse<List<MedicalRecordDto>>.Ok(
            records
                .Select(r => Map(r, patientView: true))
                .ToList(),
            "Lấy lịch sử khám bệnh thành công.");
    }

    // =====================================================
    // UPDATE MEDICAL RECORD
    // =====================================================

    public async Task<ApiResponse<MedicalRecordDto>>
        UpdateAsync(
            int doctorUserId,
            int id,
            UpdateMedicalRecordDto dto,
            CancellationToken ct = default)
    {
        if (dto is null)
        {
            return ApiResponse<MedicalRecordDto>.Fail(
                "Thông tin cập nhật không hợp lệ.", 400);
        }

        if (dto.Symptoms?.Length > 2000 ||
            dto.Diagnosis?.Length > 2000 ||
            dto.Treatment?.Length > 2000)
        {
            return ApiResponse<MedicalRecordDto>.Fail(
                "Mỗi trường hồ sơ tối đa 2000 ký tự.", 400);
        }

        return await repo.InTransactionAsync(async token =>
        {
            var record = await repo.GetByIdAsync(id, token);

            if (record is null)
            {
                return ApiResponse<MedicalRecordDto>.Fail(
                    "Không tìm thấy hồ sơ khám.", 404);
            }

            if (!await repo.IsAssignedDoctorAsync(
                doctorUserId,
                record.AppointmentId,
                token))
            {
                return ApiResponse<MedicalRecordDto>.Fail(
                    "Bạn không phải bác sĩ được phân công.", 403);
            }

            if (!IsEditable(record))
            {
                return ApiResponse<MedicalRecordDto>.Fail(
                    "Hồ sơ đã hoàn thành hoặc không còn " +
                    "ở trạng thái đang khám. Không thể chỉnh sửa.",
                    409);
            }

            // Kiểm tra và xử lý tái khám trước khi lưu bệnh án.

            var followUpResult = await ApplyFollowUpAsync(
                record,
                dto.RequiresFollowUp,
                dto.FollowUpProposedDate,
                dto.FollowUpNotes,
                dto.IsFreeFollowUp,
                token);

            if (!followUpResult.Success)
            {
                return ApiResponse<MedicalRecordDto>.Fail(
                    followUpResult.Message ??
                        "Chỉ định tái khám không hợp lệ.",
                    followUpResult.StatusCode);
            }

            record.Symptoms = Clean(dto.Symptoms);

            record.Diagnosis = Clean(dto.Diagnosis);

            record.Treatment = Clean(dto.Treatment);

            await repo.SaveChangesAsync(token);

            return ApiResponse<MedicalRecordDto>.Ok(
                Map(record),
                "Cập nhật hồ sơ khám thành công.");

        }, ct);
    }

    // ==================== COMPLETE BY RECORD ====================

    public Task<ApiResponse<MedicalRecordDto>>
        CompleteAsync(
            int doctorUserId,
            int id,
            CancellationToken ct = default)
    {
        return CompleteInternalAsync(
            doctorUserId,
            id,
            null,
            ct);
    }

    // ==================== COMPLETE BY APPOINTMENT ====================

    public Task<ApiResponse<MedicalRecordDto>>
        CompleteByAppointmentAsync(
            int doctorUserId,
            int appointmentId,
            CancellationToken ct = default)
    {
        return CompleteInternalAsync(
            doctorUserId,
            null,
            appointmentId,
            ct);
    }

    // =====================================================
    // COMPLETE MEDICAL RECORD
    // =====================================================

    private async Task<ApiResponse<MedicalRecordDto>>
        CompleteInternalAsync(
            int doctorUserId,
            int? recordId,
            int? appointmentId,
            CancellationToken ct)
    {
        return await repo.InTransactionAsync(async token =>
        {
            MedicalRecord? record;

            if (recordId.HasValue)
            {
                record = await repo.GetByIdAsync(
                    recordId.Value, token);
            }
            else
            {
                record = await repo.GetByAppointmentIdAsync(
                    appointmentId!.Value, token);
            }

            if (record is null)
            {
                return ApiResponse<MedicalRecordDto>.Fail(
                    "Bác sĩ cần tạo hồ sơ khám trước khi hoàn thành.",
                    409);
            }

            if (!await repo.IsAssignedDoctorAsync(
                doctorUserId,
                record.AppointmentId,
                token))
            {
                return ApiResponse<MedicalRecordDto>.Fail(
                    "Bạn không phải bác sĩ được phân công.", 403);
            }

            if (record.Status != MedicalRecordStatus.Draft)
            {
                return ApiResponse<MedicalRecordDto>.Fail(
                    "Hồ sơ đã hoàn thành và đã được khóa.", 409);
            }

            if (record.Appointment.Status !=
                AppointmentStatus.InProgress)
            {
                return ApiResponse<MedicalRecordDto>.Fail(
                    "Lịch khám không ở trạng thái đang khám.", 409);
            }

            if (string.IsNullOrWhiteSpace(record.Diagnosis))
            {
                return ApiResponse<MedicalRecordDto>.Fail(
                    "Bác sĩ chưa nhập chẩn đoán.", 400);
            }

            if (string.IsNullOrWhiteSpace(record.Treatment))
            {
                return ApiResponse<MedicalRecordDto>.Fail(
                    "Bác sĩ chưa nhập hướng điều trị.", 400);
            }

            if (await repo.HasPendingLabOrdersAsync(
                record.Id, token))
            {
                return ApiResponse<MedicalRecordDto>.Fail(
                    "Bệnh nhân còn xét nghiệm đang chờ kết quả " +
                    "hoặc chưa được kỹ thuật viên xác nhận.",
                    409);
            }

            if (await repo.HasPendingServiceOrdersAsync(
                record.Id, token))
            {
                return ApiResponse<MedicalRecordDto>.Fail(
                    "Còn dịch vụ chưa hoàn thành. " +
                    "Vui lòng xử lý các chỉ định trước khi kết thúc.",
                    409);
            }

            if (await repo.HasUnconfirmedPrescriptionAsync(
                record.Id, token))
            {
                return ApiResponse<MedicalRecordDto>.Fail(
                    "Đơn thuốc đang ở trạng thái bản nháp. " +
                    "Bác sĩ cần xác nhận hoặc hủy đơn trước khi hoàn tất.",
                    409);
            }

            // Không bắt buộc xét nghiệm, kê đơn hoặc tái khám.

            record.Status = MedicalRecordStatus.Completed;

            record.Appointment.Status =
                AppointmentStatus.Completed;

            // Lịch tái khám vẫn giữ trạng thái PendingFollowUp.
            // Lễ tân và bệnh nhân có thể xác nhận sau khi
            // bệnh án lần trước đã hoàn thành.

            await repo.SaveChangesAsync(token);

            return ApiResponse<MedicalRecordDto>.Ok(
                Map(record),
                HasActiveFollowUp(record.FollowUpAppointment)
                    ? "Hoàn thành hồ sơ khám. " +
                      "Lịch tái khám đang chờ xác nhận."
                    : "Hoàn thành hồ sơ khám thành công.");

        }, ct);
    }
}