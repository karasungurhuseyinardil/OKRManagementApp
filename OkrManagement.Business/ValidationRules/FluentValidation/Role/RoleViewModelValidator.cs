using FluentValidation;
using OkrManagement.ViewModel.Role;

namespace OkrManagement.Business.ValidationRules.FluentValidation.Role
{
    public class RoleViewModelValidator : AbstractValidator<RoleViewModel>
    {
        public RoleViewModelValidator() 
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Ad boş olamaz.")
                .Length(2, 100).WithMessage("Ad, 2 ile 100 karakter arasında olmalıdır.");
        }
    }
}
