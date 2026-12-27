# OKR Management

[English](README.md)

Kurumsal OKR (Objectives and Key Results) yönetim sistemi. Şirket hedeflerinden
departman ve bireysel hedeflere inen bir hiyerarşi, key result takibi, ilerleme
geçmişi, öneri akışı, bildirimler, raporlama ve rol/izin tabanlı yetkilendirme
içerir. Web ve mobil istemciler aynı API'yi kullanır.

**Canlı demo:** https://okrmanagementsystem.onrender.com adresinde şifresiz demo girişi var:
"Yönetici olarak" ya da "Çalışan olarak". Ücretsiz sunucu boşta uyuduğu için ilk
açılış yaklaşık bir dakika sürebilir; demo düğmeleri sunucu uyanınca görünür.

![Gösterge paneli](docs/screenshots/dashboard-charts.png)

| OKR'larım | Şirket OKR'ları | Organizasyon |
|---|---|---|
| ![OKR'larım](docs/screenshots/my-okrs.png) | ![Şirket OKR'ları](docs/screenshots/company-okrs.png) | ![Organizasyon ağacı](docs/screenshots/organization.png) |

## Teknolojiler

| Katman | Teknoloji |
|---|---|
| Backend | ASP.NET Core 9 · Entity Framework Core 9 · JWT |
| Veritabanı | SQLite (yerel geliştirme) · PostgreSQL |
| Web | React 19 · Vite 7 · React Router 7 · Axios |
| Mobil | Flutter |

## Özellikler

- **Hedef hiyerarşisi:** şirket → departman → bireysel hedefler ve key result'lar
- **Ölçülebilir key result'lar:** başlangıç, hedef ve güncel değer kendi biriminde
  tutulur (48 saatten 24 saate), ilerleme değerden hesaplanır; isteyen yüzdeyle
  takip eder
- **Otomatik ilerleme hesabı:** key result ilerlemesi ağırlıklı olarak hedeflere
  ve şirket hedeflerine yansır
- **Dönemler:** çeyrek bazlı dönemler, dönem kapatma ve tamamlanmamış hedeflerin
  yeni döneme devri
- **Öneriler:** key result'ların başka kullanıcılara önerilmesi ve kabul/ret akışı
- **Gösterge paneli:** KPI'lar, burn-up trendi, sağlık dağılımı, departman ve
  kişi kırılımı
- **Raporlama:** dönem sonu özeti ve CSV dışa aktarma
- **Bildirimler:** öneriler ve vadesi yaklaşan key result'lar için
- **Denetim kaydı:** kritik işlemlerin kayıt altına alınması
- **Yetkilendirme:** roller ve `Modül.Aksiyon` biçiminde granüler izinler; yönetici
  yalnızca kendi ekibinin (raporlama hattında altındakiler ve yönettiği departman)
  OKR'larını görür ve düzenler
- **Çoklu şirket:** her şirket yalnızca kendi kullanıcılarını, departmanlarını
  ve OKR'larını görür; yönetici tüm şirketleri ya da seçtiği birini görür
  (`X-Company-Id`). Roller ve dönemler ortaktır, yalnızca yönetici değiştirir
- **Departman yöneticisi:** departmanın hedeflerini belirleyen kişi atanır
- **Excel ile kullanıcı aktarma:** şablon indirilir, doldurulan dosya önce
  denetlenir, sonra hepsi birden ya da hiçbiri eklenir
- **Davetler:** yeni kullanıcılara şifre belirleme bağlantısı gider; davetler
  veritabanında tutulur, günlük e-posta kotası içinde gönderilir, başarısız
  olanlar yeniden denenir ve yönetici tekrar gönderebilir
- **Şifre sıfırlama:** e-postayla gönderilen tek kullanımlık bağlantı ile
- **Mobil uygulama:** webdeki tüm ekranlar (CSV dışa aktarma ve Excel ile
  kullanıcı aktarma hariç) iOS ve Android'de
- **Çoklu dil:** Türkçe ve İngilizce (arayüz ve API mesajları)

## Mimari

Bağımlılıklar tek yönlü akar: dış katmanlar içe bakar, iç katmanlar dışarıyı
bilmez.

