using FluentValidation;
using OkrManagement.Business.Constants;
using OkrManagement.ViewModel.Authentication;

namespace OkrManagement.Business.Validators.Authentication
{
    public class ResetPasswordViewModelValidator : AbstractValidator<ResetPasswordViewModel>
    {
        public ResetPasswordViewModelValidator()
        {
            RuleFor(x => x.Token)
                .NotEmpty().WithMessage(ValidationMessages.ResetTokenRequired);

            // Same rule as changing a password while signed in.
            RuleFor(x => x.NewPassword)
                .NotEmpty().WithMessage(ValidationMessages.NewPasswordRequired)
                .MinimumLength(8).WithMessage(ValidationMessages.NewPasswordMinLength);
        }
    }
}
