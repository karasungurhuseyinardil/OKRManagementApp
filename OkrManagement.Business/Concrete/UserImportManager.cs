using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using ClosedXML.Excel;
using Microsoft.Extensions.Logging;
using OkrManagement.Business.Abstract;
using OkrManagement.Business.Constants;
using OkrManagement.Common.Enum;
using OkrManagement.Common.Security;
using OkrManagement.Core.Abstractions;
using OkrManagement.Core.Localization;
using OkrManagement.Core.Utilities;
using OkrManagement.Core.Utilities.Results;
using OkrManagement.DataAccess.Abstract;
using OkrManagement.Entity.Concrete;
using OkrManagement.ViewModel.User;

namespace OkrManagement.Business.Concrete
{
    public class UserImportManager : IUserImportService
    {
        /// <summary>The most rows one file may carry.</summary>
        public const int MaxRows = 500;

        private const int NameMaxLength = 100;
        private const int EmailMaxLength = 256;
        private const string SheetName = "Kullanıcılar";
        private const string ListsSheetName = "Listeler";

        private enum Field { FirstName, LastName, Email, Department, ManagerEmail, Role, StartDate, HeadsDepartment }

        /// <summary>Headings, Turkish then English. Matching ignores case, Turkish letters, spaces, dashes and "*".</summary>
        private static readonly (Field Field, string Turkish, string English, bool Required, string[] Aliases)[] Columns =
        [
            (Field.FirstName, "Ad", "First name", true, ["ad", "adi", "isim", "firstname", "name"]),
            (Field.LastName, "Soyad", "Last name", true, ["soyad", "soyadi", "lastname", "surname"]),
            (Field.Email, "E-posta", "E-mail", true, ["eposta", "epostaadresi", "email", "emailaddress", "mail"]),
            (Field.Department, "Departman", "Department", false, ["departman", "department", "birim"]),
            (Field.ManagerEmail, "Yönetici e-postası", "Manager e-mail", false,
                ["yoneticieposta", "yoneticiepostasi", "yonetici", "manageremail", "manager"]),
            (Field.Role, "Rol", "Role", false, ["rol", "role"]),
            (Field.StartDate, "İşe başlama tarihi", "Start date", false,
                ["isebaslamatarihi", "isebaslama", "baslamatarihi", "startdate", "startworkdate"]),
            (Field.HeadsDepartment, "Departmanı yönetir", "Runs the department", false,
                ["departmaniyonetir", "departmanyoneticisi", "departmanbaskani", "birimyoneticisi",
                 "runsthedepartment", "runsdepartment", "departmenthead", "departmentmanager", "headofdepartment"]),
        ];

        private static readonly HashSet<string> Yes = ["evet", "e", "yes", "y", "x", "1", "true", "dogru"];
        private static readonly HashSet<string> No = ["hayir", "h", "no", "n", "0", "false", "yanlis"];

        /// <summary>Turkish names people may write for the built-in roles.</summary>
        private static readonly string[] DateFormats =
            ["dd.MM.yyyy", "d.M.yyyy", "yyyy-MM-dd", "dd/MM/yyyy", "d/M/yyyy"];

        private static readonly Dictionary<string, string> RoleAliases = new()
        {
            ["yonetici"] = AppRoles.Manager,
            ["mudur"] = AppRoles.Manager,
            ["kullanici"] = AppRoles.User,
            ["calisan"] = AppRoles.User,
            ["personel"] = AppRoles.User,
        };

        private readonly IUserDal _userDal;
        private readonly IUserRoleDal _userRoleDal;
        private readonly IRoleDal _roleDal;
        private readonly IDepartmentDal _departmentDal;
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICompanyScope _companyScope;
        private readonly ICurrentUserService _currentUser;
        private readonly IAuditLogService _auditLog;
        private readonly IInviteService _invites;
        private readonly IMessageLocalizer _localizer;
        private readonly ILanguageContext _language;
        private readonly ILogger<UserImportManager> _logger;

