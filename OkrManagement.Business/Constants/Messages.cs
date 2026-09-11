namespace OkrManagement.Business.Constants
{
    public static class Messages
    {
        //HATA MESAJLARI

        public const string UserAuthenticated = "Giriş başarılı bir şekilde gerçekleşti.";
        public const string UserAuthenticationFailed = "E-posta adresi veya şifre hatalı.";
        public const string UserNotFound = "Kullanıcı bulunamadı.";
        public const string UserDbNotFound = "Giriş yetkiniz bulunamadı.";
        public const string GeneralException = "Oturum açma sırasında bir hata oluştu.";

        /// <summary>Caller is authenticated but does not own the record and is not elevated.</summary>
        public const string NotAuthorized = "Bu işlem için yetkiniz bulunmuyor.";

        public const string CurrentPasswordWrong = "Mevcut şifreniz hatalı.";
        public const string PasswordChanged = "Şifreniz güncellendi. Diğer oturumlarınız kapatıldı.";
        public const string PasswordChangeFailed = "Şifre güncellenirken bir hata oluştu.";

        public const string NotificationsListed = "Bildirimler başarılı bir şekilde listelendi.";
        public const string NotificationsFailedListed = "Bildirimler alınırken bir hata oluştu.";
        public const string NotificationNotFound = "Bildirim bulunamadı.";
        public const string NotificationRead = "Bildirim okundu olarak işaretlendi.";

        public const string AuditLogsListed = "Kayıtlar başarılı bir şekilde listelendi.";
        public const string AuditLogsFailedListed = "Kayıtlar listelenirken bir hata oluştu.";

        public const string ReportGenerated = "Rapor başarılı bir şekilde oluşturuldu.";
        public const string ReportFailed = "Rapor oluşturulurken bir hata oluştu.";

        public const string RefreshTokenInvalid = "Oturum bilgisi geçersiz. Lütfen tekrar giriş yapın.";
        public const string LoggedOut = "Oturum kapatıldı.";

        public const string PasswordReset = "Geçici şifre oluşturuldu. Kullanıcı ilk girişte yeni şifre belirlemek zorundadır.";
        public const string PasswordResetFailed = "Şifre sıfırlanırken bir hata oluştu.";
        public const string MustChangePasswordFirst = "Devam etmeden önce şifrenizi değiştirmeniz gerekiyor.";

        public const string DepartmentAdded = "Departman başarılı bir şekilde kaydedildi.";
        public const string DepartmentsListed = "Departmanlar başarılı bir şekilde listelendi.";
        public const string DepartmentListed = "Departman başarılı bir şekilde listelendi.";
        public const string DepartmentDeleted = "Departman başarılı bir şekilde silindi.";
        public const string DepartmentUpdated = "Departman başarılı bir şekilde güncellendi.";
        public const string DepartmentNotFound = "Departman bulunamadı";
        public const string DepartmentIdFetched = "Departman ID başarıyla alındı.";

        public const string PeriodsListed = "Dönemler başarılı bir şekilde listelendi.";
        public const string PeriodsFailedListed = "Dönemler listelenirken bir hata oluştu.";
        public const string PeriodAdded = "Dönem başarılı bir şekilde kaydedildi.";
        public const string PeriodFailedAdded = "Dönem eklenirken bir hata oluştu.";
        public const string PeriodUpdated = "Dönem başarılı bir şekilde güncellendi.";
        public const string PeriodFailedUpdated = "Dönem güncellenirken bir hata oluştu.";
        public const string PeriodDeleted = "Dönem başarılı bir şekilde silindi.";
        public const string PeriodFailedDeleted = "Dönem silinirken bir hata oluştu.";
        public const string PeriodNotFound = "Dönem bulunamadı.";
        public const string PeriodNameTaken = "Bu isimde bir dönem zaten var.";
        public const string PeriodDatesInvalid = "Bitiş tarihi başlangıç tarihinden sonra olmalıdır.";
        public const string PeriodCurrentNotFound = "Tanımlı bir aktif dönem yok.";
        public const string PeriodCurrentChanged = "Aktif dönem güncellendi.";
        public const string PeriodCurrentNotDeletable = "Aktif dönem silinemez. Önce başka bir dönemi aktif yapın.";
        public const string PeriodClosed = "Dönem kapatıldı.";
        public const string PeriodReopened = "Dönem yeniden açıldı.";
        public const string PeriodCurrentNotClosable = "Aktif dönem kapatılamaz. Önce başka bir dönemi aktif yapın.";
        public const string PeriodIsClosed = "Bu dönem kapatıldı; içindeki hedefler değiştirilemez.";

        public const string UserAdded = "Kullanıcı başarılı bir şekilde kaydedildi.";
        public const string UserAddedFailed = "Kullanıcı eklenirken bir hata gerçekleşti.";
        public const string UsersListed = "Kullanıcılar başarılı bir şekilde listelendi.";
        public const string UserListed = "Kullanıcı başarılı bir şekilde listelendi.";
        public const string UserListedFailed = "Kullanıcı listelenirken bir hata gerçekleşti.";
        public const string UserDeactivated = "Kullanıcının durumu güncellendi.";
        public const string UserDeactivationFailed = "Kullanıcının durumu güncellenirken bir hata gerçekleşti.";
        public const string UserUpdated = "Kullanıcı başarılı bir şekilde güncellendi.";
        public const string UserUpdatedFailed = "Kullanıcı güncellenirken bir hata gerçekleşti.";

        public const string StatusesListed = "Statüler başarılı bir şekilde listelendi.";

        public const string CompanyObjectiveSuccessAdded = "Şirket hedefi başarılı bir şekilde kaydedildi.";
        public const string CompanyObjectiveFailedAdded = "Şirket hedefi eklenirken bir hatayla karşılaşıldı.";
        public const string CompanyObjectivesListed = "Şirket hedefi başarılı bir şekilde listelendi.";
        public const string CompanyObjectivesFailedListed = "Şirket hedefi listelenirken bir hatayla karşılaşıldı.";
        public const string CompanyObjectiveSuccessDeleted = "Şirket hedefi başarılı bir şekilde silindi.";
        public const string CompanyObjectiveFailedDeleted = "Şirket hedefi silinirken bir hatayla karşılaşıldı.";
        public const string CompanyObjectiveSuccessUpdated = "Şirket hedefi başarılı bir şekilde güncellendi.";
        public const string CompanyObjectiveFailedUpdated = "Şirket hedefi güncellenirken bir hatayla karşılaşıldı.";
        public const string CompanyObjectiveNotFound = "Şirket hedefi bulunamadı.";
        public const string CompanyObjectiveInOtherPeriod = "Departman hedefi yalnızca kendi dönemindeki bir şirket hedefine bağlanabilir.";

        public const string KeyResultSuccessAdded = "Key Result başarılı bir şekilde kaydedildi.";
        public const string KeyResultFailedAdded = "Key Result eklenirken bir hatayla karşılaşıldı.";
        public const string KeyResultListed = "Key Result başarılı bir şekilde listelendi.";
        public const string KeyResultFailedListed = "Key Result listelenirken bir hatayla karşılaşıldı.";
        public const string KeyResultSuccessDeleted = "Key Result başarılı bir şekilde silindi.";
        public const string KeyResultFailedDeleted = "Key Result silinirken bir hatayla karşılaşıldı.";
        public const string KeyResultSuccessUpdated = "Key Result başarılı bir şekilde güncellendi.";
        public const string KeyResultFailedUpdated = "Key Result güncellenirken bir hatayla karşılaşıldı.";
        public const string KeyResultNotFound = "Key Result bulunamadı.";

        public const string ObjectiveAddedRole = "Bu hedefi ekleyebilmeniz için departman yöneticisi olmanız gerekiyor.";
        public const string ObjectiveAddedSuccess = "Hedef başarıyla eklendi.";
        public const string ObjectiveAddedFailed = "Hedef eklenirken bir hata oluştu.";
        public const string ObjectiveDeletedSuccess = "Hedef başarıyla silindi.";
        public const string ObjectiveDeletedFailed = "Hedef silinirken bir hata oluştu.";
        public const string ObjectiveListedFailed = "Hedef listelenirken bir hata oluştu.";
        public const string ObjectiveListedSuccess = "Hedef başarılı bir şekilde listelendi.";
        public const string ObjectiveUpdatedSuccess = "Hedef başarıyla güncellendi.";
        public const string ObjectiveUpdatedFailed = "Hedef güncellenirken bir hata oluştu.";
        public const string ObjectiveNotFound = "Hedef bulunamadı.";
        public const string ObjectivesListedSuccess = "Hedefler başarılı bir şekilde listelendi.";
        public const string ObjectivesListedFailed = "Hedefler listelenirken bir hata oluştu.";
        public const string ObjectivesCarriedOver = "Hedefler yeni döneme taşındı.";
        public const string ObjectivesCarryOverFailed = "Hedefler taşınırken bir hata oluştu.";
        public const string CarryOverSamePeriod = "Kaynak ve hedef dönem aynı olamaz.";

        public const string SuggestionSuccess = "İşlem başarıyla gerçekleşti.";
        public const string SuggestionNotFound = "İşlem bulunamadı.";
        public const string SuggestionError = "İşlem gerçekleşirken bir hata oluştu.";
        public const string SuggestionNotYourKeyResult = "Yalnızca kendi key result'ınızı önerebilirsiniz.";
        public const string SuggestionNoReceivers = "Öneri kendiniz dışında en az bir kişiye gönderilmelidir.";
        public const string SuggestionAlreadyAccepted = "Bu öneri zaten kabul edildi.";

        public const string OkrObjectiveTransactionSuccess = "Başarıyla kaydedildi.";
        public const string OkrObjectiveTransactionFailed = "Bir hata oluştu.";
        public const string OkrObjectiveTransactionNotFound = "İşlem bulunamadı.";

        public const string ManagerNotFound = "Kullanıcıya ait yönetici bulunamadı.";
        public const string ManagerInformationRetrievedSuccessfully = "Yönetici bilgileri başarıyla alındı.";
        public const string ErrorRetrievingManager = "Kullanıcı yöneticisi alınırken bir hata oluştu.";

        public const string RoleNotFound = "Rol bulunamadı.";
        public const string RoleUpdateFailed = "Rol güncelleme işlemi başarısız oldu.";
        public const string RoleUpdateSuccess = "Rol başarıyla güncellendi.";
        public const string UserRoleNotFound = "Kullanıcıya ait rol bulunamadı.";
        public const string RolesListed = "Roller başarılı bir şekilde listelendi.";

        public const string KeyResultTransactionSuccessAdded = "Key Result işlemi başarılı bir şekilde kaydedildi.";
        public const string KeyResultTransactionFailedAdded = "Key Result işlemi eklenirken bir hatayla karşılaşıldı.";
        public const string KeyResultTransactionsListed = "Key Result geçmişi başarılı bir şekilde listelendi.";
        public const string KeyResultTransactionsFailedListed = "Key Result geçmişi listelenirken bir hatayla karşılaşıldı.";
    }
}