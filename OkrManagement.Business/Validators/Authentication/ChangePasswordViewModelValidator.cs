using FluentValidation;
using OkrManagement.ViewModel.Authentication;
using OkrManagement.Business.Constants;

namespace OkrManagement.Business.Validators.Authentication
{
    public class ChangePasswordViewModelValidator : AbstractValidator<ChangePasswordViewModel>
    {
        public ChangePasswordViewModelValidator()
        {
            RuleFor(x => x.CurrentPassword)
                .NotEmpty().WithMessage(ValidationMessages.CurrentPasswordRequired);

            RuleFor(x => x.NewPassword)
                .NotEmpty().WithMessage(ValidationMessages.NewPasswordRequired)
                .MinimumLength(8).WithMessage(ValidationMessages.NewPasswordMinLength)
                .NotEqual(x => x.CurrentPassword).WithMessage(ValidationMessages.NewPasswordMustDiffer);
        }
    }
}