        public UserImportManager(
            IUserDal userDal,
            IUserRoleDal userRoleDal,
            IRoleDal roleDal,
            IDepartmentDal departmentDal,
            IUnitOfWork unitOfWork,
            ICompanyScope companyScope,
            ICurrentUserService currentUser,
            IAuditLogService auditLog,
            IInviteService invites,
            IMessageLocalizer localizer,
            ILanguageContext language,
            ILogger<UserImportManager> logger)
        {
            _userDal = userDal;
            _userRoleDal = userRoleDal;
            _roleDal = roleDal;
            _departmentDal = departmentDal;
            _unitOfWork = unitOfWork;
            _companyScope = companyScope;
            _currentUser = currentUser;
            _auditLog = auditLog;
            _invites = invites;
            _localizer = localizer;
            _language = language;
            _logger = logger;
        }

        private bool English => _language.Language == AppLanguage.English;

        private int CompanyId => _companyScope.CurrentCompanyId ?? Company.DefaultCompanyId;

        private bool CanChooseDepartmentManagers() =>
            _currentUser.IsInRole(AppRoles.Admin) ||
            _currentUser.HasPermission(AppPermissions.For(AppPermissions.Departments, AppPermissions.Edit));

        private bool CanGrantRoles() =>
            _currentUser.IsInRole(AppRoles.Admin) ||
            _currentUser.HasPermission(AppPermissions.For(AppPermissions.Users, AppPermissions.Delete));

