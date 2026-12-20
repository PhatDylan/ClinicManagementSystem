using Hospital.Application.Common;

namespace Hospital.Application.Users;

public interface IUserManagementService
{
    Task<ApiResponse<List<UserDto>>> GetAllAsync(CancellationToken ct = default);

    Task<ApiResponse<UserDto>> GetByIdAsync(int id, CancellationToken ct = default);

    Task<ApiResponse<UserDto>> CreateAsync(CreateUserDto dto, CancellationToken ct = default);

    Task<ApiResponse<UserDto>> UpdateAsync(int id, UpdateUserDto dto, CancellationToken ct = default);

    Task<ApiResponse<UserDto>> UpdateStatusAsync(int id, int actorUserId, UpdateUserStatusDto dto, CancellationToken ct = default);
}