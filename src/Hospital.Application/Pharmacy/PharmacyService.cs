using AutoMapper;
using Hospital.Application.Common;
using Hospital.Application.Interfaces;
using Hospital.Domain.Entities;
using Hospital.Domain.Enums;
using Hospital.Domain.Interfaces;
using Hospital.Domain.StockBatches;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Application.Pharmacy;

public sealed class PharmacyService : ServiceBase<Medication, MedicationDto, CreateMedicationDto, int>, IPharmacyService
{
    private readonly IPharmacyRepository _repo;
    private readonly ICacheService _cache;

    private const string MedicationsCacheKey = "pharmacy:medications:all";

    private const int ExpiryWarningDays = 30;

    private static readonly TimeSpan VietnamOffset =
        TimeSpan.FromHours(7);

    private static DateOnly Today =>
        DateOnly.FromDateTime(
            DateTimeOffset.UtcNow
                .ToOffset(VietnamOffset)
                .DateTime);

    public PharmacyService(IPharmacyRepository repo, IUnitOfWork uow, IMapper mapper, ICacheService cache) : base(repo, uow, mapper)
    {
        _repo = repo;
        _cache = cache;
    }

    private Task InvalidateMedicationsCacheAsync(CancellationToken ct = default) => _cache.RemoveAsync(MedicationsCacheKey);
    // =====================================================
    // HELPERS
    // =====================================================

    private static bool IsRecordEditable(
        MedicalRecord record)
    {
        return record.Status == MedicalRecordStatus.Draft &&

               record.Appointment.Status ==
                   AppointmentStatus.InProgress;
    }

    private static bool IsRecordCompleted(
        MedicalRecord record)
    {
        return record.Status ==
                   MedicalRecordStatus.Completed &&

               record.Appointment.Status ==
                   AppointmentStatus.Completed;
    }

    private static bool IsBatchUsable(
        MedicationBatch batch,
        DateOnly usableThrough)
    {
        return batch.Stock > 0 &&

               !string.IsNullOrWhiteSpace(
                   batch.BatchNumber) &&

               batch.ExpiryDate.HasValue &&

               batch.ExpiryDate.Value >= usableThrough;
    }

    private static string GetExpiryStatus(
        MedicationBatch batch,
        DateOnly today)
    {
        if (string.IsNullOrWhiteSpace(batch.BatchNumber) ||

            !batch.ExpiryDate.HasValue)
        {
            return "Unverified";
        }

        if (batch.ExpiryDate.Value < today)
        {
            return "Expired";
        }

        if (batch.ExpiryDate.Value <=
            today.AddDays(ExpiryWarningDays))
        {
            return "ExpiringSoon";
        }

        return "Valid";
    }

    // =====================================================
    // MAP MEDICATION
    // =====================================================

    private static MedicationDto Map(Medication m) => new()
    {
        Id = m.Id,

        Name = m.Name,

        Unit = m.Unit,

        Description = m.Description,

        Price = m.Price,

        Stock = m.Stock,

        ReservedStock = m.ReservedStock,

        AvailableStock = m.AvailableStock,

        IsActive = m.IsActive,

        LowStockThreshold = m.LowStockThreshold
    };

    // =====================================================
    // MAP PRESCRIPTION
    // =====================================================

    private static PrescriptionDto Map(Prescription p) => new()
    {
        Id = p.Id,

        MedicalRecordId = p.MedicalRecordId,

        Status = p.Status,

        CreatedAt = DateTime.SpecifyKind(
            p.CreatedAt,
            DateTimeKind.Utc),

        Notes = p.Notes,

        Details = p.Details

            .OrderBy(d => d.Id)

            .Select(d => new PrescriptionDetailDto
            {
                Id = d.Id,

                MedicationId = d.MedicationId,

                MedicationName = d.Medication.Name,

                Unit = d.Medication.Unit,

                Quantity = d.Quantity,

                Dosage = d.Dosage,

                UnitPrice = d.UnitPrice
            })

            .ToList()
    };

    // =====================================================
    // GET MEDICATIONS
    // =====================================================

    public async Task<ApiResponse<List<MedicationDto>>> GetMedicationsAsync(CancellationToken ct = default)
    {

        var cached = await _cache.GetAsync<List<MedicationDto>>(
            MedicationsCacheKey);

        if (cached is not null)
        {
            return ApiResponse<List<MedicationDto>>.Ok(cached);
        }

        var medications =
            await _repo.GetMedicationsAsync(ct);

        if (medications is null ||
            medications.Count == 0)
        {
            return ApiResponse<List<MedicationDto>>.Ok(
                [],
                "Chưa có thuốc nào trong danh mục.");
        }

        var result = medications.Select(Map).ToList();

        await _cache.SetAsync(
            MedicationsCacheKey,
            result,
            TimeSpan.FromMinutes(5));

        return ApiResponse<List<MedicationDto>>.Ok(result);
    }


    // =====================================================
    // ADMIN CREATE MEDICATION
    // =====================================================

    public async Task<ApiResponse<MedicationDto>>
        CreateMedicationAsync(
            CreateMedicationDto dto,
            CancellationToken ct = default)
    {
        if (dto is null ||

            string.IsNullOrWhiteSpace(dto.Name) ||

            string.IsNullOrWhiteSpace(dto.Unit) ||

            dto.Name.Trim().Length > 150 ||

            dto.Unit.Trim().Length > 30 ||

            dto.Description?.Trim().Length > 500 ||

            dto.Price is < 0m or > 1000000000m ||

            dto.Stock < 0 ||

            dto.LowStockThreshold < 0)
        {
            return ApiResponse<MedicationDto>.Fail(
                "Thông tin thuốc không hợp lệ.",
                400);
        }

        // Chỉ tạo danh mục, không nhập tồn kho trực tiếp.

        if (dto.Stock != 0)
        {
            return ApiResponse<MedicationDto>.Fail(
                "Không được nhập tồn kho trực tiếp. " +
                "Vui lòng sử dụng phiếu nhập thuốc theo lô.",
                400);
        }

        var medication = new Medication
        {
            Name = dto.Name.Trim(),

            Unit = dto.Unit.Trim(),

            Description = dto.Description?.Trim(),

            Price = dto.Price,

            Stock = 0,

            ReservedStock = 0,

            IsActive = true,

            LowStockThreshold = dto.LowStockThreshold
        };

        await _repo.AddMedicationAsync(
            medication,
            ct);

        await _repo.SaveChangesAsync(ct);

        await InvalidateMedicationsCacheAsync();

        return ApiResponse<MedicationDto>.Ok(
            Map(medication),
            "Tạo danh mục thuốc thành công.");
    }

