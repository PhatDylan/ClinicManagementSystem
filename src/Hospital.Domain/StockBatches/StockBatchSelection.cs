namespace Hospital.Domain.StockBatches;

public sealed record StockBatchSelection(
    int BatchId,
    int Quantity
);