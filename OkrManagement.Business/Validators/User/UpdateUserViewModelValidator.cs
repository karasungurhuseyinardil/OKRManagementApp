using FluentValidation;
using OkrManagement.ViewModel.User;
using OkrManagement.Business.Constants;

namespace OkrManagement.Business.Validators.User
{
    public class UpdateUserViewModelValidator : AbstractValidator<UpdateUserViewModel>
    {
        public UpdateUserViewModelValidator()
        {
            // A partial update: the rules say what a value must look like when it
            // is sent, not that it has to be sent. Requiring RoleId here forced
            // every caller to restate the user's role to change anything else.
            RuleFor(x => x.RoleId)
                .GreaterThan(0).WithMessage(ValidationMessages.RoleIdPositive)
                .When(x => x.RoleId.HasValue);

            RuleFor(x => x.EmailAddress)
                .EmailAddress().WithMessage(ValidationMessages.EmailInvalid)
                .MaximumLength(FieldLimits.Email).WithMessage(ValidationMessages.EmailMaxLength)
                .When(x => !string.IsNullOrWhiteSpace(x.EmailAddress));

            RuleFor(x => x.FirstName)
                .MaximumLength(FieldLimits.PersonName).WithMessage(ValidationMessages.PersonNameMaxLength);

            RuleFor(x => x.LastName)
                .MaximumLength(FieldLimits.PersonName).WithMessage(ValidationMessages.PersonNameMaxLength);
        }
    }
}