        public async Task<IDataResult<byte[]>> BuildTemplateAsync()
        {
            try
            {
                var companyId = CompanyId;
                var departments = (await _departmentDal.GetAllAsync(d => d.CompanyId == companyId))
                    .Select(d => d.Name).OrderBy(n => n, StringComparer.CurrentCulture).ToList();
                var roles = (await _roleDal.GetAllAsync())
                    .Where(r => CanGrantRoles() ? r.Name != AppRoles.Admin : r.Name == AppRoles.User)
                    .Select(r => r.Name).OrderBy(n => n).ToList();

                using var workbook = new XLWorkbook();
                var sheet = workbook.Worksheets.Add(English ? "Users" : SheetName);

                for (var i = 0; i < Columns.Length; i++)
                {
                    var column = Columns[i];
                    var title = English ? column.English : column.Turkish;
                    var cell = sheet.Cell(1, i + 1);
                    cell.Value = column.Required ? $"{title} *" : title;
                    cell.Style.Font.Bold = true;
                    cell.Style.Fill.BackgroundColor = column.Required ? XLColor.FromHtml("#FDE68A") : XLColor.FromHtml("#E5E7EB");
                }

                // One example row people can overwrite; it is plainly not a real address.
                sheet.Cell(2, 1).Value = English ? "Jane" : "Ayşe";
                sheet.Cell(2, 2).Value = English ? "Doe" : "Yılmaz";
                sheet.Cell(2, 3).Value = English ? "jane.doe@example.com" : "ayse.yilmaz@ornek.com";
                if (departments.Count > 0) sheet.Cell(2, 4).Value = departments[0];
                sheet.Cell(2, 6).Value = AppRoles.User;
                sheet.Cell(2, 7).Value = new DateTime(2027, 1, 4);
                sheet.Cell(2, 8).Value = English ? "No" : "Hayır";
                sheet.Range(2, 7, MaxRows + 1, 7).Style.DateFormat.Format = "dd.MM.yyyy";
                sheet.Row(2).Style.Font.Italic = true;
                sheet.Row(2).Style.Font.FontColor = XLColor.Gray;

                var lists = workbook.Worksheets.Add(English ? "Lists" : ListsSheetName);
                lists.Cell(1, 1).Value = English ? "Departments" : "Departmanlar";
                lists.Cell(1, 2).Value = English ? "Roles" : "Roller";
                lists.Cell(1, 3).Value = English ? "Yes / No" : "Evet / Hayır";
                lists.Cell(2, 3).Value = English ? "Yes" : "Evet";
                lists.Cell(3, 3).Value = English ? "No" : "Hayır";
                lists.Row(1).Style.Font.Bold = true;
                for (var i = 0; i < departments.Count; i++) lists.Cell(i + 2, 1).Value = departments[i];
                for (var i = 0; i < roles.Count; i++) lists.Cell(i + 2, 2).Value = roles[i];

                var lastRow = MaxRows + 1;
                if (departments.Count > 0)
                {
                    sheet.Range(2, 4, lastRow, 4).CreateDataValidation()
                        .List(lists.Range(2, 1, departments.Count + 1, 1), true);
                }
                if (roles.Count > 0)
                {
                    sheet.Range(2, 6, lastRow, 6).CreateDataValidation()
                        .List(lists.Range(2, 2, roles.Count + 1, 2), true);
                }
                sheet.Range(2, 8, lastRow, 8).CreateDataValidation().List(lists.Range(2, 3, 3, 3), true);

                var help = workbook.Worksheets.Add(English ? "How to" : "Açıklama");
                var lines = English
                    ? new[]
                    {
                        "Fill one person per row on the Users sheet, starting at row 2 (the grey example row may be overwritten or deleted).",
                        "Columns marked * are required. E-mail addresses must be unique.",
                        "Department: pick from the list; leave empty for none.",
                        "Manager e-mail: an existing user of the company, or someone else in this file. Leave empty for none.",
                        "Role: User when left empty.",
                        "Start date: a date cell, or text such as 04.01.2027 or 2027-01-04. May be left empty.",
                        "Runs the department: Yes for the one person who manages their department and sets its objectives; give them the Manager role too. No when left empty.",
                        $"At most {MaxRows} rows per file. If any row has a problem, no one is created; fix the rows shown and upload again.",
                        "Everyone created gets an e-mail with a link to choose their password.",
                    }
                    : new[]
                    {
                        "Kullanıcılar sayfasına 2. satırdan başlayarak her satıra bir kişi yazın (gri örnek satırın üzerine yazabilir ya da silebilirsiniz).",
                        "* işaretli sütunlar zorunludur. E-posta adresleri benzersiz olmalıdır.",
                        "Departman: listeden seçin; boş bırakılırsa departmansız açılır.",
                        "Yönetici e-postası: şirketteki mevcut bir kullanıcı ya da bu dosyadaki başka bir kişi. Boş bırakılabilir.",
                        "Rol: boş bırakılırsa User.",
                        "İşe başlama tarihi: tarih hücresi ya da 04.01.2027 / 2027-01-04 gibi bir metin. Boş bırakılabilir.",
                        "Departmanı yönetir: departmanını yönetip hedeflerini belirleyecek tek kişi için Evet; ona Rol olarak Manager da verin. Boş bırakılırsa Hayır.",
                        $"Bir dosyada en fazla {MaxRows} satır olabilir. Bir satırda bile hata varsa kimse açılmaz; gösterilen satırları düzeltip yeniden yükleyin.",
                        "Açılan herkese şifresini belirleyeceği bir bağlantı e-postayla gönderilir.",
                    };
                for (var i = 0; i < lines.Length; i++) help.Cell(i + 1, 1).Value = lines[i];
                help.Column(1).Width = 120;

                sheet.Columns(1, Columns.Length).Width = 26;
                sheet.SheetView.FreezeRows(1);
                lists.Columns(1, 3).AdjustToContents();
                sheet.SetTabActive();

                using var stream = new MemoryStream();
                workbook.SaveAs(stream);

                return new SuccessDataResult<byte[]>(stream.ToArray());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Building the user import template failed.");
                return new ErrorDataResult<byte[]>(Messages.UnexpectedError, (int)HttpStatusCode.InternalServerError);
            }
        }

