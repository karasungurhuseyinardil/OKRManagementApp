using OkrManagement.Core.Localization;

namespace OkrManagement.Business.Constants
{
    /// <summary>
    /// What every message key says, in each language the application speaks.
    /// Keys travel through the layers; the wording is picked here, once, at the
    /// edge of the request.
    /// </summary>
    /// <remarks>
    /// A message may carry placeholders - <c>{0}</c>, <c>{1}</c> - filled from
    /// the result's MessageArgs in order. The two wordings of one key must take
    /// the same placeholders, so the arguments do not have to know the language.
    /// </remarks>
    public static class MessageCatalog
    {
        /// <summary>One key's wording per language.</summary>
        public sealed record Entry(string Turkish, string English)
        {
            public string For(string language) =>
                language == AppLanguage.English ? English : Turkish;
        }

        public static readonly IReadOnlyDictionary<string, Entry> Entries = new Dictionary<string, Entry>
        {
            // Sign-in and the session
            [Messages.UserAuthenticated] = new("Giriş başarılı bir şekilde gerçekleşti.", "Signed in."),
            [Messages.UserAuthenticationFailed] = new("E-posta adresi veya şifre hatalı.", "Wrong e-mail address or password."),
            [Messages.UserNotFound] = new("Kullanıcı bulunamadı.", "User not found."),
            [Messages.UserDbNotFound] = new("Giriş yetkiniz bulunamadı.", "You have no sign-in rights."),
            [Messages.GeneralException] = new("Oturum açma sırasında bir hata oluştu.", "Something went wrong while signing in."),
            [Messages.NotAuthorized] = new("Bu işlem için yetkiniz bulunmuyor.", "You do not have permission for this."),
            [Messages.ValidationFailed] = new("Girdiğiniz bilgileri kontrol edin.", "Check the details you entered."),
            [Messages.RefreshTokenInvalid] = new("Oturum bilgisi geçersiz. Lütfen tekrar giriş yapın.", "Your session is no longer valid. Please sign in again."),
            [Messages.LoggedOut] = new("Oturum kapatıldı.", "Signed out."),

            // Passwords
            [Messages.CurrentPasswordWrong] = new("Mevcut şifreniz hatalı.", "Your current password is wrong."),
            [Messages.PasswordChanged] = new("Şifreniz güncellendi. Diğer oturumlarınız kapatıldı.", "Your password is changed. Your other sessions were signed out."),
            [Messages.PasswordChangeFailed] = new("Şifre güncellenirken bir hata oluştu.", "Something went wrong while changing the password."),
            [Messages.PasswordReset] = new("Geçici şifre oluşturuldu. Kullanıcı ilk girişte yeni şifre belirlemek zorundadır.", "A temporary password was created. The user has to choose a new one at the next sign-in."),
            [Messages.PasswordResetFailed] = new("Şifre sıfırlanırken bir hata oluştu.", "Something went wrong while resetting the password."),
            [Messages.MustChangePasswordFirst] = new("Devam etmeden önce şifrenizi değiştirmeniz gerekiyor.", "You have to change your password before you can continue."),
            [Messages.PasswordResetRequested] = new(
                "Bu e-posta adresi kayıtlıysa şifre sıfırlama bağlantısı gönderildi. Gelen kutunuzu kontrol edin.",
                "If this e-mail address is registered, a password reset link is on its way. Check your inbox."),
            [Messages.PasswordResetLinkInvalid] = new(
                "Bu bağlantı geçersiz ya da süresi dolmuş. Yeni bir bağlantı isteyin.",
                "This link is not valid or has expired. Ask for a new one."),
            [Messages.PasswordResetCompleted] = new(
                "Şifreniz değiştirildi. Yeni şifrenizle giriş yapabilirsiniz.",
                "Your password is changed. You can sign in with the new one."),
            [Messages.PasswordResetEmailSubject] = new("OKR Management şifre sıfırlama", "OKR Management password reset"),
            [Messages.PasswordResetEmailBody] = new(
                "Merhaba {0},\n\nOKR Management hesabınız için şifre sıfırlama isteği aldık. Yeni şifrenizi belirlemek için bu bağlantıyı açın:\n\n{1}\n\nBağlantı {2} dakika geçerlidir ve yalnızca bir kez kullanılabilir. Bu isteği siz yapmadıysanız bu e-postayı yok sayabilirsiniz; şifreniz değişmez.",
                "Hello {0},\n\nWe received a request to reset the password of your OKR Management account. Open this link to choose a new one:\n\n{1}\n\nThe link works for {2} minutes and only once. If you did not ask for this, you can ignore this e-mail; your password stays as it is."),
            [Messages.InviteEmailSubject] = new("OKR Management hesabınız açıldı", "Your OKR Management account is ready"),
            [Messages.InviteEmailBody] = new(
                "Merhaba {0},\n\nSizin için bir OKR Management hesabı açıldı. Şifrenizi belirleyip giriş yapmak için bu bağlantıyı açın:\n\n{1}\n\nBağlantı {2} saat geçerlidir ve yalnızca bir kez kullanılabilir. Süresi dolarsa giriş ekranındaki \"Şifrenizi mi unuttunuz?\" ile yeni bir bağlantı isteyebilirsiniz.",
                "Hello {0},\n\nAn OKR Management account was created for you. Open this link to choose your password and sign in:\n\n{1}\n\nThe link works for {2} hours and only once. If it runs out, ask for a new one with \"Forgot your password?\" on the sign-in page."),
            [Messages.ManagerInvalid] = new(
                "Bu kişi yönetici olarak atanamaz: var olmalı, kişinin kendisi ya da ona bağlı biri olmamalı.",
                "This person cannot be the manager: they have to exist, and cannot be the user or someone who reports to them."),
            [Messages.DepartmentInvalid] = new(
                "Bu departman seçilemez: var olmalı ve kullanıcıyla aynı şirkette olmalı.",
                "This department cannot be chosen: it has to exist and belong to the user's company."),
            [Messages.UsersImported] = new("{0} kullanıcı açıldı. Davet e-postaları gönderiliyor.", "{0} users created. Invitations are being sent."),
            [Messages.UsersImportChecked] = new("Dosya kontrol edildi: {0} satır sorunsuz. Henüz kimse açılmadı.", "File checked: {0} rows are fine. No one has been created yet."),
            [Messages.UsersImportHasErrors] = new("Dosyada {0} sorun var; kimse açılmadı. Satırları düzeltip yeniden yükleyin.", "The file has {0} problems; no one was created. Fix the rows and upload it again."),
            [Messages.UsersImportFailed] = new("Kullanıcılar içe aktarılırken bir hata oluştu; kimse açılmadı.", "Something went wrong while importing; no one was created."),
            [Messages.ImportFileInvalid] = new("Dosya okunamadı. Şablondan oluşturulmuş bir .xlsx dosyası yükleyin.", "The file could not be read. Upload an .xlsx file made from the template."),
            [Messages.ImportNoRows] = new("Dosyada kullanıcı satırı yok.", "The file has no user rows."),
            [Messages.ImportTooManyRows] = new("Bir dosyada en fazla {0} satır olabilir; listeyi bölerek yükleyin.", "A file can hold at most {0} rows; split the list and upload it in parts."),
            [Messages.ImportColumnMissing] = new("Zorunlu sütun bulunamadı: {0}.", "Required column missing: {0}."),
            [Messages.ImportValueRequired] = new("Bu alan zorunlu.", "This field is required."),
            [Messages.ImportValueTooLong] = new("En fazla {0} karakter olabilir.", "At most {0} characters."),
            [Messages.ImportEmailInvalid] = new("Geçerli bir e-posta adresi değil.", "Not a valid e-mail address."),
            [Messages.ImportEmailRepeated] = new("Bu e-posta dosyada {0}. satırda da var.", "This e-mail is also on row {0} of the file."),
            [Messages.InviteQueued] = new("{0} adresine davet e-postası gönderilecek.", "An invitation will be e-mailed to {0}."),
            [Messages.InviteUserInactive] = new("Devre dışı bir kullanıcı davet edilemez.", "An inactive user cannot be invited."),
            [Messages.ImportHeadValueInvalid] = new("\"{0}\" anlaşılmadı; Evet ya da Hayır yazın.", "\"{0}\" is not understood; write Yes or No."),
            [Messages.ImportHeadNeedsDepartment] = new("Departmanı yönetecek kişinin departmanı da yazılmalıdır.", "Someone who runs a department needs that department filled in."),
            [Messages.ImportHeadRepeated] = new("Bu departmanı {0}. satır zaten yönetiyor.", "Row {0} already runs this department."),
            [Messages.ImportHeadNotAllowed] = new("Departman yöneticisi atama yetkiniz yok.", "You may not choose who runs a department."),
            [Messages.ImportDepartmentUnknown] = new("\"{0}\" adında bir departman yok.", "There is no department called \"{0}\"."),
            [Messages.ImportRoleUnknown] = new("\"{0}\" adında bir rol yok.", "There is no role called \"{0}\"."),
            [Messages.ImportRoleNotAllowed] = new("{0} rolünü verme yetkiniz yok.", "You are not allowed to grant the {0} role."),
            [Messages.ImportManagerSelf] = new("Kişi kendi yöneticisi olamaz.", "A person cannot be their own manager."),
            [Messages.ImportManagerUnknown] = new("{0} ne şirkette ne de dosyada var.", "{0} is neither in the company nor in the file."),
            [Messages.ImportManagerLoop] = new("Yönetici zinciri kendi içine dönüyor.", "The reporting line loops back on itself."),
            [Messages.ImportDateInvalid] = new("\"{0}\" bir tarih değil; 04.01.2027 ya da 2027-01-04 biçiminde yazın.", "\"{0}\" is not a date; write it as 04.01.2027 or 2027-01-04."),
            [Messages.CompaniesListed] = new("Şirketler listelendi.", "Companies listed."),
            [Messages.CompanyAdded] = new("Şirket eklendi.", "Company added."),
            [Messages.CompanyUpdated] = new("Şirket güncellendi.", "Company updated."),
            [Messages.CompanyNotFound] = new("Şirket bulunamadı.", "Company not found."),
            [Messages.CompanyNameInvalid] = new(
                "Şirket adı 1 ile 150 karakter arasında olmalıdır.",
                "The company name has to be between 1 and 150 characters."),
            [Messages.CompanyNameTaken] = new("Bu isimde bir şirket zaten var.", "A company with this name already exists."),
            [Messages.CompanySaveFailed] = new("Şirket kaydedilemedi.", "The company could not be saved."),
            [Messages.DefaultCompanyCannotBeDeactivated] = new(
                "Varsayılan şirket pasife alınamaz; yönetici hesabı bu şirkette.",
                "The default company cannot be deactivated; the administrator account lives in it."),
            [Messages.TooManyRequests] = new(
                "Çok fazla istek gönderildi. Biraz bekleyip tekrar deneyin.",
                "Too many requests. Wait a little and try again."),
            [Messages.TooManySignInAttempts] = new(
                "Bu hesap için çok fazla giriş denemesi yapıldı. 15 dakika sonra tekrar deneyin veya şifrenizi sıfırlayın.",
                "Too many sign-in attempts for this account. Try again in 15 minutes, or reset your password."),
            [Messages.DatabaseUnavailable] = new(
                "Sunucu henüz hazır değil. Biraz sonra tekrar deneyin.",
                "The server is not ready yet. Try again shortly."),

            // Notifications
            [Messages.NotificationsListed] = new("Bildirimler başarılı bir şekilde listelendi.", "Notifications listed."),
            [Messages.NotificationsFailedListed] = new("Bildirimler alınırken bir hata oluştu.", "Something went wrong while loading the notifications."),
            [Messages.NotificationNotFound] = new("Bildirim bulunamadı.", "Notification not found."),
            [Messages.NotificationRead] = new("Bildirim okundu olarak işaretlendi.", "Notification marked as read."),

            // Audit log and reports
            [Messages.AuditLogsListed] = new("Kayıtlar başarılı bir şekilde listelendi.", "Entries listed."),
            [Messages.AuditLogsFailedListed] = new("Kayıtlar listelenirken bir hata oluştu.", "Something went wrong while listing the entries."),
            [Messages.ReportGenerated] = new("Rapor başarılı bir şekilde oluşturuldu.", "Report generated."),
            [Messages.ReportFailed] = new("Rapor oluşturulurken bir hata oluştu.", "Something went wrong while generating the report."),
            // Dashboards
            [Messages.DashboardGenerated] = new("Pano verisi hazırlandı.", "Dashboard ready."),
            [Messages.DashboardFailed] = new("Pano verisi hazırlanırken bir hata oluştu.", "Something went wrong while preparing the dashboard."),
            [Messages.DashboardScopeInvalid] = new("Geçersiz görünüm. me, team, department veya company olmalıdır.", "Unknown view. Use me, team, department or company."),
            [Messages.DashboardBreakdownInvalid] = new("Geçersiz kırılım. department veya user olmalıdır.", "Unknown breakdown. Use department or user."),
            [Messages.DashboardDepartmentRequired] = new("Bir departman seçilmelidir.", "Choose a department."),
            [Messages.DashboardUnassignedDepartment] = new("Departmansız", "No department"),

            // The exported CSV
            [Messages.CsvPeriod] = new("Dönem", "Period"),
            [Messages.CsvStart] = new("Başlangıç", "Start"),
            [Messages.CsvEnd] = new("Bitiş", "End"),
            [Messages.CsvDepartment] = new("Departman", "Department"),
            [Messages.CsvPeople] = new("Kişi", "People"),
            [Messages.CsvObjectives] = new("Hedef", "Objectives"),
            [Messages.CsvCompleted] = new("Tamamlanan", "Completed"),
            [Messages.CsvAtRisk] = new("Riskli", "At risk"),
            [Messages.CsvCancelled] = new("Vazgeçilen", "Cancelled"),
            [Messages.CsvAverageProgress] = new("Ortalama İlerleme (%)", "Average progress (%)"),
            [Messages.CsvTotal] = new("TOPLAM", "TOTAL"),

            // Departments
            [Messages.DepartmentAdded] = new("Departman başarılı bir şekilde kaydedildi.", "Department saved."),
            [Messages.DepartmentsListed] = new("Departmanlar başarılı bir şekilde listelendi.", "Departments listed."),
            [Messages.DepartmentListed] = new("Departman başarılı bir şekilde listelendi.", "Department listed."),
            [Messages.DepartmentDeleted] = new("Departman başarılı bir şekilde silindi.", "Department deleted."),
            [Messages.DepartmentUpdated] = new("Departman başarılı bir şekilde güncellendi.", "Department updated."),
            [Messages.DepartmentNotFound] = new("Departman bulunamadı", "Department not found"),
            [Messages.DepartmentManagerSet] = new("{0} departmanının yöneticisi artık {1}.", "{1} now runs {0}."),
            [Messages.DepartmentManagerSetNeedsRole] = new(
                "{0} departmanının yöneticisi artık {1}. Departman hedefi açabilmesi için Manager rolü de verin.",
                "{1} now runs {0}. Give them the Manager role too, so they can set the department's objectives."),
            [Messages.DepartmentManagerCleared] = new("{0} departmanının yöneticisi kaldırıldı.", "{0} no longer has a manager."),
            [Messages.DepartmentManagerInvalid] = new(
                "Yönetici, bu şirketin aktif bir kullanıcısı olmalıdır.",
                "The manager must be an active user of this company."),
            [Messages.DepartmentIdFetched] = new("Departman ID başarıyla alındı.", "Department id retrieved."),
            [Messages.DepartmentHasActiveUsers] = new(
                "Bu departmanda {0} aktif kullanıcı var. Önce kullanıcıları başka departmana taşıyın.",
                "This department still has {0} active user(s). Move them to another department first."),

            // Periods
            [Messages.PeriodsListed] = new("Dönemler başarılı bir şekilde listelendi.", "Periods listed."),
            [Messages.PeriodsFailedListed] = new("Dönemler listelenirken bir hata oluştu.", "Something went wrong while listing the periods."),
            [Messages.PeriodAdded] = new("Dönem başarılı bir şekilde kaydedildi.", "Period saved."),
            [Messages.PeriodFailedAdded] = new("Dönem eklenirken bir hata oluştu.", "Something went wrong while adding the period."),
            [Messages.PeriodUpdated] = new("Dönem başarılı bir şekilde güncellendi.", "Period updated."),
            [Messages.PeriodFailedUpdated] = new("Dönem güncellenirken bir hata oluştu.", "Something went wrong while updating the period."),
            [Messages.PeriodDeleted] = new("Dönem başarılı bir şekilde silindi.", "Period deleted."),
            [Messages.PeriodFailedDeleted] = new("Dönem silinirken bir hata oluştu.", "Something went wrong while deleting the period."),
            [Messages.PeriodNotFound] = new("Dönem bulunamadı.", "Period not found."),
            [Messages.PeriodNameTaken] = new("Bu isimde bir dönem zaten var.", "A period with this name already exists."),
            [Messages.PeriodDatesInvalid] = new("Bitiş tarihi başlangıç tarihinden sonra olmalıdır.", "The end date has to come after the start date."),
            [Messages.PeriodCurrentNotFound] = new("Tanımlı bir aktif dönem yok.", "There is no current period."),
            [Messages.PeriodCurrentChanged] = new("Aktif dönem güncellendi.", "Current period changed."),
            [Messages.PeriodCurrentNotDeletable] = new("Aktif dönem silinemez. Önce başka bir dönemi aktif yapın.", "The current period cannot be deleted. Make another one current first."),
            [Messages.PeriodClosed] = new("Dönem kapatıldı.", "Period closed."),
            [Messages.PeriodReopened] = new("Dönem yeniden açıldı.", "Period reopened."),
            [Messages.PeriodCurrentNotClosable] = new("Aktif dönem kapatılamaz. Önce başka bir dönemi aktif yapın.", "The current period cannot be closed. Make another one current first."),
            [Messages.PeriodIsClosed] = new("Bu dönem kapatıldı; içindeki hedefler değiştirilemez.", "This period is closed; the objectives in it cannot be changed."),

            // Users
            [Messages.UserAdded] = new("Kullanıcı başarılı bir şekilde kaydedildi.", "User saved."),
            [Messages.UserAddedFailed] = new("Kullanıcı eklenirken bir hata gerçekleşti.", "Something went wrong while adding the user."),
            [Messages.UsersListed] = new("Kullanıcılar başarılı bir şekilde listelendi.", "Users listed."),
            [Messages.UserListed] = new("Kullanıcı başarılı bir şekilde listelendi.", "User listed."),
            [Messages.UserListedFailed] = new("Kullanıcı listelenirken bir hata gerçekleşti.", "Something went wrong while listing the user."),
            [Messages.UserDeactivated] = new("Kullanıcının durumu güncellendi.", "The user's status is updated."),
            [Messages.UserDeactivationFailed] = new("Kullanıcının durumu güncellenirken bir hata gerçekleşti.", "Something went wrong while updating the user's status."),
            [Messages.UserUpdated] = new("Kullanıcı başarılı bir şekilde güncellendi.", "User updated."),
            [Messages.UserUpdatedFailed] = new("Kullanıcı güncellenirken bir hata gerçekleşti.", "Something went wrong while updating the user."),

            [Messages.StatusesListed] = new("Statüler başarılı bir şekilde listelendi.", "Statuses listed."),

            // Company objectives
            [Messages.CompanyObjectiveSuccessAdded] = new("Şirket hedefi başarılı bir şekilde kaydedildi.", "Company objective saved."),
            [Messages.CompanyObjectiveFailedAdded] = new("Şirket hedefi eklenirken bir hatayla karşılaşıldı.", "Something went wrong while adding the company objective."),
            [Messages.CompanyObjectivesListed] = new("Şirket hedefi başarılı bir şekilde listelendi.", "Company objectives listed."),
            [Messages.CompanyObjectivesFailedListed] = new("Şirket hedefi listelenirken bir hatayla karşılaşıldı.", "Something went wrong while listing the company objectives."),
            [Messages.CompanyObjectiveSuccessDeleted] = new("Şirket hedefi başarılı bir şekilde silindi.", "Company objective deleted."),
            [Messages.CompanyObjectiveFailedDeleted] = new("Şirket hedefi silinirken bir hatayla karşılaşıldı.", "Something went wrong while deleting the company objective."),
            [Messages.CompanyObjectiveSuccessUpdated] = new("Şirket hedefi başarılı bir şekilde güncellendi.", "Company objective updated."),
            [Messages.CompanyObjectiveFailedUpdated] = new("Şirket hedefi güncellenirken bir hatayla karşılaşıldı.", "Something went wrong while updating the company objective."),
            [Messages.CompanyObjectiveNotFound] = new("Şirket hedefi bulunamadı.", "Company objective not found."),
            [Messages.CompanyObjectiveInOtherPeriod] = new(
                "Departman hedefi yalnızca kendi dönemindeki bir şirket hedefine bağlanabilir.",
                "A department objective can only be linked to a company objective in its own period."),

            // Key results
            [Messages.KeyResultSuccessAdded] = new("Key Result başarılı bir şekilde kaydedildi.", "Key result saved."),
            [Messages.KeyResultFailedAdded] = new("Key Result eklenirken bir hatayla karşılaşıldı.", "Something went wrong while adding the key result."),
            [Messages.KeyResultListed] = new("Key Result başarılı bir şekilde listelendi.", "Key results listed."),
            [Messages.KeyResultFailedListed] = new("Key Result listelenirken bir hatayla karşılaşıldı.", "Something went wrong while listing the key results."),
            [Messages.KeyResultSuccessDeleted] = new("Key Result başarılı bir şekilde silindi.", "Key result deleted."),
            [Messages.KeyResultFailedDeleted] = new("Key Result silinirken bir hatayla karşılaşıldı.", "Something went wrong while deleting the key result."),
            [Messages.KeyResultSuccessUpdated] = new("Key Result başarılı bir şekilde güncellendi.", "Key result updated."),
            [Messages.KeyResultFailedUpdated] = new("Key Result güncellenirken bir hatayla karşılaşıldı.", "Something went wrong while updating the key result."),
            [Messages.KeyResultNotFound] = new("Key Result bulunamadı.", "Key result not found."),
            [Messages.KeyResultProgressDerived] = new(
                "Bu Key Result'ın ilerlemesi, onu üstlenen kişilerin hedeflerinden hesaplanıyor; elle değiştirilemez.",
                "This key result's progress comes from the objectives of the people who took it on, so it cannot be set by hand."),
            [Messages.KeyResultProgressMoved] = new("İlerleme %{0} değerinden %{1} değerine güncellendi.", "Progress updated from {0}% to {1}%."),

            [Messages.KeyResultMeasureChanged] = new(
                "Ölçüm değiştirildi; ilerleme %{0} değerinden %{1} değerine yeniden hesaplandı.",
                "The measure was changed; progress was recalculated from {0}% to {1}%."),
            [Messages.KeyResultNeedsValue] = new(
                "Bu Key Result ölçülen bir değerle takip ediliyor; yüzde yerine güncel değeri girin.",
                "This key result is measured; enter its current value instead of a percentage."),
            [Messages.KeyResultNotMeasured] = new(
                "Bu Key Result yüzdeyle takip ediliyor; değer yerine ilerlemeyi girin.",
                "This key result is tracked as a percentage; enter its progress instead of a value."),

            [Messages.DemoUnavailable] = new(
                "Demo hesapları bu kurulumda açık değil.",
                "The demo accounts are not available here."),

            // Objectives
            [Messages.ObjectiveAddedRole] = new(
                "Bu hedefi ekleyebilmeniz için departman yöneticisi olmanız gerekiyor.",
                "Only a department manager can file this objective."),
            [Messages.ObjectiveAddedSuccess] = new("Hedef başarıyla eklendi.", "Objective added."),
            [Messages.ObjectiveAddedFailed] = new("Hedef eklenirken bir hata oluştu.", "Something went wrong while adding the objective."),
            [Messages.ObjectiveDeletedSuccess] = new("Hedef başarıyla silindi.", "Objective deleted."),
            [Messages.ObjectiveDeletedFailed] = new("Hedef silinirken bir hata oluştu.", "Something went wrong while deleting the objective."),
            [Messages.ObjectiveListedFailed] = new("Hedef listelenirken bir hata oluştu.", "Something went wrong while listing the objective."),
            [Messages.ObjectiveListedSuccess] = new("Hedef başarılı bir şekilde listelendi.", "Objective listed."),
            [Messages.ObjectiveUpdatedSuccess] = new("Hedef başarıyla güncellendi.", "Objective updated."),
            [Messages.ObjectiveUpdatedFailed] = new("Hedef güncellenirken bir hata oluştu.", "Something went wrong while updating the objective."),
            [Messages.ObjectiveNotFound] = new("Hedef bulunamadı.", "Objective not found."),
            [Messages.ObjectivesListedSuccess] = new("Hedefler başarılı bir şekilde listelendi.", "Objectives listed."),
            [Messages.ObjectivesListedFailed] = new("Hedefler listelenirken bir hata oluştu.", "Something went wrong while listing the objectives."),
            [Messages.ObjectivesCarriedOver] = new("Hedefler yeni döneme taşındı.", "The objectives were carried over to the new period."),
            [Messages.ObjectivesCarryOverFailed] = new("Hedefler taşınırken bir hata oluştu.", "Something went wrong while carrying the objectives over."),
            [Messages.CarryOverSamePeriod] = new("Kaynak ve hedef dönem aynı olamaz.", "The source and the target period cannot be the same."),

            // Suggestions
            [Messages.SuggestionSuccess] = new("İşlem başarıyla gerçekleşti.", "Done."),
            [Messages.SuggestionNotFound] = new("İşlem bulunamadı.", "That suggestion was not found."),
            [Messages.SuggestionError] = new("İşlem gerçekleşirken bir hata oluştu.", "Something went wrong."),
            [Messages.SuggestionNotYourKeyResult] = new(
                "Yalnızca kendi key result'ınızı önerebilirsiniz.",
                "You can only suggest a key result of your own."),
            [Messages.SuggestionNoReceivers] = new(
                "Öneri kendiniz dışında en az bir kişiye gönderilmelidir.",
                "A suggestion has to go to at least one person other than yourself."),
            [Messages.SuggestionAlreadyAccepted] = new("Bu öneri zaten kabul edildi.", "This suggestion was already accepted."),

            // Objective history
            [Messages.OkrObjectiveTransactionSuccess] = new("Başarıyla kaydedildi.", "Saved."),
            [Messages.OkrObjectiveTransactionFailed] = new("Bir hata oluştu.", "Something went wrong."),
            [Messages.OkrObjectiveTransactionNotFound] = new("İşlem bulunamadı.", "That entry was not found."),

            // Managers
            [Messages.ManagerNotFound] = new("Kullanıcıya ait yönetici bulunamadı.", "This user has no manager."),
            [Messages.ManagerInformationRetrievedSuccessfully] = new("Yönetici bilgileri başarıyla alındı.", "Manager details retrieved."),
            [Messages.ErrorRetrievingManager] = new("Kullanıcı yöneticisi alınırken bir hata oluştu.", "Something went wrong while loading the user's manager."),

            // Roles
            [Messages.RoleNotFound] = new("Rol bulunamadı.", "Role not found."),
            [Messages.RoleUpdateFailed] = new("Rol güncelleme işlemi başarısız oldu.", "Updating the role failed."),
            [Messages.RoleUpdateSuccess] = new("Rol başarıyla güncellendi.", "Role updated."),
            [Messages.UserRoleNotFound] = new("Kullanıcıya ait rol bulunamadı.", "This user has no role."),
            [Messages.RolesListed] = new("Roller başarılı bir şekilde listelendi.", "Roles listed."),
            [Messages.SystemRoleNotDeletable] = new("{0} sistem rolü silinemez.", "{0} is a system role and cannot be deleted."),

            // Key result history
            [Messages.KeyResultTransactionSuccessAdded] = new("Key Result işlemi başarılı bir şekilde kaydedildi.", "Key result entry saved."),
            [Messages.KeyResultTransactionFailedAdded] = new("Key Result işlemi eklenirken bir hatayla karşılaşıldı.", "Something went wrong while adding the key result entry."),
            [Messages.KeyResultTransactionsListed] = new("Key Result geçmişi başarılı bir şekilde listelendi.", "Key result history listed."),
            [Messages.KeyResultTransactionsFailedListed] = new("Key Result geçmişi listelenirken bir hatayla karşılaşıldı.", "Something went wrong while listing the key result history."),

            // Said in one place each
            [Messages.DepartmentAddFailed] = new("Bir hata oluştu.", "Something went wrong."),
            [Messages.DepartmentUpdateFailed] = new("Güncelleme sırasında bir hata oluştu.", "Something went wrong while updating."),
            [Messages.DepartmentDeleteFailed] = new("Departman silinirken bir hata oluştu.", "Something went wrong while deleting the department."),
            [Messages.RoleDeactivatedInsteadOfDeleted] = new(
                "Role atanmış kullanıcılar olduğu için rol pasife alındı.",
                "The role has users, so it was deactivated instead of deleted."),
            [Messages.RoleHardDeleted] = new(
                "Role atanmış kullanıcı olmadığı için rol tamamen silindi.",
                "The role had no users, so it was deleted outright."),
            [Messages.RoleCreated] = new("Rol başarıyla oluşturuldu.", "Role created."),
            [Messages.RoleAssigned] = new("Rol başarıyla atandı.", "Role assigned."),
            [Messages.RoleAssignFailed] = new("Rol atanırken bir hata oluştu.", "Something went wrong while assigning the role."),
            [Messages.RoleAlreadyAssigned] = new("Kullanıcı zaten bu role sahip.", "The user already has this role."),
            [Messages.RoleRemoved] = new("Rol başarıyla kaldırıldı.", "Role removed."),
            [Messages.RoleRemoveFailed] = new("Rol kaldırılırken bir hata oluştu.", "Something went wrong while removing the role."),
            [Messages.RoleNotAssigned] = new("Kullanıcının bu rolü yok.", "The user does not have this role."),
            [Messages.AccountInactive] = new("Kullanıcı hesabı aktif değil.", "This account is not active."),
            [Messages.UnexpectedError] = new("Bir hata oluştu. Lütfen daha sonra tekrar deneyin.", "Something went wrong. Please try again later."),
            [Messages.StatusesFailedListed] = new("Bir hata oluştu.", "Something went wrong."),
            [Messages.SuggestionReceiversMissing] = new("Öneride alıcı bilgisi eksik.", "The suggestion has no receivers."),
            [Messages.EmailAlreadyRegistered] = new("Bu e-posta adresi zaten kayıtlı.", "This e-mail address is already registered."),
            [Messages.EmailTakenByAnotherUser] = new(
                "Bu e-posta adresi başka bir kullanıcı tarafından kullanılıyor.",
                "Another user already has this e-mail address."),
            [Messages.UserDeleted] = new("Kullanıcı başarıyla silindi.", "User deleted."),
            [Messages.UserDeleteFailed] = new("Kullanıcı silinirken bir hata oluştu.", "Something went wrong while deleting the user."),

            // The action column of the audit log
            [AuditMessages.ActionUserCreated] = new("Kullanıcı oluşturuldu", "User created"),
            [AuditMessages.ActionUserUpdated] = new("Kullanıcı güncellendi", "User updated"),
            [AuditMessages.ActionUserDeactivated] = new("Kullanıcı pasife alındı", "User deactivated"),
            [AuditMessages.ActionUserReactivated] = new("Kullanıcı aktifleştirildi", "User reactivated"),
            [AuditMessages.ActionUserDeleted] = new("Kullanıcı silindi", "User deleted"),
            [AuditMessages.ActionRoleAssigned] = new("Rol atandı", "Role assigned"),
            [AuditMessages.ActionRoleRemoved] = new("Rol kaldırıldı", "Role removed"),
            [AuditMessages.ActionRoleCreated] = new("Rol oluşturuldu", "Role created"),
            [AuditMessages.ActionRoleUpdated] = new("Rol güncellendi", "Role updated"),
            [AuditMessages.ActionRoleDeleted] = new("Rol silindi", "Role deleted"),
            [AuditMessages.ActionObjectiveDeleted] = new("Hedef silindi", "Objective deleted"),
            [AuditMessages.ActionCompanyObjectiveDeleted] = new("Şirket hedefi silindi", "Company objective deleted"),
            [AuditMessages.ActionKeyResultDeleted] = new("Key result silindi", "Key result deleted"),
            [AuditMessages.ActionPeriodCurrentChanged] = new("Aktif dönem değişti", "Current period changed"),
            [AuditMessages.ActionPeriodDeleted] = new("Dönem silindi", "Period deleted"),
            [AuditMessages.ActionObjectivesCarriedOver] = new("Hedefler döneme taşındı", "Objectives carried over"),
            [AuditMessages.ActionPeriodClosed] = new("Dönem kapatıldı", "Period closed"),
            [AuditMessages.ActionPeriodReopened] = new("Dönem yeniden açıldı", "Period reopened"),
            [AuditMessages.ActionPasswordChanged] = new("Şifre değiştirildi", "Password changed"),
            [AuditMessages.ActionPasswordReset] = new("Şifre sıfırlandı", "Password reset"),
            [AuditMessages.ActionDepartmentManagerChanged] = new("Departman yöneticisi değişti", "Department manager changed"),
            [AuditMessages.ActionPasswordResetByEmail] = new("Şifre e-postayla sıfırlandı", "Password reset by e-mail"),

            // What happened, in one line
            [AuditMessages.SummaryUserCreated] = new("Kullanıcı oluşturuldu: {0} ({1})", "User created: {0} ({1})"),
            [AuditMessages.SummaryUserUpdated] = new("Kullanıcı güncellendi: {0} ({1})", "User updated: {0} ({1})"),
            [AuditMessages.SummaryUserDeactivated] = new("Kullanıcı pasife alındı: {0}", "User deactivated: {0}"),
            [AuditMessages.SummaryUserReactivated] = new("Kullanıcı aktifleştirildi: {0}", "User reactivated: {0}"),
            [AuditMessages.SummaryUserDeleted] = new("Kullanıcı silindi: {0} ({1})", "User deleted: {0} ({1})"),
            [AuditMessages.SummaryRoleAssigned] = new("{0} kullanıcısına {1} numaralı rol atandı.", "Role {1} assigned to {0}."),
            [AuditMessages.SummaryRoleRemoved] = new("{0} numaralı kullanıcıdan {1} numaralı rol kaldırıldı.", "Role {1} removed from user {0}."),
            [AuditMessages.SummaryRoleCreated] = new("Rol oluşturuldu: {0}", "Role created: {0}"),
            [AuditMessages.SummaryRoleUpdated] = new("Rol güncellendi: {0}", "Role updated: {0}"),
            [AuditMessages.SummaryObjectiveDeleted] = new("Hedef silindi: {0}", "Objective deleted: {0}"),
            [AuditMessages.SummaryCompanyObjectiveDeleted] = new("Şirket hedefi silindi: {0}", "Company objective deleted: {0}"),
            [AuditMessages.SummaryKeyResultDeleted] = new("Key result silindi: {0}", "Key result deleted: {0}"),
            [AuditMessages.SummaryPeriodCurrentChanged] = new("Aktif dönem değiştirildi: {0}", "Current period changed to {0}"),
            [AuditMessages.SummaryPeriodClosed] = new("Dönem kapatıldı: {0}", "Period closed: {0}"),
            [AuditMessages.SummaryPeriodReopened] = new("Dönem yeniden açıldı: {0}", "Period reopened: {0}"),
            [AuditMessages.SummaryPeriodDeleted] = new("Dönem silindi: {0}", "Period deleted: {0}"),
            [AuditMessages.SummaryObjectivesCarriedOver] = new(
                "{0} hedef {1} dönemine taşındı.",
                "{0} objective(s) carried over to {1}."),
            [AuditMessages.SummaryCompanyObjectivesCarriedOver] = new(
                "{0} şirket hedefi {1} dönemine taşındı.",
                "{0} company objective(s) carried over to {1}."),
            [AuditMessages.SummaryPasswordChanged] = new("Şifre değiştirildi: {0}", "Password changed: {0}"),
            [AuditMessages.SummaryPasswordReset] = new("Şifre sıfırlandı: {0}", "Password reset: {0}"),
            [AuditMessages.SummaryDepartmentManagerSet] = new("{0} departmanının yöneticisi: {1}", "{0} is now run by {1}"),
            [AuditMessages.SummaryDepartmentManagerCleared] = new("{0} departmanının yöneticisi kaldırıldı", "{0} no longer has a manager"),
            [AuditMessages.SummaryPasswordResetByEmail] = new("Şifre e-postadaki bağlantıyla sıfırlandı: {0}", "Password reset with the e-mailed link: {0}"),

            // What lands in the notification box
            [AuditMessages.NotificationSuggestionReceived] = new(
                "Size yeni bir OKR önerisi geldi: {0}",
                "You have a new OKR suggestion: {0}"),
            [AuditMessages.NotificationSuggestionApproved] = new(
                "\"{0}\" önerinizi kabul ettiler.",
                "Your suggestion \"{0}\" was accepted."),
            [AuditMessages.NotificationSuggestionDeclined] = new(
                "\"{0}\" önerinizi reddettiler.",
                "Your suggestion \"{0}\" was declined."),
            [AuditMessages.NotificationKeyResultDueSoon] = new(
                "\"{0}\" key result'ının hedef tarihi yaklaşıyor ({1:dd.MM.yyyy}).",
                "The target date of \"{0}\" is coming up ({1:dd MMM yyyy})."),

            // What a refused field says
            [ValidationMessages.CompanyObjectiveIdPositive] = new(
                "Şirket hedefi ID'si 0'dan büyük olmalıdır.",
                "The company objective id has to be greater than 0."),
            [ValidationMessages.ContentMax1000] = new(
                "İçerik en fazla 1000 karakter olabilir.",
                "The note can be at most 1000 characters."),
            [ValidationMessages.ContentMax500] = new(
                "İçerik en fazla 500 karakter olabilir.",
                "The note can be at most 500 characters."),
            [ValidationMessages.ContentRequired] = new(
                "İçerik zorunludur.",
                "The note is required."),
            [ValidationMessages.CreatedUserIdPositive] = new(
                "Oluşturan kullanıcı ID'si 0'dan büyük olmalıdır.",
                "The id of the creating user has to be greater than 0."),
            [ValidationMessages.CurrentPasswordRequired] = new(
                "Mevcut şifre boş girilemez.",
                "Your current password cannot be empty."),
            [ValidationMessages.EmailInvalid] = new(
                "Geçersiz e-posta adresi.",
                "That e-mail address is not valid."),
            [ValidationMessages.EmailRequired] = new(
                "E-posta adresi boş girilemez.",
                "The e-mail address cannot be empty."),
            [ValidationMessages.EndDateAfterStart] = new(
                "Bitiş tarihi başlangıç tarihinden sonra olmalıdır.",
                "The end date has to come after the start date."),
            [ValidationMessages.EndDateRequired] = new(
                "Bitiş tarihi boş girilemez.",
                "The end date cannot be empty."),
            [ValidationMessages.KeyResultIdRequired] = new(
                "Key result ID'si 0'dan büyük olmalıdır.",
                "The key result id has to be greater than 0."),
            [ValidationMessages.NameLength] = new(
                "Ad, 2 ile 100 karakter arasında olmalıdır.",
                "Name has to be between 2 and 100 characters."),
            [ValidationMessages.PersonNameRequired] = new(
                "Ad ve soyad boş olamaz.",
                "First and last name cannot be empty."),
            [ValidationMessages.PersonNameMaxLength] = new(
                "Ad ve soyad en fazla 100'er karakter olabilir.",
                "First and last name can be at most 100 characters each."),
            [ValidationMessages.EmailMaxLength] = new(
                "E-posta adresi en fazla 256 karakter olabilir.",
                "The e-mail address can be at most 256 characters."),
            [ValidationMessages.PasswordMinLength] = new(
                "Şifre en az 8 karakter olmalıdır.",
                "The password has to be at least 8 characters."),
            [ValidationMessages.NameRequired] = new(
                "Ad boş olamaz.",
                "Name cannot be empty."),
            [ValidationMessages.NewPasswordMinLength] = new(
                "Yeni şifre en az 8 karakter olmalıdır.",
                "The new password has to be at least 8 characters."),
            [ValidationMessages.NewPasswordMustDiffer] = new(
                "Yeni şifre mevcut şifreden farklı olmalıdır.",
                "The new password has to differ from the current one."),
            [ValidationMessages.ResetTokenRequired] = new(
                "Sıfırlama bağlantısı eksik.",
                "The reset link is missing."),
            [ValidationMessages.NewPasswordRequired] = new(
                "Yeni şifre boş girilemez.",
                "The new password cannot be empty."),
            [ValidationMessages.ObjectiveIdPositive] = new(
                "Hedef ID'si 0'dan büyük olmalıdır.",
                "The objective id has to be greater than 0."),
            [ValidationMessages.PasswordRequired] = new(
                "Şifre boş girilemez.",
                "The password cannot be empty."),
            [ValidationMessages.PeriodNameMaxLength] = new(
                "Dönem adı en fazla 50 karakter olabilir.",
                "The period name can be at most 50 characters."),
            [ValidationMessages.PeriodNameRequired] = new(
                "Dönem adı boş girilemez.",
                "The period name cannot be empty."),
            [ValidationMessages.PeriodsMustDiffer] = new(
                "Kaynak ve hedef dönem aynı olamaz.",
                "The source and the target period cannot be the same."),
            [ValidationMessages.MeasureTargetEqualsStart] = new(
                "Hedef değer başlangıç değerinden farklı olmalıdır.",
                "The target value has to differ from the starting value."),
            [ValidationMessages.MeasureTargetRequired] = new(
                "Ölçülen bir Key Result için hedef değer girilmelidir.",
                "A measured key result needs a target value."),
            [ValidationMessages.MeasureValueRange] = new(
                "Değer en fazla 12 tam ve 4 ondalık basamak içerebilir.",
                "A value may have up to 12 digits before the decimal point and 4 after it."),
            [ValidationMessages.UnitMaxLength] = new(
                "Birim en fazla 20 karakter olabilir.",
                "The unit can be at most 20 characters."),
            [ValidationMessages.ProgressRange] = new(
                "İlerleme 0 ile 100 arasında olmalıdır.",
                "Progress has to be between 0 and 100."),
            [ValidationMessages.ReceiverIdsPositive] = new(
                "Her alıcı ID'si 0'dan büyük olmalıdır.",
                "Every receiver id has to be greater than 0."),
            [ValidationMessages.ReceiversRequired] = new(
                "Alıcı listesi boş olamaz.",
                "The list of receivers cannot be empty."),
            [ValidationMessages.RoleIdPositive] = new(
                "Rol ID'si 0'dan büyük olmalıdır.",
                "The role id has to be greater than 0."),
            [ValidationMessages.SenderIdPositive] = new(
                "Gönderen ID'si 0'dan büyük olmalıdır.",
                "The sender id has to be greater than 0."),
            [ValidationMessages.SourcePeriodRequired] = new(
                "Kaynak dönem seçilmelidir.",
                "A source period has to be chosen."),
            [ValidationMessages.StartDateRequired] = new(
                "Başlangıç tarihi boş girilemez.",
                "The start date cannot be empty."),
            [ValidationMessages.StatusIdPositive] = new(
                "Durum ID'si 0'dan büyük olmalıdır.",
                "The status id has to be greater than 0."),
            [ValidationMessages.StatusInvalid] = new(
                "Geçersiz durum.",
                "That status is not valid."),
            [ValidationMessages.StatusValueInvalid] = new(
                "Geçersiz durum değeri.",
                "That status value is not valid."),
            [ValidationMessages.TargetDateInFuture] = new(
                "Hedef tarih gelecekte olmalıdır.",
                "The target date has to be in the future."),
            [ValidationMessages.TargetPeriodRequired] = new(
                "Hedef dönem seçilmelidir.",
                "A target period has to be chosen."),
            [ValidationMessages.TargetRateRange] = new(
                "Bitiş oranı 0 ile 100 arasında olmalıdır.",
                "The target rate has to be between 0 and 100."),
            [ValidationMessages.TargetRateRequired] = new(
                "Bitiş oranı zorunludur.",
                "The target rate is required."),
            [ValidationMessages.TitleLengthFrom3] = new(
                "Başlık 3 ile 300 karakter arasında olmalıdır.",
                "Title has to be between 3 and 300 characters."),
            [ValidationMessages.TitleMaxLength] = new(
                "Başlık en fazla 300 karakter olabilir.",
                "The title can be at most 300 characters."),
            [ValidationMessages.TitleRequired] = new(
                "Başlık boş olamaz.",
                "Title cannot be empty."),
            [ValidationMessages.UpdatedUserIdRequired] = new(
                "Güncellenen kullanıcı kimliği zorunludur.",
                "The id of the user being updated is required."),
            [ValidationMessages.WeightAtMost100] = new(
                "Ağırlık 100'den küçük veya eşit olmalıdır.",
                "Weight has to be 100 or less."),
            [ValidationMessages.WeightPositive] = new(
                "Ağırlık 0'dan büyük olmalıdır.",
                "Weight has to be greater than 0."),
            [ValidationMessages.WeightRange] = new(
                "Ağırlık 1 ile 100 arasında olmalıdır.",
                "Weight has to be between 1 and 100.")
        };
    }
}
