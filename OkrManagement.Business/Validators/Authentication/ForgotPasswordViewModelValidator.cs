using FluentValidation;
using OkrManagement.Business.Constants;
using OkrManagement.ViewModel.Authentication;

namespace OkrManagement.Business.Validators.Authentication
{
    public class ForgotPasswordViewModelValidator : AbstractValidator<ForgotPasswordViewModel>
    {
        public ForgotPasswordViewModelValidator()
        {
            RuleFor(x => x.Email)
                .NotEmpty().WithMessage(ValidationMessages.EmailRequired)
                .EmailAddress().WithMessage(ValidationMessages.EmailInvalid);
        }
    }
}
