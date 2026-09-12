using FluentValidation;
using OkrManagement.ViewModel.Role;
using OkrManagement.Business.Constants;

namespace OkrManagement.Business.Validators.Role
{
    public class RoleViewModelValidator : AbstractValidator<RoleViewModel>
    {
        public RoleViewModelValidator() 
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage(ValidationMessages.NameRequired)
                .Length(2, 100).WithMessage(ValidationMessages.NameLength);
        }
    }
}
