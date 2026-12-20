using Hospital.Domain.Common;

namespace Hospital.Domain.Entities;

public class PrescriptionPreparationBatch : BaseEntity
{
    public int PrescriptionPreparationLineId { get; set; }

    public PrescriptionPreparationLine PreparationLine { get; set; } = null!;

    public int MedicationBatchId { get; set; }

    public MedicationBatch MedicationBatch { get; set; } = null!;

    // Số lượng thuốc được soạn từ lô này.

    public int Quantity { get; set; }
}