using FluentValidation;
using OkrManagement.ViewModel.CompanyObjective;
using OkrManagement.Business.Constants;

namespace OkrManagement.Business.Validators.CompanyObjective
{
    public class UpdateCompanyObjectiveViewModelValidator : AbstractValidator<UpdateCompanyObjectiveViewModel>
    {
        public UpdateCompanyObjectiveViewModelValidator()
        {
            // Title opsiyonel - sadece gönderildiğinde kontrol et
            RuleFor(x => x.Title)
                .NotEmpty().WithMessage(ValidationMessages.TitleRequired)
                .MaximumLength(FieldLimits.Title).WithMessage(ValidationMessages.TitleMaxLength)
                .When(x => x.Title != null);

            // Weight opsiyonel - sadece gönderildiğinde kontrol et  
            RuleFor(x => x.Weight)
                .GreaterThan(0).When(x => x.Weight.HasValue).WithMessage(ValidationMessages.WeightPositive)
                .LessThanOrEqualTo(100).When(x => x.Weight.HasValue).WithMessage(ValidationMessages.WeightAtMost100);

            // Progress opsiyonel - 0-100 arası olmalı
            RuleFor(x => x.Progress)
                .InclusiveBetween(0, 100).When(x => x.Progress.HasValue).WithMessage(ValidationMessages.ProgressRange);
        }
    }
}