    // =====================================================
    // ADMIN UPDATE MEDICATION
    // =====================================================

    public async Task<ApiResponse<MedicationDto>>
        UpdateMedicationAsync(
            int medicationId,
            UpdateMedicationDto dto,
            CancellationToken ct = default)
    {
        if (medicationId <= 0 ||

            dto is null ||

            string.IsNullOrWhiteSpace(dto.Name) ||

            string.IsNullOrWhiteSpace(dto.Unit) ||

            dto.Name.Trim().Length > 150 ||

            dto.Unit.Trim().Length > 30 ||

            dto.Description?.Trim().Length > 500 ||

            dto.Price is < 0m or > 1000000000m ||

            dto.Stock < 0 ||

            dto.LowStockThreshold < 0)
        {
            return ApiResponse<MedicationDto>.Fail(
                "Thông tin thuốc không hợp lệ.",
                400);
        }

        var medication =
            await _repo.GetMedicationByIdAsync(
                medicationId,
                ct);

        if (medication is null)
        {
            return ApiResponse<MedicationDto>.Fail(
                "Không tìm thấy thuốc.",
                404);
        }

        // Không được chỉnh sửa tồn kho trực tiếp.

        if (dto.Stock != medication.Stock)
        {
            return ApiResponse<MedicationDto>.Fail(
                "Không được chỉnh sửa tồn kho trực tiếp. " +
                "Hãy tạo phiếu nhập hoặc xuất thuốc.",
                400);
        }

        // Không ngừng hoạt động thuốc đang được giữ chỗ.

        if (!dto.IsActive &&
            medication.ReservedStock > 0)
        {
            return ApiResponse<MedicationDto>.Fail(
                "Thuốc đang được giữ cho các đơn đã xác nhận. " +
                "Chưa thể ngừng hoạt động.",
                409);
        }

        medication.Name = dto.Name.Trim();

        medication.Unit = dto.Unit.Trim();

        medication.Description =
            dto.Description?.Trim();

        medication.Price = dto.Price;

        medication.IsActive = dto.IsActive;

        medication.LowStockThreshold =
            dto.LowStockThreshold;

        try
        {
            await _repo.SaveChangesAsync(ct);

            await InvalidateMedicationsCacheAsync();

            return ApiResponse<MedicationDto>.Ok(
                Map(medication),
                "Cập nhật thông tin thuốc thành công.");
        }
        catch (DbUpdateConcurrencyException)
        {
            return ApiResponse<MedicationDto>.Fail(
                "Dữ liệu thuốc vừa thay đổi. Vui lòng tải lại.",
                409);
        }
    }

    // =====================================================
    // DOCTOR CREATE PRESCRIPTION
    // =====================================================

    public async Task<ApiResponse<PrescriptionDto>>
        CreatePrescriptionAsync(
            int doctorUserId,
            CreatePrescriptionDto dto,
            CancellationToken ct = default)
    {
        if (dto is null ||

            dto.MedicalRecordId <= 0 ||

            dto.Details is null ||

            dto.Details.Count == 0)
        {
            return ApiResponse<PrescriptionDto>.Fail(
                "Đơn thuốc cần ít nhất một loại thuốc.",
                400);
        }

        if (dto.Notes?.Trim().Length > 1000)
        {
            return ApiResponse<PrescriptionDto>.Fail(
                "Ghi chú đơn thuốc tối đa 1000 ký tự.",
                400);
        }

        if (dto.Details.Any(d =>

            d is null ||

            d.MedicationId <= 0 ||

            d.Quantity <= 0 ||

            string.IsNullOrWhiteSpace(d.Dosage) ||

            d.Dosage.Trim().Length > 300))
        {
            return ApiResponse<PrescriptionDto>.Fail(
                "Chi tiết đơn thuốc không hợp lệ.",
                400);
        }

        var ids = dto.Details
            .Select(d => d.MedicationId)
            .ToArray();

        if (ids.Distinct().Count() != ids.Length)
        {
            return ApiResponse<PrescriptionDto>.Fail(
                "Đơn thuốc không được chứa thuốc trùng nhau.",
                400);
        }

        try
        {
            return await _repo.InTransactionAsync(
                async token =>
                {
                    var record =
                        await _repo.GetMedicalRecordAsync(
                            dto.MedicalRecordId,
                            token);

                    if (record is null)
                    {
                        return ApiResponse<PrescriptionDto>.Fail(
                            "Không tìm thấy hồ sơ khám.",
                            404);
                    }

                    // ==================== CHECK DOCTOR ====================

                    if (!await _repo.IsAssignedDoctorAsync(
                        doctorUserId,
                        record.Id,
                        token))
                    {
                        return ApiResponse<PrescriptionDto>.Fail(
                            "Bạn không phải bác sĩ được phân công.",
                            403);
                    }

                    // ==================== CHECK RECORD ====================

                    if (!IsRecordEditable(record))
                    {
                        return ApiResponse<PrescriptionDto>.Fail(
                            "Hồ sơ đã bị khóa hoặc không còn đang khám.",
                            409);
                    }

                    // ==================== PREVENT DUPLICATE ====================

                    if (await _repo.PrescriptionExistsAsync(
                        record.Id,
                        token))
                    {
                        return ApiResponse<PrescriptionDto>.Fail(
                            "Hồ sơ đã có đơn thuốc. " +
                            "Vui lòng xem lại đơn thuốc đã lưu.",
                            409);
                    }

                    // ==================== LOAD MEDICATIONS ====================

                    var medications =
                        await _repo.GetMedicationsByIdsAsync(
                            ids,
                            token);

                    if (medications.Count != ids.Length ||

                        medications.Any(m => !m.IsActive))
                    {
                        return ApiResponse<PrescriptionDto>.Fail(
                            "Có thuốc không tồn tại hoặc đã ngừng hoạt động.",
                            400);
                    }

                    var medicineMap =
                        medications.ToDictionary(m => m.Id);

                    // ==================== CREATE DRAFT ====================

                    var prescription = new Prescription
                    {
                        MedicalRecordId = record.Id,

                        Status = PrescriptionStatus.Draft,

                        CreatedAt = DateTime.UtcNow,

                        Notes = dto.Notes?.Trim()
                    };

                    foreach (var item in dto.Details)
                    {
                        var medication =
                            medicineMap[item.MedicationId];

                        prescription.Details.Add(
                            new PrescriptionDetail
                            {
                                MedicationId = medication.Id,

                                Quantity = item.Quantity,

                                Dosage = item.Dosage.Trim(),

                                UnitPrice = medication.Price
                            });
                    }

                    // Đơn Draft chưa thực hiện giữ chỗ thuốc.

                    await _repo.AddPrescriptionAsync(
                        prescription,
                        token);

                    await _repo.SaveChangesAsync(token);

                    var saved =
                        await _repo.GetPrescriptionAsync(
                            prescription.Id,
                            token);

                    if (saved is null)
                    {
                        throw new InvalidOperationException(
                            "Không đọc lại được đơn thuốc vừa tạo.");
                    }

                    return ApiResponse<PrescriptionDto>.Ok(
                        Map(saved),
                        "Tạo đơn thuốc bản nháp thành công.");
                },
                ct);
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is SqlException sql &&
                  sql.Number is 2601 or 2627)
        {
            return ApiResponse<PrescriptionDto>.Fail(
                "Hồ sơ đã có đơn thuốc được tạo bởi yêu cầu khác.",
                409);
        }
        catch (SqlException ex)
            when (ex.Number is 1205 or 2601 or 2627)
        {
            return ApiResponse<PrescriptionDto>.Fail(
                "Đơn thuốc đang được xử lý bởi giao dịch khác. " +
                "Vui lòng tải lại.",
                409);
        }
    }

