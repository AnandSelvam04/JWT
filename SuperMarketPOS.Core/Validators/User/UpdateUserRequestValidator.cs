using FluentValidation;
using SuperMarketPOS.Core.DTOs.User;

namespace SuperMarketPOS.Core.Validators.User
{
    public class UpdateUserRequestValidator : AbstractValidator<UpdateUserRequest>
    {
        public UpdateUserRequestValidator()
        {
            RuleFor(x => x.UserId)
                .GreaterThan(0).WithMessage("User ID must be greater than 0");

            When(x => !string.IsNullOrWhiteSpace(x.Username), () =>
            {
                RuleFor(x => x.Username)
                    .MinimumLength(3).WithMessage("Username must be at least 3 characters")
                    .MaximumLength(50).WithMessage("Username must not exceed 50 characters")
                    .Matches("^[a-zA-Z0-9._@-]+$").WithMessage("Username can only contain letters, numbers, and ._@- characters");
            });

            When(x => x.RoleId.HasValue, () =>
            {
                RuleFor(x => x.RoleId!.Value)
                    .GreaterThan(0).WithMessage("Role ID must be greater than 0");
            });
        }
    }
}
