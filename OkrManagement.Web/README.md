# OkrManagement.Web

OKR Management sisteminin React arayüzü. `OkrManagement.Api` ile REST üzerinden
konuşur; kimlik doğrulama JWT ile yapılır.

Kurulum ve backend adımları için kök dizindeki [README](../README.md) dosyasına bakın.

## Çalıştırma

```bash
npm install
npm run dev      # http://localhost:5173
npm run build    # üretim derlemesi -> dist/
npm run lint
```

Backend'in `http://localhost:5180` adresinde çalışıyor olması gerekir.

## Yapı

```
src/
├── components/
│   ├── Auth/ProtectedRoute.jsx   # oturum gerektiren rotalar
│   ├── Layout/                   # MainLayout, Sidebar
│   └── OKR/                      # OKRCard, ProgressBar, StatsCard
├── pages/                        # Dashboard, CompanyOKRs, TeamOKRs,
│                                 # UserOKRs, OrganizationTree, AdminPanel, Login
├── services/                     # her API kaynağı için bir servis
│   ├── axiosInstance.js          # base URL, token enjeksiyonu, 401 yakalama
│   └── authService.js            # login, token saklama, claim okuma
├── context/AuthContext.jsx       # oturum durumu, hasRole / hasPermission
└── config/api.js                 # API adresi ve demo veri
```

## Yetkilendirme

`AuthContext` token içindeki claim'leri okur:

- `hasRole('Admin')` — rol kontrolü
- `hasPermission('Users.Edit')` — granüler izin kontrolü

İzin listesi backend'deki
[`AppPolicies.cs`](../OkrManagement.Common/Security/AppPolicies.cs) ile
uyumlu kalmalıdır.

## Bilinen teknik borç

- `pages/AdminPanel/AdminPanel.jsx` tek dosyada 1400+ satır; sekme ve modal
  bileşenlerine bölünmeli.
- Her sayfa kendi `loading` / `error` durumunu elle yönetiyor; ortak bir
  `useApi` hook'una toplanmalı.
- API adresi `config/api.js` içinde sabit; `import.meta.env.VITE_API_URL`
  ile ortam değişkenine taşınmalı.
- `MOCK_MODE` demo verisi (açık parolalar dahil) üretim bundle'ına giriyor;
  ayrı bir modüle alınıp dinamik import edilmeli.
