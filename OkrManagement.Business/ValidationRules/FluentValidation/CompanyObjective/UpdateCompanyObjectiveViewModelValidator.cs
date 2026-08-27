using FluentValidation;
using OkrManagement.ViewModel.CompanyObjective;

namespace OkrManagement.Business.ValidationRules.FluentValidation
{
    public class UpdateCompanyObjectiveViewModelValidator : AbstractValidator<UpdateCompanyObjectiveViewModel>
    {
        public UpdateCompanyObjectiveViewModelValidator()
        {
            // Title opsiyonel - sadece gönderildiğinde kontrol et
            RuleFor(x => x.Title)
                .MinimumLength(1).When(x => x.Title != null).WithMessage("Başlık boş olamaz.");

            // Weight opsiyonel - sadece gönderildiğinde kontrol et  
            RuleFor(x => x.Weight)
                .GreaterThan(0).When(x => x.Weight.HasValue).WithMessage("Ağırlık 0'dan büyük olmalıdır.")
                .LessThanOrEqualTo(100).When(x => x.Weight.HasValue).WithMessage("Ağırlık 100'den küçük veya eşit olmalıdır.");

            // Progress opsiyonel - 0-100 arası olmalı
            RuleFor(x => x.Progress)
                .InclusiveBetween(0, 100).When(x => x.Progress.HasValue).WithMessage("İlerleme 0 ile 100 arasında olmalıdır.");
        }
    }
}