```
        ┌─────────────────┐
        │       Api       │  Controllers, DI, authorization policy'leri
        └────────┬────────┘
                 │
        ┌────────▼────────┐
        │    Business     │  İş mantığı, doğrulama, eşleme
        └────────┬────────┘
                 │
        ┌────────▼────────┐
        │   DataAccess    │  DbContext, EF konfigürasyonları, repository'ler
        └────────┬────────┘
                 │
        ┌────────▼────────┐
        │     Entity      │  Veritabanı varlıkları
        └─────────────────┘

   Core      → ortak altyapı (sonuç tipleri, generic repository)
   ViewModel → istek/yanıt DTO'ları
   Common    → enum'lar ve sabitler
```

## Klasör yapısı

```
OKRManagementApp/
├── OkrManagement.sln
├── OkrManagement.Api/                # Web API
├── OkrManagement.Business/           # iş mantığı
├── OkrManagement.DataAccess/         # EF Core (SQLite migration'ları)
├── OkrManagement.DataAccess.Postgres/# PostgreSQL migration'ları
├── OkrManagement.Entity/             # varlıklar
├── OkrManagement.ViewModel/          # DTO'lar
├── OkrManagement.Core/               # ortak altyapı
├── OkrManagement.Common/             # sabitler ve enum'lar
├── OkrManagement.Tests/              # integration testleri
├── OkrManagement.Web/                # React SPA
└── okr_mobile/                       # Flutter mobil uygulama
```

## Yerelde çalıştırma

Gereksinimler: .NET 9 SDK, Node.js 22+, Flutter (yalnızca mobil için).

```bash
# API (JWT anahtarı ve başlangıç hesaplarının şifresi user-secrets ile tanımlanır)
dotnet user-secrets set "JWTAuth:SecretKey" "<en-az-32-karakter>" --project OkrManagement.Api
dotnet user-secrets set "Seed:Password" "<sifre>" --project OkrManagement.Api
dotnet run --project OkrManagement.Api

# İsteğe bağlı: dört kurgusal demo şirket (Logo, Eczacıbaşı, Danone, Henkel)
# ve OKR'ları; kişiler ve görevleri docs/demo-data.md içinde.
dotnet user-secrets set "Seed:DemoData" "true" --project OkrManagement.Api
dotnet user-secrets set "Seed:DemoPassword" "<sifre>" --project OkrManagement.Api
# Giriş ekranında şifresiz demo girişi
dotnet user-secrets set "Demo:LoginEnabled" "true" --project OkrManagement.Api

# Web
cd OkrManagement.Web
npm install
npm run dev

# Mobil
cd okr_mobile
flutter pub get
flutter run
```

İlk açılışta veritabanı migration'ları otomatik uygulanır.

## Testler

```bash
dotnet test OkrManagement.sln          # API integration testleri
cd OkrManagement.Web && npm test       # web testleri
cd okr_mobile && flutter test          # mobil testler
```

CI, API testlerini SQLite ve PostgreSQL üzerinde ayrı ayrı çalıştırır.

## Canlı ortam

| Bileşen | Adres / servis |
|---|---|
| Web | https://okrmanagementsystem.onrender.com |
| API | https://okr-api-83lt.onrender.com (`/health`) |
| Veritabanı | Supabase Postgres (eu-central-1, session pooler) |
| E-posta | Brevo transactional API |

Servisler `render.yaml` blueprint'i ile Render'da (Frankfurt) çalışır; gizli
değerler (`ConnectionStrings__OkrManagementContext`, `Seed__Password`,
`Email__Brevo__ApiKey` vb.) Render ortam değişkenlerinde tutulur. Ücretsiz planda
servis boşta uyur; ilk istek ~50 sn sürebilir. Brevo API anahtarı 90 gün
kullanılmazsa devre dışı kalır.

Mobil uygulamayı canlı API'ye bağlamak için:

```bash
cd okr_mobile && flutter run --dart-define=API_BASE_URL=https://okr-api-83lt.onrender.com/api/
```

## Demo verisi

Demo şirketlerindeki kişiler, hedefler ve rakamlar kurgudur. Şirket adları yalnızca
örnek tanıdık gelsin diye kullanılmıştır; projenin bu şirketlerle bir bağı yoktur ve
onlar tarafından desteklenmez. Adlar ve markalar sahiplerine aittir.

## Lisans

[MIT](LICENSE)