    // =====================================================
    // DOCTOR CONFIRM PRESCRIPTION
    // =====================================================

    public async Task<ApiResponse<PrescriptionDto>>
        ConfirmPrescriptionAsync(
            int doctorUserId,
            int prescriptionId,
            CancellationToken ct = default)
    {
        try
        {
            return await _repo.InTransactionAsync(
                async token =>
                {
                    var p = await _repo.GetPrescriptionAsync(
                        prescriptionId,
                        token);

                    if (p is null)
                    {
                        return ApiResponse<PrescriptionDto>.Fail(
                            "Không tìm thấy đơn thuốc.",
                            404);
                    }

                    if (!await _repo.IsAssignedDoctorAsync(
                        doctorUserId,
                        p.MedicalRecordId,
                        token))
                    {
                        return ApiResponse<PrescriptionDto>.Fail(
                            "Bạn không phải bác sĩ được phân công.",
                            403);
                    }

                    if (!IsRecordEditable(p.MedicalRecord))
                    {
                        return ApiResponse<PrescriptionDto>.Fail(
                            "Hồ sơ khám đã bị khóa. " +
                            "Không thể xác nhận đơn thuốc.",
                            409);
                    }

                    if (p.Status != PrescriptionStatus.Draft)
                    {
                        return ApiResponse<PrescriptionDto>.Fail(
                            "Đơn thuốc không ở trạng thái có thể xác nhận.",
                            409);
                    }

                    if (p.Details.Count == 0)
                    {
                        return ApiResponse<PrescriptionDto>.Fail(
                            "Đơn thuốc chưa có thuốc.",
                            400);
                    }

                    var groups = p.Details
                        .GroupBy(x => x.MedicationId)
                        .OrderBy(x => x.Key)
                        .ToList();

                    // ==================== VALIDATE ALL MEDICATIONS ====================

                    foreach (var group in groups)
                    {
                        var quantity = group.Sum(
                            x => (long)x.Quantity);

                        if (quantity <= 0 ||
                            quantity > int.MaxValue)
                        {
                            return ApiResponse<PrescriptionDto>.Fail(
                                "Số lượng thuốc trong đơn không hợp lệ.",
                                400);
                        }

                        var medication =
                            group.First().Medication;

                        if (!medication.IsActive)
                        {
                            return ApiResponse<PrescriptionDto>.Fail(
                                $"Thuốc {medication.Name} đã ngừng hoạt động.",
                                409);
                        }
                    }

                    // =====================================================
                    // RESERVE USABLE STOCK
                    // =====================================================

                    // Repository đã loại trừ thuốc hết hạn
                    // và thuốc chưa xác minh mã lô.

                    foreach (var group in groups)
                    {
                        var quantity = checked(
                            (int)group.Sum(
                                x => (long)x.Quantity));

                        var medication =
                            group.First().Medication;

                        var reserved =
                            await _repo.TryReserveStockAsync(
                                group.Key,
                                quantity,
                                token);

                        if (!reserved)
                        {
                            // Throw để rollback toàn bộ đơn thuốc.

                            throw new StockReservationConflictException(
                                $"Thuốc {medication.Name} không đủ " +
                                "tồn kho còn hạn và khả dụng để giữ chỗ, " +
                                "hoặc dữ liệu tồn kho chưa được xác minh.");
                        }
                    }

                    // ==================== CONFIRM ====================

                    p.Status = PrescriptionStatus.Confirmed;

                    await _repo.SaveChangesAsync(token);

                    await InvalidateMedicationsCacheAsync();

                    return ApiResponse<PrescriptionDto>.Ok(
                        Map(p),
                        "Xác nhận đơn thuốc và giữ chỗ thành công.");
                },
                ct);
        }
        catch (StockReservationConflictException ex)
        {
            return ApiResponse<PrescriptionDto>.Fail(
                ex.Message,
                409);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ApiResponse<PrescriptionDto>.Fail(
                "Đơn thuốc hoặc tồn kho vừa thay đổi. " +
                "Vui lòng tải lại.",
                409);
        }
        catch (SqlException ex) when (ex.Number == 1205)
        {
            return ApiResponse<PrescriptionDto>.Fail(
                "Có giao dịch khác đang giữ thuốc. " +
                "Vui lòng thử lại.",
                409);
        }
    }

    // =====================================================
    // GET PRESCRIPTION
    // =====================================================

    public async Task<ApiResponse<PrescriptionDto>>
        GetPrescriptionAsync(
            int actorUserId,
            int prescriptionId,
            CancellationToken ct = default)
    {
        var p = await _repo.GetPrescriptionAsync(
            prescriptionId,
            ct);

        if (p is null)
        {
            return ApiResponse<PrescriptionDto>.Fail(
                "Không tìm thấy đơn thuốc.",
                404);
        }

        var isDoctor =
            await _repo.IsAssignedDoctorAsync(
                actorUserId,
                p.MedicalRecordId,
                ct);

        var isPharmacist =
            await _repo.IsActivePharmacistAsync(
                actorUserId,
                ct);

        var isPatient =
            await _repo.IsPatientOwnerAsync(
                actorUserId,
                p.MedicalRecordId,
                ct);

        var visible =

            isDoctor ||

            (
                (isPharmacist || isPatient) &&

                p.Status == PrescriptionStatus.Confirmed &&

                IsRecordCompleted(p.MedicalRecord)
            );

        if (!visible)
        {
            return ApiResponse<PrescriptionDto>.Fail(
                "Không tìm thấy đơn thuốc trong phạm vi truy cập.",
                404);
        }

        return ApiResponse<PrescriptionDto>.Ok(Map(p));
    }