        private sealed class Row
        {
            public int Number;
            public string FirstName = "";
            public string LastName = "";
            public string Email = "";
            public string Department = "";
            public string ManagerEmail = "";
            public string Role = "";
            public string StartDate = "";
            public DateTime? StartDateValue;
            public string HeadsDepartment = "";
            public bool Heads;

            public int? DepartmentId;
            public int? ExistingManagerId;
            public Row? FileManager;
            public int RoleId;
            public User? Created;
        }

        public async Task<IDataResult<UserImportResultViewModel>> ImportAsync(Stream file, bool dryRun)
        {
            var result = new UserImportResultViewModel { DryRun = dryRun };

            List<Row> rows;
            try
            {
                rows = ReadRows(file, result.Errors);
            }
            catch (Exception ex)
            {
                _logger.LogInformation(ex, "An uploaded user list could not be read.");
                result.Errors.Add(new() { Message = Say(Messages.ImportFileInvalid) });
                return Done(result);
            }

            result.RowCount = rows.Count;
            if (result.Errors.Count > 0)
            {
                return Done(result);
            }

            if (rows.Count == 0)
            {
                result.Errors.Add(new() { Message = Say(Messages.ImportNoRows) });
                return Done(result);
            }

            if (rows.Count > MaxRows)
            {
                result.Errors.Add(new() { Message = Say(Messages.ImportTooManyRows, MaxRows) });
                return Done(result);
            }

            try
            {
                await ValidateAsync(rows, result.Errors);

                if (result.Errors.Count > 0 || dryRun)
                {
                    return Done(result);
                }

                await SaveAsync(rows);

                result.CreatedCount = rows.Count;
                result.InvitedCount = rows.Count;

                return new SuccessDataResult<UserImportResultViewModel>(result, Messages.UsersImported, [rows.Count]);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Importing a user list failed.");
                await _unitOfWork.RollbackTransactionAsync();
                return new ErrorDataResult<UserImportResultViewModel>(Messages.UsersImportFailed, (int)HttpStatusCode.InternalServerError);
            }
        }

        /// <summary>A checked file, or one with problems: success either way, the errors say which.</summary>
        private static IDataResult<UserImportResultViewModel> Done(UserImportResultViewModel result) =>
            result.Errors.Count > 0
                ? new SuccessDataResult<UserImportResultViewModel>(result, Messages.UsersImportHasErrors, [result.Errors.Count])
                : new SuccessDataResult<UserImportResultViewModel>(result, Messages.UsersImportChecked, [result.RowCount]);

        private string Say(string key, params object?[] args) => _localizer.Render(key, args);

        private static string Key(string? heading)
        {
            var text = heading ?? "";
            var bracket = text.IndexOf('(');
            if (bracket >= 0) text = text[..bracket];

            return new string(SearchNormalizer.Normalize(text).Where(char.IsLetterOrDigit).ToArray());
        }

        private string Heading(Field field)
        {
            var column = Columns.First(c => c.Field == field);
            return English ? column.English : column.Turkish;
        }

