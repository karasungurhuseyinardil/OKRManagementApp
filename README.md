# OKR Management

Kurumsal OKR (Objectives and Key Results) yönetim sistemi. Şirket hedeflerinden
departman ve bireysel hedeflere inen bir hiyerarşi, key result takibi, ilerleme
geçmişi, öneri akışı, bildirimler, raporlama ve rol/izin tabanlı yetkilendirme
içerir. Web ve mobil istemciler aynı API'yi kullanır.

## Teknolojiler

| Katman | Teknoloji |
|---|---|
| Backend | ASP.NET Core 9 · Entity Framework Core 9 · JWT |
| Veritabanı | SQLite (yerel geliştirme) · PostgreSQL |
| Web | React 19 · Vite 7 · React Router 7 · Axios |
| Mobil | Flutter |

## Özellikler

- **Hedef hiyerarşisi:** şirket → departman → bireysel hedefler ve key result'lar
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
- **Yetkilendirme:** roller ve `Modül.Aksiyon` biçiminde granüler izinler
- **Şifre sıfırlama:** e-postayla gönderilen tek kullanımlık bağlantı ile
- **Mobil uygulama:** webdeki tüm ekranlar (CSV dışa aktarma hariç) iOS ve
  Android'de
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

Gereksinimler: .NET 9 SDK, Node.js 18+, Flutter (yalnızca mobil için).

```bash
# API (JWT anahtarı ve başlangıç hesaplarının şifresi user-secrets ile tanımlanır)
dotnet user-secrets init --project OkrManagement.Api
dotnet user-secrets set "JWTAuth:SecretKey" "<en-az-32-karakter>" --project OkrManagement.Api
dotnet user-secrets set "Seed:Password" "<sifre>" --project OkrManagement.Api
dotnet run --project OkrManagement.Api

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
dotnet test OkrManagement.sln      # API integration testleri
cd okr_mobile && flutter test      # mobil testler
```