    // =====================================================
    // PATIENT PRESCRIPTIONS
    // =====================================================

    public async Task<ApiResponse<List<PrescriptionDto>>>
        GetMyPrescriptionsAsync(
            int patientUserId,
            CancellationToken ct = default)
    {
        var items =
            await _repo.GetMyPrescriptionsAsync(
                patientUserId,
                ct);

        if (items is null || items.Count == 0)
        {
            return ApiResponse<List<PrescriptionDto>>.Ok(
                [],
                "Chưa có đơn thuốc nào.");
        }

        return ApiResponse<List<PrescriptionDto>>.Ok(
            items
                .Where(p =>
                    p.Status == PrescriptionStatus.Confirmed)
                .Select(Map)
                .ToList());
    }

    // =====================================================
    // PHARMACIST PENDING PRESCRIPTIONS
    // =====================================================

    public async Task<ApiResponse<List<PrescriptionDto>>>
        GetPendingPrescriptionsAsync(
            int pharmacistUserId,
            CancellationToken ct = default)
    {
        if (!await _repo.IsActivePharmacistAsync(
            pharmacistUserId,
            ct))
        {
            return ApiResponse<List<PrescriptionDto>>.Fail(
                "Tài khoản Pharmacist không hợp lệ.",
                403);
        }

        var items =
            await _repo.GetPendingPrescriptionsAsync(ct);

        if (items is null || items.Count == 0)
        {
            return ApiResponse<List<PrescriptionDto>>.Ok(
                [],
                "Chưa có đơn thuốc nào đang chờ cấp.");
        }

        return ApiResponse<List<PrescriptionDto>>.Ok(
            items.Select(Map).ToList());
    }

    // =====================================================
    // MAP AVAILABLE BATCH
    // =====================================================

    private static PreparationBatchOptionDto MapBatchOption(
        MedicationBatch batch,
        DateOnly today,
        DateOnly usableThrough)
    {
        return new PreparationBatchOptionDto
        {
            BatchId = batch.Id,

            BatchNumber = batch.BatchNumber,

            ExpiryDate = batch.ExpiryDate,

            Stock = batch.Stock,

            ReceivedAt = DateTime.SpecifyKind(
                batch.ReceivedAt,
                DateTimeKind.Utc),

            DaysUntilExpiry =
                batch.ExpiryDate.HasValue
                    ? batch.ExpiryDate.Value.DayNumber -
                      today.DayNumber
                    : null,

            ExpiryStatus =
                GetExpiryStatus(batch, today),

            IsUsable =
                IsBatchUsable(batch, usableThrough)
        };
    }

    // =====================================================
    // MAP PREPARATION ASYNC
    // =====================================================

    private async Task<PrescriptionPreparationDto>
        MapPreparationAsync(
            Prescription prescription,
            List<PrescriptionPreparationLine> saved,
            CancellationToken ct)
    {
        var today = Today;

        var savedMap = saved.ToDictionary(
            x => x.PrescriptionDetailId);

        var lines = new List<PreparationLineDto>();

        foreach (var detail in prescription.Details
            .OrderBy(x => x.Id))
        {
            savedMap.TryGetValue(
                detail.Id,
                out var preparation);

            var usableThrough =
                preparation?.UsableThrough is DateOnly date &&
                date >= today

                    ? date

                    : today;

            // ==================== LOAD BATCH OPTIONS ====================

            var batches =
                await _repo.GetBatchesAsync(
                    detail.MedicationId,
                    ct);

            var options = batches

                .Select(b =>
                    MapBatchOption(
                        b,
                        today,
                        usableThrough))

                // Ưu tiên lô đủ điều kiện trước.

                .OrderByDescending(b => b.IsUsable)

                // FEFO: hạn sử dụng gần nhất trước.

                .ThenBy(b => b.ExpiryDate == null)

                .ThenBy(b => b.ExpiryDate)

                .ThenBy(b => b.ReceivedAt)

                .ThenBy(b => b.BatchId)

                .ToList();

            // ==================== SAVED BATCHES ====================

            var selectedBatches =
                preparation?.BatchSelections

                    .OrderBy(b =>
                        b.MedicationBatchId)

                    .Select(b =>
                        new PreparationBatchDto
                        {
                            BatchId =
                                b.MedicationBatchId,

                            BatchNumber =
                                b.MedicationBatch?.BatchNumber,

                            ExpiryDate =
                                b.MedicationBatch?.ExpiryDate,

                            Quantity =
                                b.Quantity
                        })

                    .ToList() ?? [];

            lines.Add(
                new PreparationLineDto
                {
                    PrescriptionDetailId =
                        detail.Id,

                    MedicationId =
                        detail.MedicationId,

                    RequiredQuantity =
                        detail.Quantity,

                    PickedQuantity =
                        preparation?.PickedQuantity ?? 0,

                    IsVerified =
                        preparation?.IsVerified ?? false,

                    PharmacistUserId =
                        preparation?.PharmacistUserId,

                    UpdatedAt =
                        preparation is null

                            ? null

                            : DateTime.SpecifyKind(
                                preparation.UpdatedAt,
                                DateTimeKind.Utc),

                    UsableThrough =
                        preparation?.UsableThrough,

                    Batches =
                        selectedBatches,

                    AvailableBatches =
                        options
                });
        }

        // ==================== PREPARATION VERSION ====================

        var versions = saved
            .Select(x => x.PreparationVersion)
            .Distinct()
            .ToList();

        Guid? preparationVersion =
            saved.Count == prescription.Details.Count &&

            saved.Count > 0 &&

            versions.Count == 1 &&

            versions[0].HasValue &&

            versions[0].Value != Guid.Empty

                ? versions[0]

                : null;

        var isReady =

            preparationVersion.HasValue &&

            await _repo.IsPreparationReadyAsync(
                prescription.Id,
                ct);

        return new PrescriptionPreparationDto
        {
            PrescriptionId =
                prescription.Id,

            PreparationVersion =
                preparationVersion,

            IsReady =
                isReady,

            Lines =
                lines
        };
    }

    // =====================================================
    // GET PREPARATION
    // =====================================================

