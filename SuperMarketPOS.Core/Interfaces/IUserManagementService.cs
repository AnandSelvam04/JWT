using SuperMarketPOS.Core.DTOs.User;

namespace SuperMarketPOS.Core.Interfaces
{
    public interface IUserManagementService
    {
        Task<UserResponse> CreateUserAsync(CreateUserRequest request);
        Task<UserResponse> GetUserByIdAsync(int userId);
        Task<IEnumerable<UserResponse>> GetAllUsersAsync();
        Task<UserResponse> UpdateUserAsync(UpdateUserRequest request);
        Task<bool> ChangePasswordAsync(ChangePasswordRequest request);
        Task<bool> DeactivateUserAsync(int userId);
        Task<bool> ActivateUserAsync(int userId);
        Task<bool> DeleteUserAsync(int userId);
    }
}
