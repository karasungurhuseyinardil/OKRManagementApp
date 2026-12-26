using FluentValidation;
using OkrManagement.ViewModel.Objective;
using OkrManagement.Business.Constants;

namespace OkrManagement.Business.Validators.OkrObjective
{
    public class UpdateDepartmentOkrObjectiveViewModelValidator : AbstractValidator<UpdateDepartmentOkrObjectiveViewModel>
    {
        public UpdateDepartmentOkrObjectiveViewModelValidator()
        {
            RuleFor(x => x.Title)
                .NotEmpty().WithMessage(ValidationMessages.TitleRequired)
                .MaximumLength(FieldLimits.Title).WithMessage(ValidationMessages.TitleMaxLength);

            RuleFor(x => x.Weight)
                .GreaterThan(0).WithMessage(ValidationMessages.WeightPositive);

            RuleFor(x => x.StatusId)
                .GreaterThan(0).WithMessage(ValidationMessages.StatusIdPositive);

            RuleFor(x => x.CompanyObjectiveId)
                .GreaterThan(0).WithMessage(ValidationMessages.CompanyObjectiveIdPositive);
        }
    }
}
