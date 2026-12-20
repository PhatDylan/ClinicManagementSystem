using System.Data;
using Hospital.Domain.Entities;
using Hospital.Domain.Enums;
using Hospital.Domain.Interfaces;
using Hospital.Domain.StockBatches;
using Hospital.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Hospital.Infrastructure.Repositories;

public sealed class PharmacyRepository(
    HospitalDbContext db)
    : RepositoryBase<Medication, int>(db),
      IPharmacyRepository
{
    // =====================================================
    // PRESCRIPTION QUERY
    // =====================================================

    private IQueryable<Prescription> PrescriptionQuery()
    {
        return db.Prescriptions
            .Include(p => p.Details)
                .ThenInclude(d => d.Medication)
            .Include(p => p.MedicalRecord)
                .ThenInclude(m => m.Appointment)
            .AsSplitQuery();
    }

    // =====================================================
    // MEDICATION
    // =====================================================

    public Task<List<Medication>> GetMedicationsAsync(
        CancellationToken ct = default)
    {
        return db.Medications
            .AsNoTracking()
            .OrderBy(m => m.Name)
            .ToListAsync(ct);
    }

    public Task<Medication?> GetMedicationByIdAsync(
        int id,
        CancellationToken ct = default)
    {
        return db.Medications
            .FirstOrDefaultAsync(m => m.Id == id, ct);
    }

    public Task<List<Medication>> GetMedicationsByIdsAsync(
        IEnumerable<int> ids,
        CancellationToken ct = default)
    {
        var keys = ids.Distinct().ToArray();

        return db.Medications
            .Where(m => keys.Contains(m.Id))
            .ToListAsync(ct);
    }

    public async Task AddMedicationAsync(
        Medication medication,
        CancellationToken ct = default)
    {
        await db.Medications.AddAsync(medication, ct);
    }

    // =====================================================
    // MEDICATION BATCH
    // =====================================================

    public Task<List<MedicationBatch>> GetBatchesAsync(
        int medicationId,
        CancellationToken ct = default)
    {
        return MedicationBatchStockHelper.GetBatchesAsync(
            db,
            medicationId,
            ct);
    }

    // =====================================================
    // MEDICAL RECORD
    // =====================================================

    public Task<MedicalRecord?> GetMedicalRecordAsync(
        int id,
        CancellationToken ct = default)
    {
        return db.MedicalRecords
            .Include(m => m.Appointment)
            .FirstOrDefaultAsync(m => m.Id == id, ct);
    }

    // =====================================================
    // PRESCRIPTION
    // =====================================================

    public Task<Prescription?> GetPrescriptionAsync(
        int id,
        CancellationToken ct = default)
    {
        return PrescriptionQuery()
            .FirstOrDefaultAsync(p => p.Id == id, ct);
    }

    public Task<bool> PrescriptionExistsAsync(
        int medicalRecordId,
        CancellationToken ct = default)
    {
        return db.Prescriptions
            .AsNoTracking()
            .AnyAsync(
                p => p.MedicalRecordId == medicalRecordId,
                ct);
    }

    public async Task AddPrescriptionAsync(
        Prescription prescription,
        CancellationToken ct = default)
    {
        await db.Prescriptions.AddAsync(prescription, ct);
    }

    // =====================================================
    // PATIENT PRESCRIPTIONS
    // =====================================================

    public Task<List<Prescription>> GetMyPrescriptionsAsync(
        int patientUserId,
        CancellationToken ct = default)
    {
        return PrescriptionQuery()
            .AsNoTracking()
            .Where(p =>
                p.Status == PrescriptionStatus.Confirmed &&

                p.MedicalRecord.Status ==
                    MedicalRecordStatus.Completed &&

                p.MedicalRecord.Appointment.Status ==
                    AppointmentStatus.Completed &&

                p.MedicalRecord.Appointment.Patient.UserId ==
                    patientUserId &&

                p.MedicalRecord.Appointment.Patient.User != null &&

                p.MedicalRecord.Appointment.Patient.User.IsActive &&

                p.MedicalRecord.Appointment.Patient.User.UserRoles.Any(
                    ur => ur.Role.RoleName == "Patient"))

            .OrderByDescending(p => p.CreatedAt)
            .ThenByDescending(p => p.Id)
            .ToListAsync(ct);
    }

    // =====================================================
    // PHARMACIST PENDING PRESCRIPTIONS
    // =====================================================

    public Task<List<Prescription>>
        GetPendingPrescriptionsAsync(
            CancellationToken ct = default)
    {
        return PrescriptionQuery()
            .AsNoTracking()
            .Where(p =>

                p.Status == PrescriptionStatus.Confirmed &&

                p.MedicalRecord.Status ==
                    MedicalRecordStatus.Completed &&

                p.MedicalRecord.Appointment.Status ==
                    AppointmentStatus.Completed &&

                p.Details.Any() &&

                !p.Details.Any(d =>
                    d.Dispensations.Any()))

            .OrderBy(p => p.CreatedAt)
            .ThenBy(p => p.Id)
            .ToListAsync(ct);
    }

    // =====================================================
    // DOCTOR AUTHORIZATION
    // =====================================================

    public Task<bool> IsAssignedDoctorAsync(
        int actorUserId,
        int medicalRecordId,
        CancellationToken ct = default)
    {
        return db.MedicalRecords
            .AsNoTracking()
            .AnyAsync(m =>

                m.Id == medicalRecordId &&

                m.Appointment.Doctor.UserId ==
                    actorUserId &&

                m.Appointment.Doctor.IsActive &&

                m.Appointment.Doctor.User != null &&

                m.Appointment.Doctor.User.IsActive &&

                m.Appointment.Doctor.User.UserRoles.Any(
                    ur => ur.Role.RoleName == "Doctor"),

                ct);
    }

    // =====================================================
    // PHARMACIST AUTHORIZATION
    // =====================================================

    public Task<bool> IsActivePharmacistAsync(
        int userId,
        CancellationToken ct = default)
    {
        return db.Users
            .AsNoTracking()
            .AnyAsync(u =>

                u.Id == userId &&
                u.IsActive &&

                u.StaffProfile != null &&
                u.StaffProfile.IsActive &&

                u.UserRoles.Any(
                    ur => ur.Role.RoleName == "Pharmacist"),

                ct);
    }

    // =====================================================
    // PATIENT AUTHORIZATION
    // =====================================================

    public Task<bool> IsPatientOwnerAsync(
        int userId,
        int medicalRecordId,
        CancellationToken ct = default)
    {
        return db.MedicalRecords
            .AsNoTracking()
            .AnyAsync(m =>

                m.Id == medicalRecordId &&

                m.Appointment.Patient.UserId == userId &&

                m.Appointment.Patient.User != null &&

                m.Appointment.Patient.User.IsActive &&

                m.Appointment.Patient.User.UserRoles.Any(
                    ur => ur.Role.RoleName == "Patient"),

                ct);
    }

    // =====================================================
    // DISPENSATIONS
    // =====================================================

    public Task<bool> HasDispensationsAsync(
        int prescriptionId,
        CancellationToken ct = default)
    {
        return db.MedicationDispensations
            .AsNoTracking()
            .AnyAsync(d =>
                d.PrescriptionDetail.PrescriptionId ==
                    prescriptionId,
                ct);
    }

    public async Task AddDispensationsAsync(
        IEnumerable<MedicationDispensation> items,
        CancellationToken ct = default)
    {
        await db.MedicationDispensations
            .AddRangeAsync(items, ct);
    }

    // =====================================================
    // GET PREPARATION LINES AND SELECTED BATCHES
    // =====================================================

    public Task<List<PrescriptionPreparationLine>>
        GetPreparationLinesAsync(
            int prescriptionId,
            CancellationToken ct = default)
    {
        return db.PrescriptionPreparationLines

            .AsNoTracking()

            .Include(x => x.BatchSelections)
                .ThenInclude(x => x.MedicationBatch)

            .Where(x =>
                x.PrescriptionDetail.PrescriptionId ==
                    prescriptionId)

            .OrderBy(x => x.PrescriptionDetailId)

            .AsSplitQuery()

            .ToListAsync(ct);
    }

    // =====================================================
    // SAVE PREPARATION LINES
    // =====================================================

    public async Task SavePreparationLinesAsync(
        IEnumerable<PrescriptionPreparationLine> lines,
        CancellationToken ct = default)
    {
        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "Lưu phiếu soạn thuốc phải thực hiện trong transaction.");
        }

        var incoming = lines.ToList();

        if (incoming.Count == 0)
        {
            return;
        }

        var detailIds = incoming
            .Select(x => x.PrescriptionDetailId)
            .Distinct()
            .ToArray();

        var existing = await db.PrescriptionPreparationLines

            .Include(x => x.BatchSelections)

            .Where(x =>
                detailIds.Contains(x.PrescriptionDetailId))

            .ToDictionaryAsync(
                x => x.PrescriptionDetailId,
                ct);

        foreach (var item in incoming)
        {
            // ==================== UPDATE EXISTING ====================

            if (existing.TryGetValue(
                item.PrescriptionDetailId,
                out var saved))
            {
                saved.PickedQuantity =
                    item.PickedQuantity;

                saved.IsVerified =
                    item.IsVerified;

                saved.PharmacistUserId =
                    item.PharmacistUserId;

                saved.UpdatedAt =
                    item.UpdatedAt;

                saved.UsableThrough =
                    item.UsableThrough;

                saved.PreparationVersion =
                    item.PreparationVersion;

                UpdateBatchSelections(
                    saved,
                    item.BatchSelections);
            }

            // ==================== CREATE NEW ====================

            else
            {
                var created = new PrescriptionPreparationLine
                {
                    PrescriptionDetailId =
                        item.PrescriptionDetailId,

                    PharmacistUserId =
                        item.PharmacistUserId,

                    PickedQuantity =
                        item.PickedQuantity,

                    IsVerified =
                        item.IsVerified,

                    UpdatedAt =
                        item.UpdatedAt,

                    UsableThrough =
                        item.UsableThrough,

                    PreparationVersion =
                        item.PreparationVersion,

                    BatchSelections = item.BatchSelections
                        .Select(b =>
                            new PrescriptionPreparationBatch
                            {
                                MedicationBatchId =
                                    b.MedicationBatchId,

                                Quantity =
                                    b.Quantity
                            })
                        .ToList()
                };

                await db.PrescriptionPreparationLines
                    .AddAsync(created, ct);

                existing[item.PrescriptionDetailId] =
                    created;
            }
        }
    }

    // =====================================================
    // UPDATE SELECTED BATCHES
    // =====================================================

    private void UpdateBatchSelections(
        PrescriptionPreparationLine saved,
        ICollection<PrescriptionPreparationBatch> incoming)
    {
        var incomingMap = incoming.ToDictionary(
            x => x.MedicationBatchId);

        var existingMap = saved.BatchSelections
            .ToDictionary(x => x.MedicationBatchId);

        // ==================== REMOVE UNSELECTED BATCHES ====================

        foreach (var oldBatch in saved.BatchSelections.ToList())
        {
            if (!incomingMap.ContainsKey(
                oldBatch.MedicationBatchId))
            {
                db.Set<PrescriptionPreparationBatch>()
                    .Remove(oldBatch);

                saved.BatchSelections.Remove(oldBatch);
            }
        }

        // ==================== UPDATE / ADD ====================

        foreach (var item in incoming)
        {
            if (existingMap.TryGetValue(
                item.MedicationBatchId,
                out var existingBatch))
            {
                existingBatch.Quantity =
                    item.Quantity;
            }
            else
            {
                saved.BatchSelections.Add(
                    new PrescriptionPreparationBatch
                    {
                        MedicationBatchId =
                            item.MedicationBatchId,

                        Quantity =
                            item.Quantity
                    });
            }
        }
    }

    // =====================================================
    // CHECK PREPARATION READY
    // =====================================================

    public async Task<bool> IsPreparationReadyAsync(
        int prescriptionId,
        CancellationToken ct = default)
    {
        var prescription = await PrescriptionQuery()

            .AsNoTracking()

            .FirstOrDefaultAsync(
                p => p.Id == prescriptionId,
                ct);

        if (prescription is null ||

            prescription.Status !=
                PrescriptionStatus.Confirmed ||

            prescription.MedicalRecord.Status !=
                MedicalRecordStatus.Completed ||

            prescription.MedicalRecord.Appointment.Status !=
                AppointmentStatus.Completed ||

            prescription.Details.Count == 0)
        {
            return false;
        }

        if (await HasDispensationsAsync(
            prescriptionId,
            ct))
        {
            return false;
        }

        var saved = await GetPreparationLinesAsync(
            prescriptionId,
            ct);

        if (saved.Count != prescription.Details.Count)
        {
            return false;
        }

        // ==================== PREPARATION VERSION ====================

        var versions = saved
            .Select(x => x.PreparationVersion)
            .Distinct()
            .ToList();

        if (versions.Count != 1 ||

            !versions[0].HasValue ||

            versions[0].Value == Guid.Empty)
        {
            return false;
        }

        var preparationMap = saved.ToDictionary(
            x => x.PrescriptionDetailId);

        var today = MedicationBatchStockHelper.Today;

        // ==================== CHECK EACH DETAIL ====================

        foreach (var detail in prescription.Details)
        {
            if (detail.Quantity <= 0 ||

                !detail.Medication.IsActive ||

                detail.Medication.ReservedStock <
                    detail.Quantity)
            {
                return false;
            }

            if (!preparationMap.TryGetValue(
                detail.Id,
                out var line))
            {
                return false;
            }

            if (line.PickedQuantity != detail.Quantity ||

                !line.IsVerified ||

                line.PharmacistUserId <= 0 ||

                !line.UsableThrough.HasValue ||

                line.UsableThrough.Value < today ||

                line.BatchSelections.Count == 0)
            {
                return false;
            }

            // ==================== CHECK SELECTED QUANTITY ====================

            var totalSelected = line.BatchSelections.Sum(
                b => (long)b.Quantity);

            if (totalSelected != detail.Quantity)
            {
                return false;
            }

            if (line.BatchSelections
                    .Select(b => b.MedicationBatchId)
                    .Distinct()
                    .Count() != line.BatchSelections.Count)
            {
                return false;
            }

            // ==================== CHECK ACTUAL BATCHES ====================

            foreach (var selected in line.BatchSelections)
            {
                var batch = selected.MedicationBatch;

                if (batch is null ||

                    batch.MedicationId !=
                        detail.MedicationId ||

                    selected.Quantity <= 0 ||

                    batch.Stock < selected.Quantity ||

                    string.IsNullOrWhiteSpace(
                        batch.BatchNumber) ||

                    !batch.ExpiryDate.HasValue ||

                    batch.ExpiryDate.Value <
                        line.UsableThrough.Value)
                {
                    return false;
                }
            }

            // Kiểm tra tồn tổng có khớp tồn các lô hay không.

            var batches = await GetBatchesAsync(
                detail.MedicationId,
                ct);

            if (batches.Sum(b => (long)b.Stock) !=
                detail.Medication.Stock)
            {
                return false;
            }
        }

        return true;
    }

    // =====================================================
    // RESERVE USABLE STOCK
    // =====================================================

    public Task<bool> TryReserveStockAsync(
        int medicationId,
        int quantity,
        CancellationToken ct = default)
    {
        return MedicationBatchStockHelper.TryReserveAsync(
            db,
            medicationId,
            quantity,
            ct);
    }

    // =====================================================
    // LEGACY DISPENSATION
    // =====================================================

    // Không cho phép cấp phát nếu không chỉ định lô thuốc.

    public Task<bool> TryDispenseReservedStockAsync(
        int medicationId,
        int quantity,
        CancellationToken ct = default)
    {
        return Task.FromResult(false);
    }

    // =====================================================
    // DISPENSE RESERVED BATCHES
    // =====================================================

    public Task<bool> TryDispenseReservedBatchesAsync(
        MedicationStockDocumentLine documentLine,
        IReadOnlyCollection<StockBatchSelection> selections,
        DateOnly usableThrough,
        CancellationToken ct = default)
    {
        return MedicationBatchStockHelper.TryExportAsync(
            db,
            documentLine,
            selections,
            fromReserved: true,
            usableThrough: usableThrough,
            ct: ct);
    }

    // =====================================================
    // RELEASE RESERVED STOCK
    // =====================================================

    public Task<bool> TryReleaseReservedStockAsync(
        int medicationId,
        int quantity,
        CancellationToken ct = default)
    {
        return MedicationBatchStockHelper.TryReleaseAsync(
            db,
            medicationId,
            quantity,
            ct);
    }

    // =====================================================
    // ADD STOCK DOCUMENT
    // =====================================================

    public async Task AddStockDocumentAsync(
        MedicationStockDocument document,
        CancellationToken ct = default)
    {
        MedicationBatchStockHelper.ValidateDocument(
            document);

        await db.MedicationStockDocuments
            .AddAsync(document, ct);
    }

    // =====================================================
    // SAVE CHANGES
    // =====================================================

    public Task SaveChangesAsync(
        CancellationToken ct = default)
    {
        return db.SaveChangesAsync(ct);
    }

    // =====================================================
    // TRANSACTION
    // =====================================================

    public async Task<T> InTransactionAsync<T>(
        Func<CancellationToken, Task<T>> action,
        CancellationToken ct = default)
    {
        await using var tx =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                ct);

        try
        {
            var result = await action(ct);

            await tx.CommitAsync(ct);

            return result;
        }
        catch
        {
            try
            {
                await tx.RollbackAsync(
                    CancellationToken.None);
            }
            finally
            {
                db.ChangeTracker.Clear();
            }

            throw;
        }
    }
}