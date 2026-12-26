using FluentValidation;
using OkrManagement.ViewModel.CompanyObjective;
using OkrManagement.Business.Constants;

namespace OkrManagement.Business.Validators.CompanyObjective
{
    public class AddCompanyObjectiveViewModelValidator : AbstractValidator<AddCompanyObjectiveViewModel>
    {
        public AddCompanyObjectiveViewModelValidator()
        {
            RuleFor(x => x.Title)
                .NotEmpty().WithMessage(ValidationMessages.TitleRequired)
                .MaximumLength(FieldLimits.Title).WithMessage(ValidationMessages.TitleMaxLength);

            RuleFor(x => x.Weight)
                .GreaterThan(0).WithMessage(ValidationMessages.WeightPositive)
                .LessThanOrEqualTo(100).WithMessage(ValidationMessages.WeightAtMost100);
        }
    }
}