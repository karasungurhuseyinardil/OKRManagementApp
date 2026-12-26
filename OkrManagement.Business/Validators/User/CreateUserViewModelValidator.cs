using FluentValidation;
using OkrManagement.Business.Constants;
using OkrManagement.ViewModel.User;

namespace OkrManagement.Business.Validators.User
{
    public class CreateUserViewModelValidator : AbstractValidator<CreateUserViewModel>
    {
        public CreateUserViewModelValidator()
        {
            RuleFor(x => x.FirstName)
                .NotEmpty().WithMessage(ValidationMessages.PersonNameRequired)
                .MaximumLength(FieldLimits.PersonName).WithMessage(ValidationMessages.PersonNameMaxLength);

            RuleFor(x => x.LastName)
                .NotEmpty().WithMessage(ValidationMessages.PersonNameRequired)
                .MaximumLength(FieldLimits.PersonName).WithMessage(ValidationMessages.PersonNameMaxLength);

            RuleFor(x => x.EmailAddress)
                .Cascade(CascadeMode.Stop)
                .NotEmpty().WithMessage(ValidationMessages.EmailRequired)
                .EmailAddress().WithMessage(ValidationMessages.EmailInvalid)
                .MaximumLength(FieldLimits.Email).WithMessage(ValidationMessages.EmailMaxLength);

            RuleFor(x => x.Password)
                .Cascade(CascadeMode.Stop)
                .NotEmpty().WithMessage(ValidationMessages.PasswordRequired)
                .MinimumLength(FieldLimits.PasswordMin).WithMessage(ValidationMessages.PasswordMinLength);
        }
    }
}
