
namespace Hospital.Domain.Enums;

public enum ServiceCategory
{
    // Dùng cho dữ liệu cũ chưa được phân loại.
    Unclassified = 0,

    // Khám chuyên khoa.
    Consultation = 1,

    // Xét nghiệm.
    Laboratory = 2,

    // Chẩn đoán hình ảnh.
    Imaging = 3,

    // Thủ thuật / điều trị.
    Procedure = 4
}
