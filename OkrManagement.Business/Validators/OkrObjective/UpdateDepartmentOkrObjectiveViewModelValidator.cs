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
                .Length(1, 100).WithMessage(ValidationMessages.TitleLengthTo100);

            RuleFor(x => x.Weight)
                .GreaterThan(0).WithMessage(ValidationMessages.WeightPositive);

            RuleFor(x => x.StatusId)
                .GreaterThan(0).WithMessage(ValidationMessages.StatusIdPositive);

            RuleFor(x => x.CompanyObjectiveId)
                .GreaterThan(0).WithMessage(ValidationMessages.CompanyObjectiveIdPositive);
        }
    }
}
