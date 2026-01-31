using SuperMarketPOS.Core.DTOs.Auth;
using System;
using System.Collections.Generic;
using System.Text;

namespace SuperMarketPOS.Core.Interfaces
{
    public interface IAuthService
    {
        Task<LoginResponse> LoginAsync(LoginRequest request);
        Task<LoginResponse> RefreshAsync(RefreshTokenRequest request);
        Task RevokeRefreshTokenAsync(RefreshTokenRequest request);
    }
}
