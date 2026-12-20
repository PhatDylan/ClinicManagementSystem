namespace Hospital.Domain.Entities;

public static class AccountRecoveryIdentity
{
    // ==================== DETERMINE ACCOUNT ROLE ====================

    public static string? GetRole(User user)
    {
        if (!user.IsActive)
            return null;

        var roles = user.UserRoles
            .Select(x => x.Role.RoleName)
            .Distinct()
            .ToArray();

        // Hệ thống hiện sử dụng một Role chính cho mỗi tài khoản.

        if (roles.Length != 1)
            return null;

        return roles[0] switch
        {
            "Admin" => "Admin",

            "Patient" when user.Patient is not null
                => "Patient",

            "Doctor" when user.Doctor is not null
                => "Doctor",

            "Receptionist" or
            "Pharmacist" or
            "Technician" when user.StaffProfile is not null
                => roles[0],

            _ => null
        };
    }

    // ==================== GET CONTACT EMAIL ====================

    public static string? GetContactEmail(
        User user,
        string role)
    {
        return role switch
        {
            "Patient" => user.Patient?.Email,

            "Doctor" => user.Doctor?.Email,

            "Receptionist" or
            "Pharmacist" or
            "Technician" => user.StaffProfile?.Email,

            // Admin tự nhập Email khi thiết lập lần đầu.

            _ => null
        };
    }

    // ==================== GET RECOVERY EMAIL ====================

    public static string? GetRecoveryEmail(
        User user,
        string role)
    {
        return role == "Patient"

            ? user.Patient?.RecoveryEmail

            : user.RecoveryEmail;
    }

    // ==================== GET VERIFIED TIME ====================

    public static DateTime? GetVerifiedAtUtc(
        User user,
        string role)
    {
        return role == "Patient"

            ? user.Patient?.EmailVerifiedAtUtc

            : user.EmailVerifiedAtUtc;
    }

    // ==================== CHECK EXISTING BINDING ====================

    public static bool HasRecoveryBinding(
        User user,
        string role)
    {
        return !string.IsNullOrWhiteSpace(
                   GetRecoveryEmail(user, role))

               || GetVerifiedAtUtc(user, role).HasValue;
    }

    // ==================== SAVE VERIFIED EMAIL ====================

    public static void BindVerifiedEmail(
        User user,
        string role,
        string email,
        DateTime verifiedAtUtc)
    {
        if (!string.Equals(
                GetRole(user),
                role,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Vai trò tài khoản không hợp lệ.");
        }

        if (HasRecoveryBinding(user, role))
        {
            throw new InvalidOperationException(
                "Tài khoản đã thiết lập Email khôi phục.");
        }

        if (role == "Patient")
        {
            var patient = user.Patient

                ?? throw new InvalidOperationException(
                    "Không tìm thấy hồ sơ bệnh nhân.");

            patient.RecoveryEmail = email;

            patient.EmailVerifiedAtUtc = verifiedAtUtc;
        }
        else
        {
            user.RecoveryEmail = email;

            user.EmailVerifiedAtUtc = verifiedAtUtc;
        }
    }
}