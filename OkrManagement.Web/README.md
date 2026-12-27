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
npm test         # Vitest
```

Backend'in `http://localhost:5180` adresinde çalışıyor olması gerekir.

API adresi derleme sırasında `VITE_API_BASE_URL` ile değiştirilir
(örneğin `https://okr-api-83lt.onrender.com/api`).
Canlı site: https://okrmanagementsystem.onrender.com

## Yapı

```
src/
├── components/
│   ├── Auth/       # oturum gerektiren rotalar
│   ├── Feedback/   # uygulama içi mesajlar ve form doğrulama
│   ├── Insights/   # trend, sağlık, hizalama ve kırılım grafikleri
│   ├── Layout/     # ana düzen, menü, şirket / dönem / dil seçiciler, bildirimler
│   └── OKR/        # OKR kartı, ilerleme çubuğu, key result düzenleme
├── pages/          # her ekran için bir klasör
├── services/       # her API kaynağı için bir servis; axiosInstance token,
│                   # dil ve şirket başlıklarını ekler, 401'de token yeniler
├── context/        # oturum, dönem, dil ve mesaj durumu
├── i18n/           # Türkçe ve İngilizce metinler
└── config/         # API adresi, izinler, şirket kapsamı
```

## Yetkilendirme

`AuthProvider` token içindeki claim'leri okur:

- `hasRole('Admin')`: rol kontrolü
- `hasPermission('Users.Edit')`: granüler izin kontrolü

Arayüz yalnızca yetkisiz işlemleri gizler; asıl kontrol API'dedir. İzin listesi
[`AppPolicies.cs`](../OkrManagement.Common/Security/AppPolicies.cs) ile uyumlu
kalmalıdır.
