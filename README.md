# OKR Management

Kurumsal OKR (Objectives and Key Results) yönetim sistemi. Şirket hedeflerinden
departman ve bireysel hedeflere inen bir hiyerarşi, key result takibi, ilerleme
geçmişi, öneri akışı ve rol/izin tabanlı yetkilendirme içerir.

**Backend:** ASP.NET Core 9 · Entity Framework Core 9 · SQLite (yerel) / PostgreSQL (canlı) · JWT
**Frontend:** React 19 · Vite 7 · React Router 7 · Axios

---

## Hızlı başlangıç

### Gereksinimler

- .NET 9 SDK
- Node.js 18+
- Flutter 3.44+ (yalnızca mobil uygulama için)

### 1. Backend

JWT imzalama anahtarı repoda tutulmaz. İlk çalıştırmadan önce bir tane
tanımlayın — anahtar yoksa uygulama açılışta anlaşılır bir hatayla durur.

Depo kökünden:

```bash
# Seçenek A - user-secrets (önerilen)
dotnet user-secrets init --project OkrManagement.Api
dotnet user-secrets set "JWTAuth:SecretKey" "en-az-32-karakterlik-rastgele-bir-deger" --project OkrManagement.Api

# Seçenek B - yerel ayar dosyası (git tarafından yok sayılır)
cp OkrManagement.Api/appsettings.Development.json.example    OkrManagement.Api/appsettings.Development.json
# ardından dosyadaki SecretKey alanını doldurun
```

Sonra çalıştırın:

```bash
dotnet run --project OkrManagement.Api
```

> user-secrets yalnızca `Development` ortamında okunur. `dotnet run` bunu
> `launchSettings.json` üzerinden otomatik ayarlar; `--no-launch-profile` ile
> çalıştırıyorsanız `ASPNETCORE_ENVIRONMENT=Development` vermeniz gerekir.

İlk açılışta EF Core migration'ları uygulanır, veritabanı (`OkrManagement.db`)
oluşturulur ve seed verisi yazılır.

| | |
|---|---|
| API | http://localhost:5180 |
| Swagger | http://localhost:5180/swagger |

Swagger üzerinden korumalı uçları denemek için: `POST /api/Auth/login` ile token
alın, sağ üstteki **Authorize** düğmesine yapıştırın.

### 2. Frontend

```bash
cd OkrManagement.Web
npm install
npm run dev
```

Uygulama http://localhost:5173 adresinde açılır.

### 3. Mobil (Flutter)

```bash
cd okr_mobile
flutter pub get          # TR/EN çevirileri de buradan üretilir
flutter run              # emülatör ya da bağlı cihaz
```

API adresi varsayılan olarak geliştirme portudur: Android emülatöründe
`http://10.0.2.2:5180/api/` (emülatör ana makineye bu adresten ulaşır), diğer
platformlarda `http://localhost:5180/api/`. Başka bir sunucu için:

```bash
flutter run --dart-define=API_BASE_URL=https://okr.example.com/api/
```

Gerçek bir telefon `localhost`'a ulaşamaz: API'yi ağda dinletip
(`ASPNETCORE_URLS=http://0.0.0.0:5180`) makinenin yerel IP'sini verin. Düz
`http` yalnızca debug derlemesinde açıktır; release derlemesi HTTPS ister.

Mobil uygulama web ile aynı API'yi ve aynı kuralları kullanır:

- **Oturum:** access + refresh token cihazın güvenli deposunda (iOS Keychain,
  Android Keystore) durur. 401 gelince refresh token bir kez harcanır; aynı anda
  düşen istekler aynı yenilemeyi bekler ve sonra tekrar gönderilir. Refresh
  reddedilirse oturum biter ve giriş ekranı bunu söyler.
- **Yönetici belirlediği şifre:** `mustChangePassword` olan hesap yalnızca şifre
  değiştirme ekranını görür; değişince tüm token'lar iptal olur, yeniden giriş
  istenir.