        private List<Row> ReadRows(Stream file, List<UserImportErrorViewModel> errors)
        {
            using var workbook = new XLWorkbook(file);

            // The users sheet by its name in either language, else the first one.
            var sheet = workbook.Worksheets.FirstOrDefault(w => Key(w.Name) is "kullanicilar" or "users")
                ?? workbook.Worksheets.First();

            var positions = new Dictionary<Field, int>();
            var headerRow = sheet.Row(1);
            var lastColumn = sheet.LastColumnUsed()?.ColumnNumber() ?? 0;

            for (var c = 1; c <= lastColumn; c++)
            {
                var key = Key(headerRow.Cell(c).GetFormattedString());
                if (key.Length == 0) continue;

                var match = Columns.FirstOrDefault(col => col.Aliases.Contains(key));
                if (match.Aliases is not null && !positions.ContainsKey(match.Field))
                {
                    positions[match.Field] = c;
                }
            }

            foreach (var column in Columns.Where(c => c.Required && !positions.ContainsKey(c.Field)))
            {
                errors.Add(new() { Row = 1, Column = Heading(column.Field), Message = Say(Messages.ImportColumnMissing, Heading(column.Field)) });
            }

            if (errors.Count > 0)
            {
                return [];
            }

            string Read(IXLRow row, Field field) =>
                positions.TryGetValue(field, out var c) ? row.Cell(c).GetFormattedString().Trim() : "";

            var rows = new List<Row>();
            var lastRow = sheet.LastRowUsed()?.RowNumber() ?? 1;

            for (var r = 2; r <= lastRow; r++)
            {
                var xlRow = sheet.Row(r);
                var row = new Row
                {
                    Number = r,
                    FirstName = Read(xlRow, Field.FirstName),
                    LastName = Read(xlRow, Field.LastName),
                    Email = Read(xlRow, Field.Email),
                    Department = Read(xlRow, Field.Department),
                    ManagerEmail = Read(xlRow, Field.ManagerEmail),
                    Role = Read(xlRow, Field.Role),
                    StartDate = Read(xlRow, Field.StartDate),
                    HeadsDepartment = Read(xlRow, Field.HeadsDepartment),
                };

                // A real date cell needs no parsing, whatever format it is shown in.
                if (positions.TryGetValue(Field.StartDate, out var dateColumn) &&
                    xlRow.Cell(dateColumn).DataType == XLDataType.DateTime)
                {
                    row.StartDateValue = xlRow.Cell(dateColumn).GetDateTime().Date;
                }

                // Blank rows between entries are skipped, not reported.
                if (row is { FirstName: "", LastName: "", Email: "", Department: "", ManagerEmail: "", Role: "", StartDate: "", HeadsDepartment: "" })
                {
                    continue;
                }

                rows.Add(row);
            }

            return rows;
        }

        private static bool IsEmail(string value) =>
            value.Length <= EmailMaxLength &&
            MailAddress.TryCreate(value, out var address) &&
            address.Address == value &&
            address.Host.Contains('.');

