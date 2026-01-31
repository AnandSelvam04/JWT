using FluentValidation;
using SuperMarketPOS.Core.DTOs.Auth;
using SuperMarketPOS.Core.DTOs.User;
using SuperMarketPOS.Core.Interfaces;
using SuperMarketPOS.Core.Validators.Auth;
using SuperMarketPOS.Core.Validators.User;
using SuperMarketPOS.Infrastructure.Services;

namespace SuperMarketPOS.Api.Extensions
{
    public static class ServiceRegisterExtension
    {
        public static IServiceCollection AddApplicationServices(
        this IServiceCollection services)
        {
            // Auth services
            services.AddScoped<IValidator<LoginRequest>, LoginRequestValidator>();
            services.AddScoped<IAuthService, AuthService>();

            // User management services
            services.AddScoped<IUserManagementService, UserManagementService>();
            services.AddScoped<IValidator<CreateUserRequest>, CreateUserRequestValidator>();
            services.AddScoped<IValidator<ChangePasswordRequest>, ChangePasswordRequestValidator>();
            services.AddScoped<IValidator<UpdateUserRequest>, UpdateUserRequestValidator>();

            return services;
        }
    }
}