    public async Task<ApiResponse<PrescriptionPreparationDto>>
        GetPreparationAsync(
            int pharmacistUserId,
            int prescriptionId,
            CancellationToken ct = default)
    {
        if (!await _repo.IsActivePharmacistAsync(
            pharmacistUserId,
            ct))
        {
            return ApiResponse<PrescriptionPreparationDto>.Fail(
                "Tài khoản dược sĩ không hợp lệ.",
                403);
        }

        var prescription =
            await _repo.GetPrescriptionAsync(
                prescriptionId,
                ct);

        if (prescription is null)
        {
            return ApiResponse<PrescriptionPreparationDto>.Fail(
                "Không tìm thấy đơn thuốc.",
                404);
        }

        if (prescription.Status !=
                PrescriptionStatus.Confirmed ||

            !IsRecordCompleted(prescription.MedicalRecord))
        {
            return ApiResponse<PrescriptionPreparationDto>.Fail(
                "Đơn thuốc chưa đủ điều kiện soạn thuốc.",
                409);
        }

        var saved =
            await _repo.GetPreparationLinesAsync(
                prescriptionId,
                ct);

        var result = await MapPreparationAsync(
            prescription,
            saved,
            ct);

        return ApiResponse<PrescriptionPreparationDto>.Ok(
            result,
            "Lấy phiếu soạn thuốc thành công.");
    }

    // =====================================================
    // SAVE PREPARATION
    // =====================================================