        private async Task ValidateAsync(List<Row> rows, List<UserImportErrorViewModel> errors)
        {
            void Fail(Row row, Field field, string key, params object?[] args) =>
                errors.Add(new() { Row = row.Number, Column = Heading(field), Message = Say(key, args) });

            var companyId = CompanyId;
            var canGrant = CanGrantRoles();

            var departments = (await _departmentDal.GetAllAsync(d => d.CompanyId == companyId))
                .GroupBy(d => SearchNormalizer.Normalize(d.Name))
                .ToDictionary(g => g.Key, g => g.First().Id);

            var roles = (await _roleDal.GetAllAsync())
                .GroupBy(r => SearchNormalizer.Normalize(r.Name))
                .ToDictionary(g => g.Key, g => g.First());

            var emails = rows.Where(r => r.Email.Length > 0).Select(r => r.Email).ToList();
            var taken = await _userDal.GetTakenEmailsAsync(emails);

            var byEmail = new Dictionary<string, Row>(StringComparer.OrdinalIgnoreCase);

            foreach (var row in rows)
            {
                if (row.FirstName.Length == 0) Fail(row, Field.FirstName, Messages.ImportValueRequired);
                else if (row.FirstName.Length > NameMaxLength) Fail(row, Field.FirstName, Messages.ImportValueTooLong, NameMaxLength);

                if (row.LastName.Length == 0) Fail(row, Field.LastName, Messages.ImportValueRequired);
                else if (row.LastName.Length > NameMaxLength) Fail(row, Field.LastName, Messages.ImportValueTooLong, NameMaxLength);

                if (row.Email.Length == 0)
                {
                    Fail(row, Field.Email, Messages.ImportValueRequired);
                }
                else if (!IsEmail(row.Email))
                {
                    Fail(row, Field.Email, Messages.ImportEmailInvalid);
                }
                else if (byEmail.TryGetValue(row.Email, out var first))
                {
                    Fail(row, Field.Email, Messages.ImportEmailRepeated, first.Number);
                }
                else
                {
                    byEmail[row.Email] = row;
                    if (taken.Contains(row.Email.ToLowerInvariant()))
                    {
                        Fail(row, Field.Email, Messages.EmailAlreadyRegistered);
                    }
                }

                if (row.Department.Length > 0)
                {
                    if (departments.TryGetValue(SearchNormalizer.Normalize(row.Department), out var departmentId))
                        row.DepartmentId = departmentId;
                    else
                        Fail(row, Field.Department, Messages.ImportDepartmentUnknown, row.Department);
                }

                if (row.StartDateValue is null && row.StartDate.Length > 0)
                {
                    if (DateTime.TryParseExact(row.StartDate, DateFormats, System.Globalization.CultureInfo.InvariantCulture,
                            System.Globalization.DateTimeStyles.None, out var parsed))
                        row.StartDateValue = parsed.Date;
                    else
                        Fail(row, Field.StartDate, Messages.ImportDateInvalid, row.StartDate);
                }

                if (row.Role.Length == 0)
                {
                    row.RoleId = (int)EnumRole.User;
                }
                else
                {
                    var key = SearchNormalizer.Normalize(row.Role);
                    if (RoleAliases.TryGetValue(key, out var alias)) key = SearchNormalizer.Normalize(alias);

                    if (!roles.TryGetValue(key, out var role))
                        Fail(row, Field.Role, Messages.ImportRoleUnknown, row.Role);
                    else if (role.Id != (int)EnumRole.User && !canGrant)
                        Fail(row, Field.Role, Messages.ImportRoleNotAllowed, role.Name);
                    else
                        row.RoleId = role.Id;
                }
            }

            // Who runs which department: one person per department, in a department of theirs.
            var canChooseHeads = CanChooseDepartmentManagers();
            var headByDepartment = new Dictionary<int, Row>();

            foreach (var row in rows.Where(r => r.HeadsDepartment.Length > 0))
            {
                var answer = SearchNormalizer.Normalize(row.HeadsDepartment);
                if (No.Contains(answer))
                {
                    continue;
                }

                if (!Yes.Contains(answer))
                {
                    Fail(row, Field.HeadsDepartment, Messages.ImportHeadValueInvalid, row.HeadsDepartment);
                    continue;
                }

                if (!canChooseHeads)
                {
                    Fail(row, Field.HeadsDepartment, Messages.ImportHeadNotAllowed);
                    continue;
                }

                if (row.Department.Length == 0)
                {
                    Fail(row, Field.HeadsDepartment, Messages.ImportHeadNeedsDepartment);
                    continue;
                }

                if (row.DepartmentId is not int departmentId)
                {
                    continue; // The department itself is already reported.
                }

                if (headByDepartment.TryGetValue(departmentId, out var first))
                {
                    Fail(row, Field.HeadsDepartment, Messages.ImportHeadRepeated, first.Number);
                    continue;
                }

                headByDepartment[departmentId] = row;
                row.Heads = true;
            }

            // Managers: someone else in the file, or a user the company already has.
            var outside = rows
                .Where(r => r.ManagerEmail.Length > 0 && !byEmail.ContainsKey(r.ManagerEmail))
                .Select(r => r.ManagerEmail.ToLowerInvariant())
                .Distinct()
                .ToList();

            var existing = new Dictionary<string, User>(StringComparer.OrdinalIgnoreCase);
            if (outside.Count > 0)
            {
                foreach (var user in await _userDal.GetAllAsync(u => u.CompanyId == companyId && outside.Contains(u.EmailAddress.ToLower())))
                {
                    existing[user.EmailAddress] = user;
                }
            }

            foreach (var row in rows.Where(r => r.ManagerEmail.Length > 0))
            {
                if (string.Equals(row.ManagerEmail, row.Email, StringComparison.OrdinalIgnoreCase))
                    Fail(row, Field.ManagerEmail, Messages.ImportManagerSelf);
                else if (byEmail.TryGetValue(row.ManagerEmail, out var inFile))
                    row.FileManager = inFile;
                else if (existing.TryGetValue(row.ManagerEmail, out var user))
                    row.ExistingManagerId = user.Id;
                else
                    Fail(row, Field.ManagerEmail, Messages.ImportManagerUnknown, row.ManagerEmail);
            }

            // Reporting lines inside the file must end somewhere, not loop back.
            foreach (var row in rows.Where(r => r.FileManager is not null))
            {
                var seen = new HashSet<Row> { row };
                for (var step = row.FileManager; step is not null; step = step.FileManager)
                {
                    if (!seen.Add(step))
                    {
                        Fail(row, Field.ManagerEmail, Messages.ImportManagerLoop);
                        break;
                    }
                }
            }

            errors.Sort((a, b) => a.Row.CompareTo(b.Row));
        }

