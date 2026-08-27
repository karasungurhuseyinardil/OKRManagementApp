using FluentValidation;
using OkrManagement.ViewModel.Objective;

namespace OkrManagement.Business.ValidationRules.FluentValidation.OkrObjective
{
    public class UpdateObjectiveViewModelValidator : AbstractValidator<UpdateOkrObjectiveViewModel>
    {
        public UpdateObjectiveViewModelValidator()
        {
            RuleFor(x => x.Title)
                .NotEmpty().WithMessage("Başlık alanı boş geçilemez.")
                .Length(1, 100).WithMessage("Başlık 1 ile 100 karakter arasında olmalıdır.")
                .When(x => x.Title != null);

            RuleFor(x => x.Weight)
                .GreaterThan(0).WithMessage("Ağırlık 0'dan büyük olmalıdır.")
                .When(x => x.Weight.HasValue);

            RuleFor(x => x.StatusId)
                .IsInEnum().WithMessage("Geçersiz durum değeri.")
                .When(x => x.StatusId.HasValue);

            RuleFor(x => x.Progress)
                .InclusiveBetween(0, 100).WithMessage("İlerleme 0 ile 100 arasında olmalıdır.")
                .When(x => x.Progress.HasValue);
        }
    }
}