- **Gösterge paneli:** [Dashboard API](#dashboard-api) uçlarından KPI'lar, burn-up
  trendi, sağlık dağılımı, en çok geride kalanlar ve vadesi yaklaşanlar. Sunulan
  kapsamlar (Ben/Ekibim/Departman/Şirket) web ile aynı yetki kuralından gelir.
  Ekip ve departman görünümünde kişi bazında, şirket görünümünde departman
  bazında kırılım (`Dashboard/breakdown`) gösterilir: ortalama ilerleme ve
  geride kalan hedef sayısı. Departmana dokununca kişileri açılır; ekip sekmesi
  olan kullanıcı kişiye dokununca o kişinin hedeflerine gider.
- **OKR'larım:** döneme göre hedefler ve key result'lar. Bir key result'a
  dokununca ilerleme girilir (kaydırıcı, ±5/±10, not) ve geçmişi görülür. Kayıt
  web ile aynı iki adımdır: `PUT KeyResult/{id}`, ardından
  `KeyResultTransaction/create` ile geçmiş satırı; geçmiş yazılamazsa ilerleme
  yine kalır ve uygulama bunu söyler. Kapalı dönemde ve ilerlemesi atananlardan
  hesaplanan key result'ta giriş yoktur.
- **Öneriler:** bekleyen öneriler kabul edilir ya da (onayla) reddedilir;
  kabul edilen öneri hedeflere ve panele hemen yansır.
- **Bildirimler:** liste, tek tek ve topluca okundu işaretleme. Alt menüdeki
  rozet okunmamış sayısını dakikada bir sorar (push bildirim henüz yok).
  Bildirimin web bağlantısı uygulamadaki karşılığına açılır (ör.
  `/pending-okrs` → Öneriler).
- **Ekip:** `OrganizationTree.View` yetkisi olana görünür. Bağlı kişiler
  listelenir; birine dokununca hedefleri açılır, `TeamOKRs.Edit` varsa ilerleme
  de girilebilir.
- **Dil:** cihaz dilinden başlar, menüden değiştirilir; istekler
  `Accept-Language` ile gider, API mesajları da o dilde döner.

### Demo kullanıcılar

> Bu bir demo kurulumudur. Aşağıdaki parolalar `DatabaseSeeder` içinde açıkça
> yazılıdır ve yalnızca yerel geliştirme içindir.

| E-posta | Parola | Rol |
|---|---|---|
| admin@example.com | admin-seed-password | Admin |
| manager@example.com | manager-seed-password | Manager |
| user@example.com | user-seed-password | User |
| test@example.com | test-seed-password | User |

Seed ayrıca departman yöneticilerini atar: `admin` IT Department'ı, `manager`
Engineering ve QA'i yönetir. Bu olmadan `IsUserDepartmentManagerAsync` herkes
için `false` döner ve departman hedefi açma akışı hiç kullanılamaz. Atama
idempotenttir: yalnızca yöneticisi boş departmanlara dokunur, dolayısıyla mevcut
bir veritabanı da açılışta tamamlanır.

---

## Mimari

Bağımlılıklar tek yönlü akar: dış katmanlar içe bakar, iç katmanlar dışarıyı
bilmez.

```
        ┌─────────────────┐
        │       Api       │  Controllers, DI kökü, authorization policy'leri
        └────────┬────────┘
                 │
        ┌────────▼────────┐
        │    Business     │  Manager sınıfları, FluentValidation, AutoMapper, JWT üretimi
        └────────┬────────┘
                 │
        ┌────────▼────────┐
        │   DataAccess    │  DbContext, EF konfigürasyonları, repository'ler, seeder
        └────────┬────────┘
                 │
        ┌────────▼────────┐
        │     Entity      │  Veritabanı varlıkları
        └─────────────────┘

   Core      → sonuç tipleri (IResult/IDataResult), generic repository, ICurrentUserService
   ViewModel → istek/yanıt DTO'ları
   Common    → enum'lar, rol/izin/claim sabitleri
```

Belirli tasarım kararları:

- **`ICurrentUserService`** (Core) — business katmanı `IHttpContextAccessor`
  görmez; oturum bilgisine bu arayüzden erişir, implementasyonu Api katmanındadır.
- **`BaseController.HandleResult`** — her aksiyonun tekrarladığı
  başarı/hata dallanması tek yerde. Hata durum kodunu business katmanı seçer.
- **Fallback authorization policy** — her uç varsayılan olarak kimlik doğrulama
  ister; istisna `[AllowAnonymous]` ile açıkça belirtilir (yalnızca login).
- **Global `IsActive` filtresi yoktur** — soft-delete edilmiş kullanıcılar admin
  panelinde görünmeli ve yeniden aktifleştirilebilmelidir. Filtreleme sorgu
  bazında açıkça yapılır.

### Klasör yapısı

```
OKRManagementApp/
├── OkrManagement.sln           # çözüm dosyası (tüm .NET projeleri)
├── Directory.Build.props        # ortak derleme ayarları (net9.0, nullable, warnings-as-errors)
├── Directory.Packages.props     # merkezi paket sürümleri
├── .editorconfig
├── OkrManagement.Api/          # Web API
├── OkrManagement.Business/     # iş mantığı
├── OkrManagement.DataAccess/   # EF Core, migration'lar, seed
├── OkrManagement.Entity/       # varlıklar
├── OkrManagement.ViewModel/    # DTO'lar
├── OkrManagement.Core/         # ortak altyapı
├── OkrManagement.Common/       # sabitler ve enum'lar
├── OkrManagement.Tests/        # integration testleri
└── OkrManagement.Web/          # React SPA
```

---

## Yetkilendirme modeli

Roller (`Admin`, `Manager`, `User`) ve `Modül.Aksiyon` biçiminde granüler izinler
birlikte kullanılır — örneğin `Users.Edit`, `CompanyOKRs.Delete`. İzinler
`Role.Permissions` alanında virgülle ayrılmış olarak tutulur ve login sırasında
token'a `permission` claim'i olarak yazılır.

Tek doğruluk kaynağı: [`OkrManagement.Common/Security/AppPolicies.cs`](OkrManagement.Common/Security/AppPolicies.cs).
Seeder ve frontend izin matrisi bu listeyle uyumlu kalmalıdır.

`Admin` rolü tüm policy'leri karşılar.

Her izin (`Modül.Aksiyon`) için bir policy vardır ve uçlar rol adına değil bu
policy'lere bakar. Policy adları `Perm:` önekiyle üretilir, örneğin
`Perm:Users.Delete`; kayıt işlemi `AppPermissions.AllModules` × `AllActions`
üzerinden döngüyle yapılır, böylece yeni bir modül policy'siz kalamaz.

| Uç | Gereken izin |
|---|---|
| `GET /api/User/all` | `Users.View` |
| `GET /api/User/{id}` | Kendi kaydı, raporlama zincirinde altındakiler ya da `Users.View` |
| Kullanıcı oluşturma / güncelleme / silme | `Users.Add` / `Users.Edit` / `Users.Delete` |
| Rol atama ve kaldırma | `Users.Delete` |
| Rol oluşturma / güncelleme / silme | `Roles.Add` / `Roles.Edit` / `Roles.Delete` |
| Departman yazma | `Departments.Add` / `.Edit` / `.Delete` |
| Dönem yazma, aktif dönem değiştirme | `Periods.Add` / `.Edit` / `.Delete` |
| Şirket hedefi yazma | `CompanyOKRs.Add` / `.Edit` / `.Delete` |
| Departman hedefi açma / düzenleme | `TeamOKRs.Add` / `TeamOKRs.Edit` |
| Key result önerme (`POST /api/Suggestion/add`) | `TeamOKRs.Add` |
| Denetim kaydı okuma | `AuditLogs.View` |
| Rapor okuma / export | `Reports.View` |
| Organizasyon şeması (`subordinates`) | `OrganizationTree.View` |

Rol atama neden `Users.Delete`? Çünkü birine rol vermek onu Admin yapmanın
yoludur; modülün en güçlü aksiyonuna bağlanması doğru olan.

Şirket hedeflerini **okumak** yalnızca oturum ister. Bireysel hedeflerde uç
seviyesinde izin aranmaz; sahiplik kuralı business katmanındadır.

Öneriler de aynı çizgide: yalnızca **kendi** key result'ını önerebilirsin
(`403`), alıcılar var olan ve aktif kullanıcılar olmalı (`404`), kendine öneri
gönderilmez (`400`). Öneriyi alıcı karara bağlar; başkası adına okumak
`TeamOKRs.View`, karar vermek `TeamOKRs.Edit` ister. Kabul edilmiş bir öneri
tekrar kabul edilemez ya da reddedilemez (`409`) - ikinci kabul ikinci bir hedef
açardı. İş katmanında rol adına bakan bir kontrol kalmadı; Team OKRs sayfası da
düğmelerini aynı izinlere göre gösterir ve kapalı dönemde salt-okunurdur.

Hedef geçmişi (`/api/OkrObjectiveTransaction`) ve key result ekleme de sahiplik
kuralına bağlıdır. Başkasının hedefinin durumunu değiştirmek ya da ona key
result eklemek `TeamOKRs.Edit`, geçmişini okumak `TeamOKRs.View` ister; kapalı
dönemde durum değişmez (`400`), geçersiz durum reddedilir (`400`). Kaydı yazan
kişi istek gövdesinden değil token'dan gelir. Yöneticinin ekibindeki birinin
hedefine eklediği key result o kişiye aittir - raporlayan odur. Key result
check-in'i yazmak da `TeamOKRs.Edit` ister; `TeamOKRs.View` yalnızca okutur.

> **Not:** Policy'ler bir zamanlar modül seviyesindeydi ve ön ek eşliyordu.
> Bu, `Users.View` iznine sahip bir rolün kullanıcı silme ve rol atama
> uçlarından da geçmesi demekti - yani Manager kendine Admin rolü verebilirdi.
> Aksiyonun adı artık policy'nin parçası; `RequirePermission(modül, aksiyon)`
> tam eşleşme arar.

### Oturum: access + refresh token

Login iki token döner:

| | Ömür | İş |
|---|---|---|
| access token (JWT) | `JWTAuth:AccessTokenMinutes`, varsayılan 60 dk | her isteğin `Authorization` başlığı |
| refresh token | `JWTAuth:RefreshTokenDays`, varsayılan 14 gün | süresi dolan access token'ı yenilemek |

- `POST /api/Auth/refresh` refresh token'ı **harcar**: eskisi iptal edilir, yeni
  bir çift döner. İstemci dönen yeni refresh token'ı saklamak zorundadır.
- Harcanmış bir token tekrar sunulursa, o token iki kişide demektir ve biri
  sahibi değildir: kullanıcının **tüm** oturumları kapatılır.
- Refresh token veritabanında **SHA-256 özeti** olarak durur. Tabloyu okuyan
  kimse elindekiyle oturum açamaz. Tuz yok - token zaten 256 bit rastgele,
  sözlük saldırısına konu değil.
- `POST /api/Auth/logout` tek oturumu kapatır. Arayüz çıkışta bunu çağırır.

### Şifre sıfırlama

Şifresini unutan kullanıcı için akış yönetici üzerinden ilerler:
`POST /api/User/{id}/reset-password` (`Users.Edit` izni) rastgele bir geçici
şifre üretir, kullanıcıyı ona alır ve `MustChangePassword` işaretini koyar.

- Geçici şifre yanıtta **bir kez** döner; yönetici kullanıcıya kendisi iletir.
  Veritabanında yalnızca hash'i durur, ikinci kez gösterilemez - kaybolursa
  yeniden sıfırlanır.
- Sıfırlama `SecurityStamp`'i yeniler ve refresh token'ları iptal eder: eski
  şifreyle açılmış tüm oturumlar anında kapanır.
- İşaret duruyorken hesap yalnızca **iki şey** yapabilir: şifre değiştirmek ve
  çıkış yapmak. Bunu `MustChangePasswordMiddleware` uygular - policy olsaydı her
  uca tek tek eklenmesi ve bir sonrakinde unutulması gerekirdi. Diğer isteklere
  `403` ve `{ mustChangePassword: true }` döner; arayüz kullanıcıyı Profil
  sayfasına yönlendirir.
- `POST /api/Auth/change-password` başarılı olduğunda işaret kalkar.
- Sıfırlama denetim kaydına `PasswordReset` olarak yazılır.

Kendi kendine "şifremi unuttum" akışı **yok**: e-posta kanalı olmadan güvenli
bir token teslimi mümkün değil. Mail altyapısı eklendiğinde bu uç, token'ı
yöneticiye değil kullanıcıya gönderecek şekilde genişletilebilir.

### Token iptali

Her kullanıcının bir `SecurityStamp` değeri vardır; login sırasında token'a
`security_stamp` claim'i olarak yazılır ve her istekte veritabanındaki değerle
karşılaştırılır. Şifre değişikliği, pasife alma ve rol değişikliği bu değeri
yeniler; böylece süresi dolmamış access token'lar da anında geçersizleşir.
Maliyeti istek başına bir kullanıcı sorgusudur.

Aynı olaylar refresh token'ları da iptal eder - yoksa access token'lar ölürken
refresh token sessizce yenilerini basmaya devam ederdi.

Bu değişiklik dağıtıldığında eski token'lar `security_stamp` claim'i
taşımadığı için reddedilir - herkes bir kez yeniden giriş yapar.

---

## Raporlama

Dönem sonu özeti: `GET /api/Report/period/{periodId}` toplam rakamları ve aynı
rakamların departman kırılımını döner - hedef sayısı, tamamlanan, riskli (%40
altı), vazgeçilen, ortalama ilerleme, key result sayısı, şirket hedefi
ortalaması.

Durum rakamlara şöyle yansır:

- **Tamamlanan**: %100'e ulaşmış ya da `Tamamlandı` işaretlenmiş hedef. Eşiğin
  altında tamamlandı denmiş bir hedef tamamlanmıştır, riskli değildir.
- **Riskli**: hâlâ açık (ne tamamlanmış ne vazgeçilmiş) ve %40 altı.
- **Vazgeçilen**: hedef sayısına dahildir - kırılım toplamı yine genel hedef
  sayısına eşittir - ama ne tamamlanan, ne riskli sayılır, ne de ortalamaya
  girer. Yalnızca vazgeçilen hedefi olan bir departmanın ortalaması 0'dır.

`GET /api/Report/period/{periodId}/export` aynı tabloyu CSV verir.

- Ayraç **noktalı virgül**: Türkçe yerel ayarlı Excel bunu ayırır, virgüllü
  dosya tek sütuna düşer.
- Dosya UTF-8 BOM ile başlar; BOM olmadan Excel Türkçe karakterleri bozar.
- Ayraç, tırnak veya satır sonu içeren alanlar tırnaklanır - adında noktalı
  virgül olan bir departman sonraki tüm sütunları kaydıramaz.
- Son satır `TOPLAM`: dosyayı açan kişi satırları kendisi toplamak zorunda
  kalmaz.

Hedefler departmana sahibi üzerinden bağlanır. Sahibi departmansız olanlar
`Departmansız` satırında toplanır, düşürülmez - kırılım toplamı her zaman genel
hedef sayısına eşittir.

Rapor `Reports` iznine bağlıdır; seed'de Admin ve Manager'da vardır, normal
kullanıcıda yoktur.

### Dashboard API

Web ve mobil panolar aynı rakamları çizer; rakamlar `api/Dashboard` altında,
sunucuda bir kez hesaplanır. Tüm uçlar `periodId` (yoksa aktif dönem),
`scope` ve isteğe bağlı `userId` / `departmentId` alır.

| Uç | Ne döner |
|---|---|
| `GET summary` | Hedef/KR sayısı, ortalama ve beklenen ilerleme, sağlık dağılımı, yaklaşan KR sayısı |
| `GET trend` | Burn-up: haftalık beklenen ve gerçekleşen (gelecek noktalarda `actual` boş) |
| `GET breakdown?by=department\|user` | Departman ya da kişi kırılımı; kişi satırları hedefleriyle (ısı haritası) |
| `GET attention` | Geride kalan KR'lar (`behind`) ve vadesi yaklaşan/geçen KR'lar (`dueSoon`) |
| `GET alignment` | Şirket hedefi → bağlı hedefler → KR ağacı, katkı payıyla |

**Kapsam** (`scope`): `me` herkes kendisi için, yöneticisi astları için
(`userId`); `team` bir kişi ve altındaki herkes; `department` o departmanın
yöneticisi; `company` yalnızca `Reports.View`. `Reports.View` tüm kapsamları
açar. Yetkisiz kapsam `403`, bilinmeyen kapsam `400` döner. Hizalama ağacında
açamadığınız hedefler gizlenir ama `hiddenChildCount` ile sayılır.

**Sağlık skoru**: beklenen ilerleme, dönem başından KR hedef tarihine (dönem
dışındaysa dönem sonuna) geçen sürenin payıdır. Fark = beklenen − gerçekleşen.
Fark ≤ 10 `onTrack`, ≤ 25 `atRisk`, üstü `offTrack`; `completed` ve
`cancelled` farka bakılmadan belirlenir. Eşikler `appsettings` içinde
`Dashboard` bölümünden değiştirilebilir (`AtRiskGap`, `OffTrackGap`,
`DueSoonDays`, `AttentionListSize`).

**Trend**: geçmiş noktalar KR ilerleme kayıtlarından (`KeyResultTransaction`)
yeniden kurulur, ağırlıklar canlı hesapla aynıdır. Kaydı olmayan bir KR son
değişikliğine kadar 0 sayılır; arada değer uydurulmaz. Bugünkü nokta her zaman
`summary` ortalamasına eşittir.

---

## Denetim kaydı (audit log)

"Bunu kim yaptı" sorusunun cevabı. Kayıtları API yazar, istemci yazamaz;
`GET /api/AuditLog` tek uçtur ve `AuditLogs` iznine bağlıdır (seed'de yalnızca
Admin'de). Sayfalıdır, `?action=` ile tek eyleme, `?search=` ile aktör veya özet
metnine göre daralır.

Kaydedilen eylemler: kullanıcı oluşturma/güncelleme/pasife alma/aktifleştirme/
silme, rol atama/kaldırma, rol oluşturma/güncelleme, hedef - şirket hedefi -
key result silme, aktif dönem değişimi, dönem silme, şifre değişimi.

Her satır aktörün id'sini **ve** o anki e-postasını tutar. E-posta bir kopyadır:
hesap sonradan silinse de kaydın kimi işaret ettiği kaybolmaz. Bu yüzden
`AuditLog`'da `User`'a foreign key yoktur.

Kayıt yazımı, tetikleyen işlemi geri almaz: hata loglanır ve akış devam eder.
Başarısız bir işlem ise hiç kayıt üretmez - kayıt yalnızca iş bittikten sonra
yazılır.

---

## Listeleme ve arama

Kullanıcı listesi organizasyonla birlikte büyür, bu yüzden sayfalı döner:

```
GET /api/User/all?search=&page=1&pageSize=25
```

- Yanıt `PagedResult<T>`: `items`, `page`, `pageSize`, `totalCount`, `totalPages`,
  `hasNext`, `hasPrevious`.
- `pageSize` sunucuda 1-100 arasına, `page` en az 1'e sıkıştırılır; istemci ne
  gönderirse göndersin tüm tabloyu tek istekte alamaz.
- Arama ad, soyad, e-posta ve departman adında geçer; büyük/küçük harf ve
  Türkçe harf duyarsızdır: `Şule`, `ŞULE` ve `sule` aynı kaydı bulur.
  SQLite `LIKE`'ı yalnızca ASCII için duyarsız olduğundan, katlanmış bir kopya
  ayrı kolonda tutulur (`User.NormalizedSearch`, `Department.NormalizedName`) ve
  arama terimi de aynı şekilde katlanır - bkz. `SearchNormalizer`. Noktalı ve
  noktasız i tek harfe iner, `ş/ğ/ü/ö/ç` ASCII karşılıklarına düşer; İngilizce
  klavyeyle `sule` yazan da `Şule`'yi bulur.
- Denetim kaydı araması da aynı katlamayı kullanır (`AuditLog.NormalizedSearch`):
  özet, aktör ve varlık tipi tek alanda katlanmış olarak tutulur.
- Sıralama ada, sonra soyada, sonra id'ye göredir. Deterministik sıra olmadan
  SQLite aynı satırı iki farklı sayfada verebilir.

Panodaki kullanıcı sayıları `GET /api/User/stats` ile gelir - toplam, aktif,
Admin ve Manager sayısı veritabanında sayılır. Önceki hâlinde arayüz tüm
kullanıcıları indirip `.length` alıyordu.

---

## Bildirimler

Bildirim tek bir kişiye yazılır; yayın (broadcast) yoktur. Uçların hiçbiri
kullanıcı id'si almaz, hepsi token'daki kullanıcı üzerinden çalışır - bu yüzden
başkasının bildirimini okumak ya da okundu işaretlemek mümkün değildir (admin
dahil).

| Uç | İş |
|---|---|
| `GET /api/Notification` | kendi bildirimlerim (okunmamışlar önce, sonra yeniden eskiye) |
| `GET /api/Notification/unread-count` | zil rozeti için sayı |
| `POST /api/Notification/{id}/read` | tek bildirimi okundu yap |
| `POST /api/Notification/read-all` | hepsini okundu yap |
| `POST /api/Notification/scan-due` | hedef tarihi yaklaşan key result'ları tara (yalnızca Admin) |

Üreten olaylar:

- Sana bir key result önerildiğinde (`/pending-okrs` bağlantısıyla)
- Önerin kabul veya reddedildiğinde (gönderene)
- Sahibi olduğun bir key result'ın hedef tarihi 7 gün içindeyse ve %100
  değilse

Son madde `DueKeyResultNotifier` adlı `BackgroundService` ile günde bir çalışır.
İş `GenerateDueSoonNotificationsAsync` içindedir ve idempotenttir: key result
başına tek bildirim, `ReferenceId` üzerinden. Kaçan ya da tekrarlanan çalışma
zararsızdır; bu yüzden aynı iş `scan-due` ucundan elle de tetiklenebilir.

Bildirim yazmak, onu tetikleyen işlemi geri almaz: kayıt sırasında hata olursa
loglanır ve akış devam eder.

### Uygulama içi mesajlar

Arayüzde tarayıcının `alert` / `confirm` pencereleri kullanılmaz. Her uyarı
`FeedbackProvider` üzerinden geçer:

- `notifySuccess` / `notifyError` / `notifyInfo` sağ altta bir bildirim
  (toast) gösterir **ve aynı mesajı bildirim kutusuna düşürür** - ikisi tek
  yoldan (`notify`) geçer, biri olup öteki olmayamaz. Süre türe göre değişir:
  bilgi 5 sn, başarı 4 sn, hata 8 sn.
- Çağıranlar cümle değil **anahtar** verir: `notifyError('myOkrs.loadFailed')`.
  Kutu anahtarı saklar, cümle okuma anında kurulur; böylece dil değişince eski
  kayıtlar da yeni dilde okunur. API'nin kendi cümlesi (örn. doğrulama hatası)
  olduğu gibi geçer - `t()` tanımadığı metni aynen döndürür.
- `confirm({ title, message, confirmLabel, danger })` bir söz (promise)
  döndürür; onay penceresi uygulamanın kendi penceresidir.
- **Form doğrulaması da uygulama içidir.** Formlar `noValidate` taşır; kısıtlar
  (`required`, `type="email"`, `min/max`, `minLength/maxLength`) yerinde kalır
  ve geçerliliğe yine tarayıcı karar verir, ama tarayıcının baloncuğu çıkmaz -
  o baloncuk kutuya düşmüyor ve uygulamanın değil tarayıcının dilinde
  konuşuyordu. `useFormGuard` ilk geçersiz alanı vurgular, odaklar ve
  `validation.*` mesajını verir: `<form noValidate onSubmit={(e) => guard(e, handleSave)}>`.
  Mesaj alan adı içermez; o an yakalanan bir etiket, dil değişince kutuda eski
  dilde kalırdı. Giriş sayfası (sağlayıcı dışında) aynı denetimi
  `findInvalidField` ile yapar ve hatayı kendi satırında gösterir.

Zil, sunucu bildirimleriyle bu yerel mesajları tek listede tarihe göre
harmanlar; okunmamış sayısı ikisinin toplamıdır. Yerel mesajlar kullanıcı
başına `localStorage` içinde (`okr-local-notifications:{userId}`) en fazla 50
kayıt olarak tutulur, sunucuya gitmez.

İki yer kutuya düşmez, ikisi de bilerek: **giriş sayfasındaki hata** (henüz
oturum yok, kutu kullanıcı başına tutuluyor) ve **panelin 30 saniyelik
yenilemesinin tekrarlayan hatası** (ilk hata kutuya düşer, tekrarları yalnızca
sayfa içindeki şeridi güncel tutar - yoksa saatte 120 aynı kayıt kutuyu
doldururdu).

CSS sınıfları `feedback-` önekiyle yazılıdır: `index.css` içindeki eski
`.toast` kuralı aynı adı kullanıyor ve bildirimleri ekranın dışına
konumlandırıyordu.

---

## Dil seçeneği

Arayüz Türkçe ve İngilizce konuşur. Üst çubuktaki TR/EN düğmesi dili anında
değiştirir; seçim `localStorage` içinde `okr-language` anahtarında saklanır.

- Sözlük tek dosyada: `src/i18n/translations.js`. Bölümler sayfa başına
  (`common`, `nav`, `login`, `myOkrs`, `companyOkrs`, `teamOkrs`, `dashboard`,
  `orgTree`, `admin`, `reports`, `profile`, `pending`, `okrCard`, `keyResult`,
  `topBar`, `language`).
- `useI18n()` bir `t(key, params)` verir: `t('myOkrs.subtitleClosed', { period })`.
  Anahtar seçili dilde yoksa İngilizceye, o da yoksa anahtarın kendisine düşer -
  eksik çeviri sayfayı bozmaz.
- `language` de aynı kancadan gelir; tarih ve saat biçimleri onunla seçilir
  (`tr-TR` / `en-US`).
- Bağımlılık yoktur, kendi `I18nProvider`'ı kullanır.
- Dil değiştirici hem üst çubukta hem giriş sayfasındadır: giriş ekranı
  uygulamanın ilk yüzüdür, dil seçimi orada da yapılabilmeli.

### API de aynı dili konuşur

Her istek, arayüzün gösterdiği dili `Accept-Language` başlığıyla söyler
(`axiosInstance` her istekte, `authService` de kendi örneğiyle - o çağrılar
token üretip harcadığı için ortak yorumlayıcıları kullanmaz). Sunucu tarafında:

- `Messages`, `ValidationMessages` ve `AuditMessages` yalnızca **anahtar**
  tutar; ne dediklerini `MessageCatalog` iki dilde yazar. `{0}`, `{1}` yer
  tutucuları sonucun `MessageArgs` değerlerinden sırayla dolar.
- `LanguageMiddleware` başlığı okuyup istek kapsamındaki `ILanguageContext`e
  yazar; `BaseController` ve doğrulama yanıtı `IMessageLocalizer` ile
  kelimelere döker. Yani anahtar tek bir yerde, isteğin kenarında çözülür.
- Biçimlendirme invariant'tır: uygulama globalization-invariant modda çalışır,
  adlandırılmış kültür yoktur. Tarih gereken metin biçimini kendisi yazar
  (Türkçe `{1:dd.MM.yyyy}`, İngilizce `{1:dd MMM yyyy}`).
- `MessageCatalogTests` bekçidir: iki dilden biri eksik bir anahtar, adıyla
  uyuşmayan bir sabit ya da dillerde farklı yer tutucular testi düşürür -
  kullanıcı ham anahtar görmeden.

### Kalıcı satırlar: bildirimler ve denetim kaydı

Gece açılan bir bildirimi sabah, arayüzü öbür dilde olan biri okuyabilir. Bu
yüzden satır bitmiş cümleyi değil anahtarı ve değerlerini tutar:

- `Notification.MessageKey` / `MessageArgs` (JSON) ve `AuditLog.SummaryKey` /
  `SummaryArgs`. Eski `Message` ve `Summary` sütunları Türkçe karşılığı
  saklamayı sürdürür; bu değişiklikten önce yazılmış satırlar için yedek odur.
- Cümle okuma anında kurulur (`NotificationManager`, `AuditLogManager`).
- Denetim kaydı işlem adı da okuyanın diline göre yazılır; istemcinin
  süzdüğü kimlik ise sayısal `action` alanıdır.
- `NormalizedSearch` iki dilin karşılığını birlikte tutar, böylece "pasife" de
  "deactivated" de aynı satıra ulaşır.

Uygulamanın kendi kelimeleri tamamen seçime uyar - sayfalar, pencereler,
onaylar, toast'lar, bildirim kutusu, denetim kaydı ve indirilen CSV. Uygulamayla
gelen üç rolün adı da (`Admin`, `Manager`, `User`) ekranda çevrilir; saklanan ad
değişmez, çünkü izin matrisi ve API onu kullanır (`src/i18n/roleName.js`).

Veri olan şeyler çevrilmez, çünkü onlar kullanıcının kendi kelimeleri: kişi
adları, departman adları, dönem adları, hedef ve key result başlıkları, kendi
oluşturduğunuz roller. Demo veritabanındaki departmanlar İngilizce
(`IT Department`), tohum hedefler Türkçe yazılıdır; gerçek kurulumda bunların
yerini kurumun kendi kayıtları alır.

İki bekçi test bunu koruyor: `MessageCatalogTests` bir anahtarın iki dilden
birinde eksik olmasını, iki dilde aynı kalmasını ya da İngilizce metinde Türkçe
harf geçmesini derlemede yakalar.

---

## İlerleme hesabı

İlerleme yukarı akar; elle girilen sayı yalnızca altında bir şey olmayan
seviyede geçerlidir.

```
key result ilerlemeleri  --ağırlıklı-->  OkrObjective.Progress
                          (KeyResult.Weight ile)
OkrObjective.Progress    --ağırlıklı-->  CompanyObjective.Progress
                          (OkrObjective.Weight ile)
```

- Bir hedefin **key result'ı varsa** ilerlemesi türetilir: key result'ların
  `Weight` ağırlıklı ortalaması. Ağırlık verilmezse 1'dir, dolayısıyla eşit
  ağırlıklar düz ortalamayı verir - ağırlıklar eklenmeden önceki davranış. Geçerli
  aralık 1-100; ağırlık değişince hedef yeniden hesaplanır. Ağırlık kartta
  `×N` rozetiyle görünür ve düzenleme yetkisi olan onu tıklayıp değiştirebilir. İstek gövdesinde gelen `progress` yok sayılır - bir sonraki
  hesapta zaten üzerine yazılırdı. Arayüz de bu durumda düzenleme yerine
  "from key results" etiketini gösterir.
- Key result eklemek, silmek veya ilerlemesini değiştirmek hedefi yeniden
  hesaplar.
- Şirket hedefi, kendisine bağlı departman hedeflerinin `Weight` ağırlıklı
  ortalamasıdır (hepsinin ağırlığı sıfırsa düz ortalama). Bağlı hedefi yoksa
  elle girilir; listede `isProgressDerived` alanı bunu söyler.
- Şirket seviyesindeki hesap patlarsa hedefin kendi güncellemesi geri alınmaz;
  hata loglanır ve şirket rakamı bayat kalır.
- **Vazgeçilen hedef sayılmaz.** Durumu `Vazgeçildi` olan hedef kendi rakamını
  korur ama üstündeki hiçbir şeye katkı vermez: ne bağlı olduğu şirket hedefine,
  ne kabul edildiği key result'a, ne de kişinin ortalamasına. Son sayılan hedefi
  vazgeçilen şirket hedefi ya da key result yeniden elle girilir. Hedef tekrar
  `Devam Ediyor` yapılırsa hesaba geri döner. Durum değişikliği hedef geçmişine
  yazılır (`POST /api/OkrObjectiveTransaction`) ve zinciri hemen yeniden
  hesaplar; arayüzde My OKRs'teki hedef kartının **Edit** düğmesi hem başlığı
  hem durumu (gerekçesiyle) değiştirir.
- **Açılışta** her türetilmiş değer bir kez yeniden hesaplanır
  (`IProgressRollupService.RecalculateAllAsync`): önce hedefler key
  result'larından, sonra şirket hedefleri o hedeflerden. Elle girilmiş eski
  değerleri - seed verisi dahil, kartta "from key results" yazıp başka bir sayı
  gösteren her şeyi - yola getirir. Yalnızca farklı olan satırlara yazar, ikinci
  çalıştırma hiçbir şey değiştirmez. **Kapalı dönemlere dokunmaz**: gözden
  geçirilmiş çeyrek kapatıldığı rakamlarla kalır.

### Atanan key result'lar

Bir key result önerilip kabul edildiğinde alıcıya bir hedef açılır ve key
result o hedefe bağlanır (`KeyResultOkrObjective`). Zincir buradan da yukarı
akar: alıcı işini ilerlettikçe atayanın key result'ı, onun hedefi ve varsa
şirket hedefi yürür.

```
alıcının OkrObjective.Progress  --ortalama-->  atayanın KeyResult.Progress
```

- Birden çok kişi kabul ettiyse **düz ortalama** alınır: her alıcı eşit sayılır.
  Alıcının hedef ağırlığı kendi çeyreğindeki payıdır, bu key result'taki değil.
- Alıcının hedefi key result'ın **o anki ilerlemesiyle** ve 10 ağırlıkla açılır
  (My OKRs'teki varsayılan). Sıfırdan başlasaydı kabul anında atayanın rakamı
  düşerdi; sıfır ağırlık da işi alıcının ortalamasından tamamen düşürürdü.
- Türetilmiş bir key result'a gelen `progress` yok sayılır. Kartta düzenleme
  yerine "from assignees" etiketi görünür; listede `isProgressDerived` alanı
  bunu söyler.
- Atayanın hedefi **kapalı dönemdeyse** key result değişmez.
- Alıcı hedefini silerse ya da key result silinirse bağ kapanır. Son alıcısını
  kaybeden key result son değerinde kalır ve yeniden elle girilir.
- Açılıştaki yeniden hesaplama bu zinciri de katman katman yürütür ve ucu
  silinmiş atamaları kapatır.

---

## Dönemler

OKR bir döngü işidir: hedefler çeyreklere aittir. `Period` (ad, başlangıç, bitiş,
`IsCurrent`) bunu taşır; `CompanyObjective` ve `OkrObjective` bir döneme bağlıdır.

- Aynı anda **tek bir dönem** `IsCurrent` olabilir; `PeriodManager` bayrağı
  taşır, iki dönemin birden aktif olmasına izin vermez.
- Yeni hedef, istek `periodId` taşımıyorsa aktif döneme düşer. Arayüz üstteki
  seçicide hangi dönem açıksa onu gönderir - böylece geçmiş bir çeyreğe
  bakarken açtığın hedef gözünün önünden kaybolmaz.
- Listeleme uçları `?periodId=` ile daraltılır: `GET /api/OkrObjective/{userId}`,
  `GET /api/CompanyObjective`. Parametre verilmezse tüm dönemler döner.
- Aktif dönem silinemez; önce başka bir dönem aktif yapılmalıdır.
- Dönem yönetimi `Periods` izin modülüne bağlıdır (Admin panelindeki Periods
  sekmesi). Okuma herkese açıktır, çünkü dönem seçici her OKR ekranında var.

### Dönem kapatma

Gözden geçirilmiş bir çeyrek, gözden geçirmenin altından değişmemeli.
`POST /api/Period/{id}/close` dönemi kapatır (`Periods.Edit`), `.../reopen`
geri açar.

- Kapalı dönem **okunur ve raporlanır**; değişmez. Hedef ve key result
  oluşturma, güncelleme, silme, ilerleme kaydı - hepsi `400` döner.
- **Aktif dönem kapatılamaz**: yeni hedeflerin düştüğü yeri mühürlemek
  uygulamayı durdurur. Önce başka bir dönemi aktif yap.
- Kapalı bir dönemi aktif yapmak onu **yeniden açar**; ikisi bir arada tutarsız
  olurdu.
- Devir kapalı dönemden **dışarı** çalışır (zaten amacı bu), **içine** çalışmaz.
- Kapalı dönemdeki bir key result **önerilemez**; bekleyen bir öneri de, dönemi
  bu arada kapandıysa **kabul edilemez**. Kabul, kapalı döneme bir atama satırı
  yazar ve ilerleme toplaması o key result'ı zaten kıpırdatmaz - yani alan kişi
  hiçbir yere sayılmayan bir iş devralırdı.
- Kapatma ve açma denetim kaydına yazılır.

Arayüzde: Admin panelinde Periods sekmesinde Close/Reopen ve `Current / Open /
Closed` rozeti; dönem seçicide `(closed)` etiketi; My OKRs kapalı dönemde
düzenleme sunmuyor ve alt başlıkta salt-okunur olduğunu söylüyor.

### Dönem devri

Biten çeyrekte tamamlanmamış hedefler `POST /api/OkrObjective/carry-over`
(`{ fromPeriodId, toPeriodId }`) ile bir sonraki döneme kopyalanır.

- **Kopyalar, taşımaz**: kaynak dönem olduğu gibi kalır - kapanan çeyreğin raporu
  değişmez.
- Yalnızca **çağıranın kendi** hedefleri. Başkasının işini yeni çeyreğe taşımak
  bu ucun vereceği bir karar değil.
- Tamamlanmış hedefler geride kalır - %100'e ulaşmış ya da `Tamamlandı`
  işaretlenmiş olsun - ve vazgeçilenler de; gidecek yerleri yok.
- Key result'lar da kopyalanır: başlık ve ağırlık korunur, ilerleme sıfırlanır,
  hedef tarih gidilen dönemin bitişine çekilir (eskisi tanımı gereği geçmişte).
- **İdempotent**: aynı başlık hedef dönemde zaten varsa atlanır, iki kez
  çalıştırmak kopya üretmez. Yanıt kaç hedef/key result kopyalandığını ve kaç
  tanesinin atlandığını söyler.
- Denetim kaydına `ObjectivesCarriedOver` olarak yazılır.

Arayüzde My OKRs sayfasındaki **Carry Over** düğmesi; hedef dönem varsayılan
olarak başlangıç tarihine göre bir sonraki dönemdir ve kopyalama bitince seçili
dönem oraya geçer.

#### Şirket ve departman hedefleri

Departman hedefi bir şirket hedefine asılıdır. Kopyası yeni döneme tek başına
düşerse hiçbir şeye rapor vermez; bu yüzden devir iki adımdır ve **sırası
önemlidir**:

1. `POST /api/CompanyObjective/carry-over` (`CompanyOKRs.Add` izni, arayüzde
   Company OKRs sayfasındaki **Carry Over** düğmesi) tamamlanmamış şirket
   hedeflerini yeni döneme kopyalar.
2. Departman yöneticisi kendi hedeflerini `OkrObjective/carry-over` ile taşır.
   Kopya, gidilen dönemde **aynı başlıklı** şirket hedefini bulup ona bağlanır.

- Şirket devri de idempotenttir: hedef dönemde aynı başlık varsa atlanır.
  Yanıt `copiedCount` / `skippedCount` döner.
- Departman devri yanıtındaki `linkedToCompanyObjectiveCount`, kaç kopyanın
  şirket hedefini yeniden bulduğunu söyler. Karşılığı yoksa hedef yine taşınır,
  yalnızca bağsız kalır - sonradan elle bağlanabilir.
- Eşleştirme başlığa bakar (büyük/küçük harf duyarsız): şirket hedefini
  kopyaladıktan sonra yeniden adlandırmak bağı kopartır.
- Kapalı döneme kopyalama yine yasak (`400`).

#### Şirket hedefine bağlama

Departman hedefi açılırken ya da sonradan bir şirket hedefine bağlanır. Bağsız
kalmış bir devir kopyası, veya şirket hedefi yeniden adlandırıldığı için
eşleşemeyen bir hedef, böyle yuvasını bulur.

- Açarken: `POST /api/OkrObjective/departmentObjectiveCreate` (`TeamOKRs.Add`,
  departman yöneticisi). Arayüzde My OKRs → Add Objective penceresindeki
  **Company objective** seçimi; boş bırakılırsa kişisel hedef açılır.
- Sonradan: `PUT /api/OkrObjective/departmentObjectivePut/{id}`
  (`TeamOKRs.Edit`). Arayüzde her hedefin altındaki **Link to / Change Company
  Objective** düğmesi. Kişisel bir hedef de bu yolla departman hedefi olur.
- Şirket hedefi **aynı dönemde** olmalı (`400`), var olmalı (`404`). Başka bir
  çeyreğin hedefine bağlanan iş, o çeyreğin rakamını oynatırdı.
- Bağlanan ve ayrılan şirket hedefinin ilerlemesi hemen yeniden hesaplanır.
  Son bağını kaybeden şirket hedefi son değerinde kalır ve yeniden elle
  güncellenebilir hale gelir.
- **Silme bağı kapatır.** Departman hedefi silinince şirket hedefi onsuz yeniden
  hesaplanır; şirket hedefi silinince altındaki departman hedefleri bağsız
  görünür ve başka bir şirket hedefine bağlanabilir. Eski silmelerden kalan
  açık bağları açılıştaki yeniden hesaplama kapatır.
- `GET /api/OkrObjective/{userId}` her hedef için `companyObjectiveId` ve
  `companyObjectiveTitle` döner (kişisel hedefte `null`); kartta bina simgesiyle
  görünür.

Seed üç çeyrek oluşturur (önceki, içinde bulunulan - aktif -, sonraki) ve dönemi
olmayan tüm hedefleri aktif döneme bağlar. Bu backfill tekrar çalıştırılabilir:
yalnızca dönemi boş satırlara dokunur.

---

## Veritabanı

İki sağlayıcı desteklenir, `Database:Provider` ayarı seçer:

| | Ne zaman | Migration'lar |
|---|---|---|
| `Sqlite` (varsayılan) | yerel geliştirme, testler | `OkrManagement.DataAccess/Migrations` |
| `Postgres` | canlı (Supabase), `docker compose` | `OkrManagement.DataAccess.Postgres/Migrations` |

SQLite dosyası (`OkrManagement.db`) git tarafından yok sayılır ve her temiz
kurulumda migration + seed ile yeniden üretilir. Migration'lar uygulama
açılışında `MigrateAsync()` ile otomatik uygulanır.

İki sağlayıcı farklı SQL yazdığı için migration geçmişleri ayrıdır. **Model
değişince migration'ı ikisine de ekleyin.** Model ile migration'lar uyuşmazsa
CI kırılır.

```bash
# SQLite
dotnet ef migrations add <Ad> \
  --project OkrManagement.DataAccess \
  --startup-project OkrManagement.Api

# PostgreSQL (veritabanına bağlanmaz; design-time factory kendi şablonunu kullanır)
dotnet ef migrations add <Ad> \
  --project OkrManagement.DataAccess.Postgres \
  --startup-project OkrManagement.DataAccess.Postgres

# sıfırdan başlamak (SQLite)
rm OkrManagement.Api/OkrManagement.db
dotnet run --project OkrManagement.Api
```

PostgreSQL'de tüm `DateTime` alanları `timestamp without time zone` olarak
tutulur (Npgsql'in legacy timestamp modu). Kod `DateTime.Now` ve
`DateTime.UtcNow`'u birlikte kullandığı için bu, SQLite'taki davranışın aynısı.

### PostgreSQL ile yerelde

```bash
docker compose up --build
```

API, PostgreSQL üzerinde `http://localhost:5180` adresinde açılır; web
istemcisinin `npm run dev`'i ona olduğu gibi bağlanır. Seed hesapları
`SEED_PASSWORD` ortam değişkenindeki şifreyi alır (verilmezse `changeme123`).

---

## Testler

`OkrManagement.Tests` integration testleridir: `WebApplicationFactory` ile API'yi
ayağa kaldırır, her test sınıfı kendi geçici SQLite dosyasını alır ve migration +
seed gerçek haliyle çalışır. Yani gerçek HTTP, gerçek JWT, gerçek veritabanı.

```bash
dotnet test OkrManagement.sln

# aynı testler PostgreSQL üzerinde: her test sınıfı kendi veritabanını açar ve siler
OKR_TEST_POSTGRES="Host=localhost;Username=okr;Password=okr;Database=okr" dotnet test OkrManagement.sln
```

GitHub Actions (`.github/workflows/ci.yml`) her push ve PR'da şunları çalıştırır:

- API testleri, hem SQLite'ta hem PostgreSQL'de
- iki migration geçmişinin modelle uyumu
- web `lint` + `build`
- mobil `analyze` + `test`
- API Docker imajının derlenmesi

Mobil tarafta `flutter test` (okr_mobile içinde): token okuma, refresh
interceptor'ı (eşzamanlı 401'de tek yenileme, döngüye girmeme), model
ayrıştırma, yönlendirme ve kapsam kuralları, gösterge paneli ekranı.

Kapsam bilinçli olarak yetki kurallarına odaklı: kaydın sahibi olmayan bir
kullanıcının okuma/yazma denemeleri, istek gövdesinden gelen kullanıcı id'lerinin
token'la ezilmesi, öneri akışının uçtan uca işleyişi ve şifre değişiminde token
iptali.

---

## Yayına alma (Render + Supabase)

Veritabanı Supabase'te (PostgreSQL), API ile web istemcisi Render'da durur.
Her şey kökteki `render.yaml` Blueprint'inde tanımlı:

| Servis | Ne | Nereden |
|---|---|---|
| `okr-api` | Docker web servisi, `/health` ile izlenir | `OkrManagement.Api/Dockerfile` |
| `okr-web` | statik site, tüm yollar `index.html`'e | `OkrManagement.Web` (`npm run build`) |

### 1. Supabase

1. Yeni proje açın; veritabanı şifresini not edin.
2. **Connect** penceresinden **Session pooler** bağlantısını alın. Doğrudan
   bağlantı (`db.<ref>.supabase.co`) yalnızca IPv6 verir, Render'dan ona
   ulaşılmaz. Npgsql biçiminde:

   ```
   Host=aws-0-<bölge>.pooler.supabase.com;Port=5432;Database=postgres;Username=postgres.<proje-ref>;Password=<şifre>;SSL Mode=Require
   ```

Tabloları elle açmanıza gerek yok: API ilk açılışta migration'ları uygular ve
seed'i yazar.

### 2. Render

1. **New > Blueprint**, bu repoyu seçin. Render `render.yaml`'ı okur ve
   `sync: false` olan değerleri sorar:

   | Anahtar | Değer |
   |---|---|
   | `ConnectionStrings__OkrManagementContext` | Supabase bağlantısı (yukarıda) |
   | `JWTAuth__ValidIssuerURL` | API'nin adresi, ör. `https://okr-api.onrender.com` |
   | `JWTAuth__ValidAudienceURL` | web'in adresi, ör. `https://okr-web.onrender.com` |
   | `Cors__AllowedOrigins__0` | web'in adresi (sonda `/` olmadan) |
   | `Seed__Password` | seed hesaplarının (admin@example.com, ...) ilk şifresi |
   | `VITE_API_BASE_URL` | API adresi + `/api`, ör. `https://okr-api.onrender.com/api` |

   `JWTAuth__SecretKey` Render tarafından rastgele üretilir.
2. Adresler servis adından gelir (`https://<ad>.onrender.com`). Ad doluysa Render
   sonuna ek koyar. O durumda gerçek adresleri servis sayfasından alıp yukarıdaki
   değerleri düzeltin. `VITE_API_BASE_URL` build sırasında gömüldüğü için web'i
   yeniden derleyin.
3. Giriş: `admin@example.com` ve `Seed__Password`. Diğer seed hesapları da aynı
   şifreyi alır; ilk girişten sonra değiştirin.

`Seed__Password` verilmezse API açılır, ama hesap oluşturmaz ve logda nedenini
yazar. Development dışında README'deki demo şifreleri hiçbir zaman kullanılmaz.

### Mobil uygulamayı canlı API'ye bağlamak

```bash
flutter run --release --dart-define=API_BASE_URL=https://okr-api.onrender.com/api/
```

### Ücretsiz planın sınırları

- Render'ın ücretsiz web servisi 15 dakika istek gelmezse uyur. İlk istek onu
  yaklaşık bir dakikada uyandırır. Uyurken vadesi yaklaşan key result
  bildirimleri (`DueKeyResultNotifier`) de çalışmaz.
- Supabase'in ücretsiz projesi uzun süre kullanılmazsa duraklatılır; panelden
  yeniden başlatılır.

---

## Geliştirme notları

- Tüm çözüm kökten derlenir: `dotnet build OkrManagement.sln`.
- Derleme uyarısızdır ve `TreatWarningsAsErrors` açıktır. Yeni bir uyarı
  derlemeyi kırar.
- Paket sürümleri `Directory.Packages.props` dosyasında merkezi olarak
  yönetilir; `.csproj` dosyalarında sürüm yazılmaz.
- Parolalar PBKDF2-HMAC-SHA256 ile hash'lenir, doğrulama sabit zamanlı
  karşılaştırma ile yapılır.
- Frontend API adresi `OkrManagement.Web/src/config/api.js` içindedir.
- Şifre değiştirme `POST /api/Auth/change-password` ucundadır; başarılı olduğunda
  kullanıcının tüm token'ları geçersizleşir, arayüz oturumu kapatır.
- `PUT /api/KeyResult/{id}` kısmi güncellemedir: yalnızca gönderilen alanlar
  uygulanır. Sadece `progress` göndermek başlığı silmez. Arayüzde key result
  satırındaki kalem ikonu başlığı ve hedef tarihi bu uçla, yalnızca değişeni
  göndererek günceller; çöp kutusu ikonu siler (başkasınınki için Team OKRs'te
  `TeamOKRs.Delete` gerekir).
- Windows'ta depoyu kısa bir yola klonlayın (`C:\src\...` gibi). En derin dosya
  yolları kök dizinden ~130 karakter; uzun bir üst dizinle birlikte 260 karakter
  sınırına takılabilir. Takılırsanız: `git config --system core.longpaths true`.