        private async Task SaveAsync(List<Row> rows)
        {
            var companyId = CompanyId;
            var now = DateTime.UtcNow;

            await _unitOfWork.BeginTransactionAsync();

            foreach (var row in rows)
            {
                var user = new User
                {
                    FirstName = row.FirstName,
                    LastName = row.LastName,
                    EmailAddress = row.Email,
                    // Nobody knows this password; the invitation link replaces it.
                    PasswordHash = SimpleAuthenticationManager.HashPassword(
                        Convert.ToBase64String(RandomNumberGenerator.GetBytes(24))),
                    DepartmentID = row.DepartmentId,
                    ManagerID = row.ExistingManagerId,
                    StartWorkDate = row.StartDateValue is { } start ? DateTime.SpecifyKind(start, DateTimeKind.Utc) : null,
                    CompanyId = companyId,
                    IsActive = true,
                    CreatedDate = now,
                    UpdatedDate = now,
                    NormalizedSearch = SearchNormalizer.Combine(row.FirstName, row.LastName, row.Email),
                };

                await _userDal.AddAsync(user);
                row.Created = user;
            }

            // Managers who are themselves in the file have an id only now.
            foreach (var row in rows.Where(r => r.FileManager is not null))
            {
                row.Created!.ManagerID = row.FileManager!.Created!.Id;
                await _userDal.UpdateAsync(row.Created);
            }

            foreach (var row in rows)
            {
                await _userRoleDal.AddAsync(new UserRole { UserId = row.Created!.Id, RoleId = row.RoleId, IsActive = true });
            }

            var headed = new List<(Department Department, Row Row)>();
            foreach (var row in rows.Where(r => r.Heads))
            {
                var department = await _departmentDal.GetAsync(d => d.Id == row.DepartmentId);
                if (department is null)
                {
                    continue;
                }

                department.DepartmentManagerID = row.Created!.Id;
                department.UpdatedDate = now;
                await _departmentDal.UpdateAsync(department);
                headed.Add((department, row));
            }

            // In the same transaction: the people and the invitations owed to them
            // are kept together or not at all.
            await _invites.QueueAsync(rows.Select(r => r.Created!.Id).ToList(), _language.Language);

            await _unitOfWork.CommitTransactionAsync();
            _invites.WakeSender();

            foreach (var (department, row) in headed)
            {
                await _auditLog.RecordAsync(AuditAction.DepartmentManagerChanged, nameof(Department), department.Id,
                    AuditMessages.SummaryDepartmentManagerSet, [department.Name, $"{row.FirstName} {row.LastName}"]);
            }

            foreach (var row in rows)
            {
                await _auditLog.RecordAsync(AuditAction.UserCreated, nameof(User), row.Created!.Id,
                    AuditMessages.SummaryUserCreated,
                    [$"{row.FirstName} {row.LastName}", row.Email]);
            }
        }
    }
}
