using FluentValidation;
using OkrManagement.Common.Enum;
using OkrManagement.ViewModel.OkrObjectiveTransaction;

namespace OkrManagement.Business.Validators.OkrObjectiveTransaction
{
    public class AddOkrObjectiveTransactionViewModelValidator : AbstractValidator<AddOkrObjectiveTransactionViewModel>
    {
        public AddOkrObjectiveTransactionViewModelValidator()
        {
            RuleFor(x => x.OkrObjectiveId)
                .NotEmpty().WithMessage("OKRObjectiveId zorunludur.")
                .GreaterThan(0).WithMessage("OKRObjectiveId 0'dan büyük olmalıdır.");

            RuleFor(x => x.Content)
                .NotEmpty().WithMessage("İçerik zorunludur.")
                .MaximumLength(500).WithMessage("İçerik en fazla 500 karakter olmalıdır.");

            // UpdatedByUserId is not checked: the server takes it from the token.
            RuleFor(x => x.StatusId)
                .Must(statusId => Enum.IsDefined(typeof(OkrStatus), statusId))
                .WithMessage("Geçersiz durum.");
        }
    }
}
