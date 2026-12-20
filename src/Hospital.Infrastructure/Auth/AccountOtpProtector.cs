using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Hospital.Application.Interfaces;
using Hospital.Domain.Enums;
using Microsoft.Extensions.Configuration;

namespace Hospital.Infrastructure.Auth;

public sealed class AccountOtpProtector(IConfiguration configuration) : IAccountOtpProtector
{
    // ==================== OTP GENERATION ====================

    public string GenerateCode()
    {
        return RandomNumberGenerator

            .GetInt32(0, 1_000_000)

            .ToString(
                "D6",
                CultureInfo.InvariantCulture);
    }

    // ==================== COMPUTE HMAC ====================

    public byte[] ComputeMac(
        Guid challengeId,
        int userId,
        AccountOtpPurpose purpose,
        int tokenVersion,
        string otpCode)
    {
        if (challengeId == Guid.Empty)
        {
            throw new ArgumentException(
                "ChallengeId không hợp lệ.");
        }

        if (userId <= 0 || tokenVersion < 0)
        {
            throw new ArgumentException(
                "Thông tin tài khoản không hợp lệ.");
        }

        if (purpose is not
            (AccountOtpPurpose.VerifyEmail or
             AccountOtpPurpose.ResetPassword))
        {
            throw new ArgumentException(
                "Mục đích OTP không hợp lệ.");
        }

        if (!IsValidCode(otpCode))
        {
            throw new ArgumentException(
                "OTP phải gồm đúng 6 chữ số.");
        }

        // ==================== SECRET KEY ====================

        var key = GetSecretKey();

        try
        {
            // Liên kết OTP với:
            // - ChallengeId
            // - UserId
            // - Purpose
            // - TokenVersion

            var payload = FormattableString.Invariant(
                $"hospital-account-otp-v1|{challengeId:N}|{userId}|{(int)purpose}|{tokenVersion}|{otpCode}");

            var data = Encoding.UTF8.GetBytes(payload);

            try
            {
                return HMACSHA256.HashData(
                    key,
                    data);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(data);
            }
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
    }

    // ==================== VERIFY OTP ====================

    public bool Verify(
        Guid challengeId,
        int userId,
        AccountOtpPurpose purpose,
        int tokenVersion,
        string otpCode,
        byte[] expectedMac)
    {
        if (!IsValidCode(otpCode))
            return false;

        if (expectedMac is null ||
            expectedMac.Length != 32)
        {
            return false;
        }

        var actualMac = ComputeMac(
            challengeId,
            userId,
            purpose,
            tokenVersion,
            otpCode);

        try
        {
            // So sánh an toàn để hạn chế timing attack.

            return CryptographicOperations.FixedTimeEquals(
                actualMac,
                expectedMac);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(
                actualMac);
        }
    }

    // ==================== VALIDATE OTP FORMAT ====================

    private static bool IsValidCode(string? otpCode)
    {
        return !string.IsNullOrWhiteSpace(otpCode) &&

               Regex.IsMatch(
                   otpCode,
                   @"\A[0-9]{6}\z");
    }

    // ==================== READ SECRET KEY ====================

    private byte[] GetSecretKey()
    {
        var value =
            configuration["AccountRecovery:OtpHmacKey"];

        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException(
                "Chưa cấu hình AccountRecovery:OtpHmacKey.");
        }

        byte[] key;

        try
        {
            key = Convert.FromBase64String(value);
        }
        catch (FormatException)
        {
            throw new InvalidOperationException(
                "OtpHmacKey phải có định dạng Base64.");
        }

        if (key.Length < 32)
        {
            CryptographicOperations.ZeroMemory(key);

            throw new InvalidOperationException(
                "OtpHmacKey phải có ít nhất 32 byte.");
        }

        return key;
    }
}