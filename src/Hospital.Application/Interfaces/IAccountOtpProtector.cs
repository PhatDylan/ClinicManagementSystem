using Hospital.Domain.Enums;

namespace Hospital.Application.Interfaces;

public interface IAccountOtpProtector
{
    // Tạo mã OTP gồm 6 chữ số.

    string GenerateCode();

    // Tạo HMAC để lưu vào Database.

    byte[] ComputeMac(
        Guid challengeId,
        int userId,
        AccountOtpPurpose purpose,
        int tokenVersion,
        string otpCode);

    // Kiểm tra OTP người dùng nhập.

    bool Verify(
        Guid challengeId,
        int userId,
        AccountOtpPurpose purpose,
        int tokenVersion,
        string otpCode,
        byte[] expectedMac);
}