    public async Task<ApiResponse<PrescriptionPreparationDto>>
        SavePreparationAsync(
            int pharmacistUserId,
            int prescriptionId,
            SavePrescriptionPreparationDto dto,
            CancellationToken ct = default)
    {
        if (dto is null ||

            dto.Lines is null ||

            dto.Lines.Count == 0 ||

            dto.Lines.Any(x => x is null))
        {
            return ApiResponse<PrescriptionPreparationDto>.Fail(
                "Phiếu soạn thuốc không hợp lệ.",
                400);
        }

        try
        {
            return await _repo.InTransactionAsync(
                async token =>
                {
                    // ==================== CHECK PHARMACIST ====================

                    if (!await _repo.IsActivePharmacistAsync(
                        pharmacistUserId,
                        token))
                    {
                        return ApiResponse<PrescriptionPreparationDto>.Fail(
                            "Tài khoản dược sĩ không hợp lệ.",
                            403);
                    }

                    // ==================== LOAD PRESCRIPTION ====================

                    var prescription =
                        await _repo.GetPrescriptionAsync(
                            prescriptionId,
                            token);

                    if (prescription is null)
                    {
                        return ApiResponse<PrescriptionPreparationDto>.Fail(
                            "Không tìm thấy đơn thuốc.",
                            404);
                    }

                    if (prescription.Status !=
                            PrescriptionStatus.Confirmed ||

                        !IsRecordCompleted(
                            prescription.MedicalRecord))
                    {
                        return ApiResponse<PrescriptionPreparationDto>.Fail(
                            "Đơn thuốc chưa đủ điều kiện soạn.",
                            409);
                    }

                    if (await _repo.HasDispensationsAsync(
                        prescriptionId,
                        token))
                    {
                        return ApiResponse<PrescriptionPreparationDto>.Fail(
                            "Đơn thuốc đã cấp phát. " +
                            "Không thể chỉnh phiếu soạn.",
                            409);
                    }

                    var details = prescription.Details
                        .ToDictionary(x => x.Id);

                    if (details.Count == 0 ||

                        dto.Lines.Count != details.Count)
                    {
                        return ApiResponse<PrescriptionPreparationDto>.Fail(
                            "Phiếu soạn không khớp số dòng đơn thuốc.",
                            400);
                    }

                    var requestedIds = dto.Lines
                        .Select(x => x.PrescriptionDetailId)
                        .ToList();

                    if (requestedIds.Distinct().Count() !=
                        requestedIds.Count)
                    {
                        return ApiResponse<PrescriptionPreparationDto>.Fail(
                            "Phiếu soạn có PrescriptionDetailId trùng nhau.",
                            400);
                    }

                    if (requestedIds.Any(id =>
                        !details.ContainsKey(id)))
                    {
                        return ApiResponse<PrescriptionPreparationDto>.Fail(
                            "Có dòng thuốc không thuộc đơn đang chọn.",
                            400);
                    }

                    var today = Today;
                    var fefoAllocations =
                        new Dictionary<int, List<SavePreparationBatchDto>>();

                    // =====================================================
                    // VALIDATE ALL PREPARATION LINES
                    // =====================================================

                    foreach (var item in dto.Lines)
                    {
                        var detail =
                            details[item.PrescriptionDetailId];

                        var medication = detail.Medication;

                        // ==================== CHECK QUANTITY ====================

                        if (detail.Quantity <= 0 ||

                            item.PickedQuantity < 0 ||

                            item.PickedQuantity >
                                detail.Quantity)
                        {
                            return ApiResponse<PrescriptionPreparationDto>.Fail(
                                $"Số lượng soạn của thuốc " +
                                $"{medication.Name} không hợp lệ.",
                                400);
                        }

                        if (item.IsVerified &&

                            item.PickedQuantity !=
                                detail.Quantity)
                        {
                            return ApiResponse<PrescriptionPreparationDto>.Fail(
                                $"Thuốc {medication.Name} " +
                                "chưa được soạn đủ để xác nhận.",
                                400);
                        }

                        // ==================== CHECK BATCH INPUT ====================

                        if (item.Batches is null ||

                            item.Batches.Any(b =>

                                b is null ||

                                b.BatchId <= 0 ||

                                b.Quantity <= 0))
                        {
                            return ApiResponse<PrescriptionPreparationDto>.Fail(
                                $"Danh sách lô của thuốc " +
                                $"{medication.Name} không hợp lệ.",
                                400);
                        }

                        var batchIds = item.Batches
                            .Select(b => b.BatchId)
                            .ToList();

                        if (batchIds.Distinct().Count() !=
                            batchIds.Count)
                        {
                            return ApiResponse<PrescriptionPreparationDto>.Fail(
                                $"Thuốc {medication.Name} " +
                                "có lô được chọn trùng nhau.",
                                400);
                        }

                        var selectedQuantity =
                            item.Batches.Sum(
                                b => (long)b.Quantity);

                        if (selectedQuantity !=
                            item.PickedQuantity)
                        {
                            return ApiResponse<PrescriptionPreparationDto>.Fail(
                                $"Tổng số lượng các lô của thuốc " +
                                $"{medication.Name} không khớp số lượng soạn.",
                                400);
                        }

                        // ==================== CHECK USABLE THROUGH ====================

                        if (item.UsableThrough.HasValue &&

                            item.UsableThrough.Value < today)
                        {
                            return ApiResponse<PrescriptionPreparationDto>.Fail(
                                $"Ngày yêu cầu còn hạn của thuốc " +
                                $"{medication.Name} không hợp lệ.",
                                400);
                        }

                        // Cho phép lưu phiếu soạn chưa hoàn thành.

                        if (item.PickedQuantity == 0)
                        {
                            fefoAllocations[item.PrescriptionDetailId] = [];
                            continue;
                        }

                        if (!item.UsableThrough.HasValue)
                        {
                            return ApiResponse<PrescriptionPreparationDto>.Fail(
                                $"Cần xác định ngày cuối cùng thuốc " +
                                $"{medication.Name} phải còn hạn.",
                                400);
                        }

                        if (!medication.IsActive ||

                            medication.ReservedStock <
                                detail.Quantity)
                        {
                            return ApiResponse<PrescriptionPreparationDto>.Fail(
                                $"Thuốc {medication.Name} không còn " +
                                "đủ điều kiện giữ chỗ.",
                                409);
                        }

                        // ==================== LOAD ACTUAL STOCK ====================

                        var batches =
                            await _repo.GetBatchesAsync(
                                detail.MedicationId,
                                token);

                        if (batches.Sum(b => (long)b.Stock) !=
                            medication.Stock)
                        {
                            return ApiResponse<PrescriptionPreparationDto>.Fail(
                                $"Tồn kho thuốc {medication.Name} " +
                                "không khớp với dữ liệu lô.",
                                409);
                        }

                        // Backend tự chọn lô thực tế theo FEFO;
                        // BatchId từ client chỉ biểu thị số lượng soạn.
                        var remainingQuantity = item.PickedQuantity;
                        var selectedBatches =
                            new List<SavePreparationBatchDto>();

                        foreach (var batch in batches
                            .Where(batch =>
                                IsBatchUsable(
                                    batch,
                                    item.UsableThrough.Value))
                            .OrderBy(batch => batch.ExpiryDate)
                            .ThenBy(batch => batch.ReceivedAt)
                            .ThenBy(batch => batch.Id))
                        {
                            var quantity = Math.Min(
                                remainingQuantity,
                                batch.Stock);

                            if (quantity <= 0)
                                continue;

                            selectedBatches.Add(
                                new SavePreparationBatchDto
                                {
                                    BatchId = batch.Id,
                                    Quantity = quantity
                                });

                            remainingQuantity -= quantity;

                            if (remainingQuantity == 0)
                                break;
                        }

                        if (remainingQuantity > 0)
                        {
                            return ApiResponse<PrescriptionPreparationDto>.Fail(
                                $"Không đủ tồn kho hợp lệ theo FEFO " +
                                $"cho thuốc {medication.Name}.",
                                409);
                        }

                        fefoAllocations[item.PrescriptionDetailId] =
                            selectedBatches;
                    }

                    // =====================================================
                    // CREATE PREPARATION VERSION
                    // =====================================================

                    // Tất cả dòng của một lần lưu
                    // sử dụng chung một phiên bản.

                    var version = Guid.NewGuid();

                    var now = DateTime.UtcNow;

                    var lines = dto.Lines

                        .Select(item =>
                            new PrescriptionPreparationLine
                            {
                                PrescriptionDetailId =
                                    item.PrescriptionDetailId,

                                PharmacistUserId =
                                    pharmacistUserId,

                                PickedQuantity =
                                    item.PickedQuantity,

                                IsVerified =
                                    item.IsVerified,

                                UpdatedAt =
                                    now,

                                UsableThrough =
                                    item.UsableThrough,

                                PreparationVersion =
                                    version,

                                BatchSelections =
                                    fefoAllocations[
                                        item.PrescriptionDetailId]

                                    .Select(batch =>
                                        new PrescriptionPreparationBatch
                                        {
                                            MedicationBatchId =
                                                batch.BatchId,

                                            Quantity =
                                                batch.Quantity
                                        })

                                    .ToList()
                            })

                        .ToList();

                    // ==================== SAVE PREPARATION ====================

                    await _repo.SavePreparationLinesAsync(
                        lines,
                        token);

                    await _repo.SaveChangesAsync(token);

                    var saved =
                        await _repo.GetPreparationLinesAsync(
                            prescriptionId,
                            token);

                    var result =
                        await MapPreparationAsync(
                            prescription,
                            saved,
                            token);

                    return ApiResponse<PrescriptionPreparationDto>.Ok(
                        result,
                        result.IsReady

                            ? "Phiếu soạn thuốc đã đủ điều kiện cấp phát."

                            : "Lưu phiếu soạn thuốc thành công.");
                },
                ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ApiResponse<PrescriptionPreparationDto>.Fail(
                "Phiếu soạn vừa được cập nhật. Vui lòng tải lại.",
                409);
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is SqlException sql &&
                  sql.Number is 2601 or 2627)
        {
            return ApiResponse<PrescriptionPreparationDto>.Fail(
                "Phiếu soạn đã được cập nhật bởi yêu cầu khác.",
                409);
        }
        catch (SqlException ex) when (ex.Number == 1205)
        {
            return ApiResponse<PrescriptionPreparationDto>.Fail(
                "Kho thuốc đang được xử lý bởi giao dịch khác. " +
                "Vui lòng tải lại.",
                409);
        }
    }

    // =====================================================
    // DISPENSE PRESCRIPTION
    // =====================================================

    public async Task<ApiResponse<List<DispensationDto>>>
        DispensePrescriptionAsync(
            int pharmacistUserId,
            int prescriptionId,
            DispensePrescriptionDto dto,
            CancellationToken ct = default)
    {
        // ==================== VALIDATE INPUT ====================

        if (dto is null ||

            !dto.PreparationVersion.HasValue ||

            dto.PreparationVersion.Value == Guid.Empty ||

            !dto.ConfirmVerifiedBatches)
        {
            return ApiResponse<List<DispensationDto>>.Fail(
                "Cần xác nhận đã đối chiếu các lô thuốc " +
                "trên phiên bản phiếu soạn hiện tại.",
                400);
        }

        if (dto.Notes?.Trim().Length > 500)
        {
            return ApiResponse<List<DispensationDto>>.Fail(
                "Ghi chú không được vượt quá 500 ký tự.",
                400);
        }

        try
        {
            return await _repo.InTransactionAsync(
                async token =>
                {
                    // ==================== CHECK PHARMACIST ====================

                    if (!await _repo.IsActivePharmacistAsync(
                        pharmacistUserId,
                        token))
                    {
                        return ApiResponse<List<DispensationDto>>.Fail(
                            "Tài khoản dược sĩ không hợp lệ.",
                            403);
                    }

                    // ==================== LOAD PRESCRIPTION ====================

                    var p = await _repo.GetPrescriptionAsync(
                        prescriptionId,
                        token);

                    if (p is null)
                    {
                        return ApiResponse<List<DispensationDto>>.Fail(
                            "Không tìm thấy đơn thuốc.",
                            404);
                    }

                    if (p.Status !=
                        PrescriptionStatus.Confirmed)
                    {
                        return ApiResponse<List<DispensationDto>>.Fail(
                            "Đơn thuốc chưa được bác sĩ xác nhận.",
                            409);
                    }

                    if (!IsRecordCompleted(p.MedicalRecord))
                    {
                        return ApiResponse<List<DispensationDto>>.Fail(
                            "Hồ sơ khám chưa hoàn tất.",
                            409);
                    }

                    if (p.Details.Count == 0)
                    {
                        return ApiResponse<List<DispensationDto>>.Fail(
                            "Đơn thuốc không có chi tiết.",
                            409);
                    }

                    if (p.Details
                            .Select(d => d.MedicationId)
                            .Distinct()
                            .Count() != p.Details.Count)
                    {
                        return ApiResponse<List<DispensationDto>>.Fail(
                            "Đơn thuốc có dữ liệu thuốc trùng nhau.",
                            409);
                    }

                    // ==================== PREVENT DUPLICATE ====================

                    if (await _repo.HasDispensationsAsync(
                        p.Id,
                        token))
                    {
                        return ApiResponse<List<DispensationDto>>.Fail(
                            "Đơn thuốc đã được cấp phát.",
                            409);
                    }

                    // ==================== LOAD PREPARATION ====================

                    var prepared =
                        await _repo.GetPreparationLinesAsync(
                            p.Id,
                            token);

                    if (prepared.Count != p.Details.Count ||

                        prepared.Any(line =>
                            line.PreparationVersion !=
                                dto.PreparationVersion))
                    {
                        return ApiResponse<List<DispensationDto>>.Fail(
                            "Phiếu soạn thuốc đã thay đổi. " +
                            "Vui lòng tải lại và đối chiếu các lô.",
                            409);
                    }

                    // =====================================================
                    // RECHECK EXPIRY AND STOCK
                    // =====================================================

                    if (!await _repo.IsPreparationReadyAsync(
                        p.Id,
                        token))
                    {
                        return ApiResponse<List<DispensationDto>>.Fail(
                            "Phiếu soạn chưa hoàn tất hoặc " +
                            "có lô thuốc không còn đủ điều kiện. " +
                            "Vui lòng kiểm tra lại tồn kho và hạn sử dụng.",
                            409);
                    }

                    var preparationMap =
                        prepared.ToDictionary(
                            x => x.PrescriptionDetailId);

                    var now = DateTime.UtcNow;

                    // =====================================================
                    // CREATE AUTOMATIC STOCK DOCUMENT
                    // =====================================================

                    var stockDocument =
                        new MedicationStockDocument
                        {
                            Type =
                                MedicationStockDocumentType.Export,

                            Source =
                                MedicationStockSource.Dispensation,

                            RequestId =
                                Guid.NewGuid(),

                            CreatedByUserId =
                                pharmacistUserId,

                            PrescriptionId =
                                p.Id,

                            PostedAt =
                                now,

                            Notes =
                                $"Cấp phát đơn thuốc #{p.Id}"
                        };

                    var dispensations = new List<MedicationDispensation>();

                    // =====================================================
                    // DISPENSE EXACT VERIFIED BATCHES
                    // =====================================================

                    // Cập nhật theo thứ tự MedicationId
                    // để giảm nguy cơ deadlock.

                    foreach (var detail in p.Details
                        .OrderBy(d => d.MedicationId))
                    {
                        var preparation =
                            preparationMap[detail.Id];

                        if (detail.Quantity <= 0 ||

                            !preparation.UsableThrough.HasValue ||

                            preparation.UsableThrough.Value < Today ||

                            preparation.BatchSelections.Count == 0)
                        {
                            throw new StockReservationConflictException(
                                "Thông tin phiếu soạn thuốc không hợp lệ.");
                        }

                        var selections = preparation.BatchSelections

                            .Select(batch =>
                                new StockBatchSelection(
                                    batch.MedicationBatchId,
                                    batch.Quantity))

                            .ToList();

                        var documentLine =
                            new MedicationStockDocumentLine
                            {
                                MedicationId =
                                    detail.MedicationId,

                                Quantity =
                                    detail.Quantity,

                                UnitCost =
                                    null
                            };

                        // Helper kiểm tra lại chính xác các lô
                        // trước khi trừ tồn kho.
                        //
                        // Giảm đồng thời:
                        // - Medication.Stock
                        // - Medication.ReservedStock
                        // - MedicationBatch.Stock

                        var updated =
                            await _repo.TryDispenseReservedBatchesAsync(

                                documentLine,

                                selections,

                                preparation.UsableThrough.Value,

                                token);

                        if (!updated)
                        {
                            // Throw để rollback toàn bộ đơn.

                            throw new StockReservationConflictException(
                                $"Không thể cấp phát thuốc " +
                                $"{detail.Medication.Name}. " +
                                "Lô thuốc đã thay đổi, hết hạn " +
                                "hoặc không còn đủ số lượng.");
                        }

                        // Repository đã gắn BatchAllocations
                        // vào dòng phiếu xuất kho.

                        stockDocument.Lines.Add(
                            documentLine);

                        dispensations.Add(
                            new MedicationDispensation
                            {
                                PrescriptionDetailId =
                                    detail.Id,

                                PharmacistUserId =
                                    pharmacistUserId,

                                QuantityDispensed =
                                    detail.Quantity,

                                DispensedAt =
                                    now,

                                Notes =
                                    dto.Notes?.Trim()
                            });
                    }

                    // =====================================================
                    // SAVE DISPENSATIONS AND STOCK DOCUMENT
                    // =====================================================

                    await _repo.AddDispensationsAsync(
                        dispensations,
                        token);

                    await _repo.AddStockDocumentAsync(
                        stockDocument,
                        token);

                    await _repo.SaveChangesAsync(token);

                    await InvalidateMedicationsCacheAsync();

                    // =====================================================
                    // MAP RESULT
                    // =====================================================

                    var detailMap = p.Details
                        .ToDictionary(x => x.Id);

                    var result = dispensations

                        .Select(d =>
                        {
                            var preparation =
                                preparationMap[
                                    d.PrescriptionDetailId];

                            return new DispensationDto
                            {
                                Id =
                                    d.Id,

                                PrescriptionDetailId =
                                    d.PrescriptionDetailId,

                                MedicationId =
                                    detailMap[
                                        d.PrescriptionDetailId]
                                        .MedicationId,

                                PharmacistUserId =
                                    d.PharmacistUserId,

                                QuantityDispensed =
                                    d.QuantityDispensed,

                                DispensedAt =
                                    d.DispensedAt,

                                Batches = preparation.BatchSelections

                                    .Select(batch =>
                                        new DispensationBatchDto
                                        {
                                            BatchId =
                                                batch.MedicationBatchId,

                                            BatchNumber =
                                                batch.MedicationBatch
                                                    ?.BatchNumber,

                                            ExpiryDate =
                                                batch.MedicationBatch
                                                    ?.ExpiryDate,

                                            Quantity =
                                                batch.Quantity
                                        })

                                    .ToList()
                            };
                        })

                        .ToList();

                    return ApiResponse<List<DispensationDto>>.Ok(
                        result,
                        "Cấp phát thuốc theo lô thành công.");
                },
                ct);
        }
        catch (StockReservationConflictException ex)
        {
            return ApiResponse<List<DispensationDto>>.Fail(
                ex.Message,
                409);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ApiResponse<List<DispensationDto>>.Fail(
                "Tồn kho hoặc lô thuốc vừa thay đổi. " +
                "Vui lòng tải lại.",
                409);
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is SqlException sql &&
                  sql.Number is 2601 or 2627)
        {
            return ApiResponse<List<DispensationDto>>.Fail(
                "Đơn thuốc đã được cấp phát bởi một yêu cầu khác.",
                409);
        }
        catch (SqlException ex)
            when (ex.Number is 1205 or 2601 or 2627)
        {
            return ApiResponse<List<DispensationDto>>.Fail(
                "Đơn thuốc hoặc tồn kho vừa được cập nhật. " +
                "Vui lòng tải lại.",
                409);
        }
    }

    // =====================================================
    // DOCTOR CANCEL PRESCRIPTION
    // =====================================================

    public async Task<ApiResponse<PrescriptionDto>>
        CancelPrescriptionAsync(
            int doctorUserId,
            int prescriptionId,
            CancellationToken ct = default)
    {
        try
        {
            return await _repo.InTransactionAsync(
                async token =>
                {
                    var p = await _repo.GetPrescriptionAsync(
                        prescriptionId,
                        token);

                    if (p is null)
                    {
                        return ApiResponse<PrescriptionDto>.Fail(
                            "Không tìm thấy đơn thuốc.",
                            404);
                    }

                    if (!await _repo.IsAssignedDoctorAsync(
                        doctorUserId,
                        p.MedicalRecordId,
                        token))
                    {
                        return ApiResponse<PrescriptionDto>.Fail(
                            "Bạn không phải bác sĩ được phân công.",
                            403);
                    }

                    // ==================== LOCK COMPLETED RECORD ====================

                    if (!IsRecordEditable(p.MedicalRecord))
                    {
                        return ApiResponse<PrescriptionDto>.Fail(
                            "Hồ sơ khám đã hoàn thành hoặc đã bị khóa. " +
                            "Không thể hủy đơn thuốc.",
                            409);
                    }

                    if (p.Status == PrescriptionStatus.Cancelled)
                    {
                        return ApiResponse<PrescriptionDto>.Fail(
                            "Đơn thuốc đã được hủy trước đó.",
                            409);
                    }

                    if (p.Status != PrescriptionStatus.Draft &&

                        p.Status != PrescriptionStatus.Confirmed)
                    {
                        return ApiResponse<PrescriptionDto>.Fail(
                            "Đơn thuốc không ở trạng thái có thể hủy.",
                            409);
                    }

                    if (await _repo.HasDispensationsAsync(
                        p.Id,
                        token))
                    {
                        return ApiResponse<PrescriptionDto>.Fail(
                            "Đơn thuốc đã được cấp phát, không thể hủy.",
                            409);
                    }

                    // =====================================================
                    // RELEASE RESERVED STOCK
                    // =====================================================

                    // Chỉ giải phóng thuốc đã giữ chỗ.
                    // Không tăng hoặc giảm tồn của các lô.

                    if (p.Status ==
                        PrescriptionStatus.Confirmed)
                    {
                        var groups = p.Details

                            .GroupBy(d => d.MedicationId)

                            .OrderBy(g => g.Key)

                            .ToList();

                        foreach (var group in groups)
                        {
                            var quantity =
                                group.Sum(
                                    d => (long)d.Quantity);

                            if (quantity <= 0 ||

                                quantity > int.MaxValue)
                            {
                                throw new StockReservationConflictException(
                                    "Số lượng thuốc cần giải phóng không hợp lệ.");
                            }

                            var released =
                                await _repo.TryReleaseReservedStockAsync(

                                    group.Key,

                                    (int)quantity,

                                    token);

                            if (!released)
                            {
                                throw new StockReservationConflictException(
                                    "Không thể giải phóng thuốc đã giữ. " +
                                    "Vui lòng kiểm tra dữ liệu tồn kho.");
                            }
                        }
                    }

                    p.Status = PrescriptionStatus.Cancelled;

                    await _repo.SaveChangesAsync(token);

                    await InvalidateMedicationsCacheAsync();

                    return ApiResponse<PrescriptionDto>.Ok(
                        Map(p),
                        "Hủy đơn thuốc và giải phóng giữ chỗ thành công.");
                },
                ct);
        }
        catch (StockReservationConflictException ex)
        {
            return ApiResponse<PrescriptionDto>.Fail(
                ex.Message,
                409);
        }
        catch (DbUpdateConcurrencyException)
        {
            return ApiResponse<PrescriptionDto>.Fail(
                "Đơn thuốc vừa được cập nhật. " +
                "Vui lòng tải lại.",
                409);
        }
        catch (SqlException ex) when (ex.Number == 1205)
        {
            return ApiResponse<PrescriptionDto>.Fail(
                "Đơn thuốc đang được xử lý bởi giao dịch khác.",
                409);
        }
    }

    // =====================================================
    // CUSTOM EXCEPTION
    // =====================================================

    private sealed class StockReservationConflictException
        : Exception
    {
        public StockReservationConflictException(
            string message)
            : base(message)
        {
        }
    }
}