using FluentValidation;
using OkrManagement.ViewModel.Department;
using OkrManagement.Business.Constants;

namespace OkrManagement.Business.Validators.Department
{
    public class DepartmentViewModelValidator : AbstractValidator<DepartmentViewModel>
    {
        public DepartmentViewModelValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage(ValidationMessages.NameRequired)
                .Length(2, 100).WithMessage(ValidationMessages.NameLength);
        }
    }
}