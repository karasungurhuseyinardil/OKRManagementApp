# Demo data

Four fictional organisations loaded by `DemoDataSeeder` when `Seed:DemoData` is `true`.
Every person is made up; any likeness to a real employee is coincidence. Company names are
used only to make the demo recognisable: the project is not affiliated with or endorsed by
these companies, and their names and trademarks belong to their owners.

- Every account signs in with the password in `Seed:DemoPassword`.
- E-mail addresses are on `.test` domains, which never receive mail, so no invitation or
  reset e-mail can reach a real person.
- Positions are listed here only: the user record has no title field.
- Each company sees only its own people and OKRs. The administrator account sees all of
  them and can narrow the view with the company picker.

Regenerate with `python tools/demo-data/generate.py`.

## Logo Yazılım

55 people, 6 departments, 78 objectives this period.

| Department | Head |
|---|---|
| Ürün ve Teknoloji | Duygu Korkmaz |
| Satış | Elif Duman |
| Pazarlama | Doğan Tekin |
| Müşteri Başarısı ve Destek | Batuhan Karakaya |
| Finans | Aslı Başaran |
| İnsan Kaynakları | Gülşen Tekin |

### Org chart

- **Selin Kılıç**: Chief Executive Officer / Genel Müdür (CEO), `selin.kilic@logo-demo.test` (Manager role), OKRs in TR
  - **Duygu Korkmaz**: Chief Technology Officer / Teknoloji Direktörü (CTO), Ürün ve Teknoloji, `duygu.korkmaz@logo-demo.test` (Manager role), OKRs in TR
    - **Doğan Karaca**: ERP Engineering Manager / ERP Geliştirme Müdürü, Ürün ve Teknoloji, `dogan.karaca@logo-demo.test` (Manager role), OKRs in TR
      - **Yiğit Taş**: Senior Software Engineer / Kıdemli Yazılım Geliştirici, Ürün ve Teknoloji, `yigit.tas@logo-demo.test`, OKRs in TR
      - **Burak Yücel**: Senior Software Engineer / Kıdemli Yazılım Geliştirici, Ürün ve Teknoloji, `burak.yucel@logo-demo.test`, OKRs in TR
      - **Nazlı Bulut**: Software Engineer / Yazılım Geliştirici, Ürün ve Teknoloji, `nazli.bulut@logo-demo.test`, OKRs in TR
      - **Batuhan Erdoğan**: Software Engineer / Yazılım Geliştirici, Ürün ve Teknoloji, `batuhan.erdogan@logo-demo.test`, OKRs in TR
    - **Tarık Polat**: Cloud Platform Manager / Bulut Platform Müdürü, Ürün ve Teknoloji, `tarik.polat@logo-demo.test` (Manager role), OKRs in TR
      - **Ebru Demir**: DevOps Engineer / DevOps Mühendisi, Ürün ve Teknoloji, `ebru.demir@logo-demo.test`, OKRs in TR
      - **Şebnem Kara**: DevOps Engineer / DevOps Mühendisi, Ürün ve Teknoloji, `sebnem.kara@logo-demo.test`, OKRs in TR
      - **Ebru Acar**: Site Reliability Engineer / Site Güvenilirlik Mühendisi, Ürün ve Teknoloji, `ebru.acar@logo-demo.test`, OKRs in TR
    - **Sena Kara**: QA Team Lead / Kalite Güvence Takım Lideri, Ürün ve Teknoloji, `sena.kara@logo-demo.test` (Manager role), OKRs in TR
      - **Ceren Yücel**: Test Automation Engineer / Test Otomasyon Mühendisi, Ürün ve Teknoloji, `ceren.yucel@logo-demo.test`, OKRs in TR
      - **Pınar Kaya**: Test Automation Engineer / Test Otomasyon Mühendisi, Ürün ve Teknoloji, `pinar.kaya@logo-demo.test`, OKRs in TR
      - **Eren Acar**: QA Specialist / Test Uzmanı, Ürün ve Teknoloji, `eren.acar@logo-demo.test`, OKRs in TR
    - **Levent Keskin**: Mobile Engineering Lead / Mobil Geliştirme Takım Lideri, Ürün ve Teknoloji, `levent.keskin@logo-demo.test` (Manager role), OKRs in TR
      - **Damla Karakaya**: Mobile Developer / Mobil Uygulama Geliştirici, Ürün ve Teknoloji, `damla.karakaya@logo-demo.test`, OKRs in TR
      - **Irmak Bulut**: Mobile Developer / Mobil Uygulama Geliştirici, Ürün ve Teknoloji, `irmak.bulut@logo-demo.test`, OKRs in TR
  - **Elif Duman**: Sales Director / Satış Direktörü, Satış, `elif.duman@logo-demo.test` (Manager role), OKRs in TR
    - **Sinan Kılıç**: Enterprise Sales Manager / Kurumsal Satış Müdürü, Satış, `sinan.kilic@logo-demo.test` (Manager role), OKRs in TR
      - **Duygu Yavuz**: Enterprise Account Executive / Kurumsal Müşteri Yöneticisi, Satış, `duygu.yavuz@logo-demo.test`, OKRs in TR
      - **Elif Yıldırım**: Enterprise Account Executive / Kurumsal Müşteri Yöneticisi, Satış, `elif.yildirim@logo-demo.test`, OKRs in TR
      - **İlker Metin**: Enterprise Account Executive / Kurumsal Müşteri Yöneticisi, Satış, `ilker.metin@logo-demo.test`, OKRs in TR
    - **Eren Kurt**: Partner Channel Manager / İş Ortakları Kanal Müdürü, Satış, `eren.kurt@logo-demo.test` (Manager role), OKRs in TR
      - **Gizem Aslan**: Partner Development Specialist / İş Ortağı Geliştirme Uzmanı, Satış, `gizem.aslan@logo-demo.test`, OKRs in TR
      - **Can Polat**: Partner Development Specialist / İş Ortağı Geliştirme Uzmanı, Satış, `can.polat@logo-demo.test`, OKRs in TR
      - **Sinan Arslan**: Partner Development Specialist / İş Ortağı Geliştirme Uzmanı, Satış, `sinan.arslan@logo-demo.test`, OKRs in TR
  - **Doğan Tekin**: Marketing Director / Pazarlama Direktörü, Pazarlama, `dogan.tekin@logo-demo.test` (Manager role), OKRs in TR
    - **Mustafa Karaca**: Digital Marketing Manager / Dijital Pazarlama Müdürü, Pazarlama, `mustafa.karaca@logo-demo.test` (Manager role), OKRs in TR
      - **Şebnem Kalkan**: Performance Marketing Specialist / Performans Pazarlama Uzmanı, Pazarlama, `sebnem.kalkan@logo-demo.test`, OKRs in TR
      - **Koray Erol**: Content Marketing Specialist / İçerik Pazarlama Uzmanı, Pazarlama, `koray.erol@logo-demo.test`, OKRs in TR
    - **Emre Sezer**: Product Marketing Manager / Ürün Pazarlama Müdürü, Pazarlama, `emre.sezer@logo-demo.test` (Manager role), OKRs in TR
      - **Deniz Vural**: Product Marketing Specialist / Ürün Pazarlama Uzmanı, Pazarlama, `deniz.vural@logo-demo.test`, OKRs in TR
      - **Batuhan Şahin**: Product Marketing Specialist / Ürün Pazarlama Uzmanı, Pazarlama, `batuhan.sahin@logo-demo.test`, OKRs in TR
  - **Batuhan Karakaya**: Customer Experience Director / Müşteri Deneyimi Direktörü, Müşteri Başarısı ve Destek, `batuhan.karakaya@logo-demo.test` (Manager role), OKRs in TR
    - **Mehmet Ünal**: Technical Support Manager / Teknik Destek Müdürü, Müşteri Başarısı ve Destek, `mehmet.unal@logo-demo.test` (Manager role), OKRs in TR
      - **Buse Ural**: Technical Support Specialist / Teknik Destek Uzmanı, Müşteri Başarısı ve Destek, `buse.ural@logo-demo.test`, OKRs in TR
      - **Ozan Yavuz**: Technical Support Specialist / Teknik Destek Uzmanı, Müşteri Başarısı ve Destek, `ozan.yavuz@logo-demo.test`, OKRs in TR
      - **Arda Metin**: Technical Support Specialist / Teknik Destek Uzmanı, Müşteri Başarısı ve Destek, `arda.metin@logo-demo.test`, OKRs in TR
    - **İpek Işık**: Customer Success Lead / Müşteri Başarısı Takım Lideri, Müşteri Başarısı ve Destek, `ipek.isik@logo-demo.test` (Manager role), OKRs in TR
      - **Batuhan Aktaş**: Customer Success Manager / Müşteri Başarısı Yöneticisi, Müşteri Başarısı ve Destek, `batuhan.aktas@logo-demo.test`, OKRs in TR
      - **Selin Bozkurt**: Customer Success Manager / Müşteri Başarısı Yöneticisi, Müşteri Başarısı ve Destek, `selin.bozkurt@logo-demo.test`, OKRs in TR
  - **Aslı Başaran**: Chief Financial Officer / Finans Direktörü (CFO), Finans, `asli.basaran@logo-demo.test` (Manager role), OKRs in TR
    - **Koray Kaplan**: FP&A Manager / Finansal Planlama ve Analiz Müdürü, Finans, `koray.kaplan@logo-demo.test` (Manager role), OKRs in TR
      - **Gülşen Erol**: Financial Analyst / Finansal Analist, Finans, `gulsen.erol@logo-demo.test`, OKRs in TR
      - **Onur Vural**: Financial Analyst / Finansal Analist, Finans, `onur.vural@logo-demo.test`, OKRs in TR
    - **Gülşen Şimşek**: Accounting Manager / Muhasebe Müdürü, Finans, `gulsen.simsek@logo-demo.test` (Manager role), OKRs in TR
      - **Selin Kaya**: Accounting Specialist / Muhasebe Uzmanı, Finans, `selin.kaya@logo-demo.test`, OKRs in TR
      - **Eren Doğan**: Accounting Specialist / Muhasebe Uzmanı, Finans, `eren.dogan@logo-demo.test`, OKRs in TR
  - **Gülşen Tekin**: HR Director / İnsan Kaynakları Direktörü, İnsan Kaynakları, `gulsen.tekin@logo-demo.test` (Manager role), OKRs in TR
    - **Şebnem Cengiz**: Talent Acquisition Manager / Yetenek Kazanımı Müdürü, İnsan Kaynakları, `sebnem.cengiz@logo-demo.test` (Manager role), OKRs in TR
      - **Aslı Bozkurt**: Technical Recruiter / Teknik İşe Alım Uzmanı, İnsan Kaynakları, `asli.bozkurt@logo-demo.test`, OKRs in TR
      - **Selim Aydın**: Technical Recruiter / Teknik İşe Alım Uzmanı, İnsan Kaynakları, `selim.aydin@logo-demo.test`, OKRs in TR
    - **Emre Öztürk**: Learning & Development Lead / Eğitim ve Gelişim Takım Lideri, İnsan Kaynakları, `emre.ozturk@logo-demo.test` (Manager role), OKRs in TR
      - **Emre Acar**: L&D Specialist / Eğitim Uzmanı, İnsan Kaynakları, `emre.acar@logo-demo.test`, OKRs in TR

## Eczacıbaşı

61 people, 7 departments, 84 objectives this period.

| Department | Head |
|---|---|
| Yapı Ürünleri | Serkan Cengiz |
| Tüketim Ürünleri | Şebnem Uysal |
| Sağlık | Deniz Önal |
| Kalite ve Sürdürülebilirlik | Ahmet Kara |
| Finans | Esra Sezer |
| İnsan Kaynakları | Murat Aktaş |
| Bilgi Teknolojileri | Buse Çakır |

### Org chart

- **Cem Bulut**: Group CEO / Topluluk CEO'su, `cem.bulut@eczacibasi-demo.test` (Manager role), OKRs in TR
  - **Serkan Cengiz**: President, Building Products / Yapı Ürünleri Grubu Başkanı, Yapı Ürünleri, `serkan.cengiz@eczacibasi-demo.test` (Manager role), OKRs in TR
    - **İpek Bulut**: Ceramics Production Director / Seramik Üretim Direktörü, Yapı Ürünleri, `ipek.bulut@eczacibasi-demo.test` (Manager role), OKRs in TR
      - **Buse Güneş**: Bozüyük Plant Manager / Bozüyük Fabrika Müdürü, Yapı Ürünleri, `buse.gunes@eczacibasi-demo.test` (Manager role), OKRs in TR
        - **Ozan Demir**: Production Engineer / Üretim Mühendisi, Yapı Ürünleri, `ozan.demir@eczacibasi-demo.test`, OKRs in TR
        - **Melis Koç**: Production Engineer / Üretim Mühendisi, Yapı Ürünleri, `melis.koc@eczacibasi-demo.test`, OKRs in TR
        - **Eren Altun**: Maintenance Planner / Bakım Planlama Uzmanı, Yapı Ürünleri, `eren.altun@eczacibasi-demo.test`, OKRs in TR
      - **Sinan Başaran**: Process Engineering Manager / Proses Geliştirme Müdürü, Yapı Ürünleri, `sinan.basaran@eczacibasi-demo.test` (Manager role), OKRs in TR
        - **Batuhan Yılmaz**: Process Engineer / Proses Mühendisi, Yapı Ürünleri, `batuhan.yilmaz@eczacibasi-demo.test`, OKRs in TR
        - **Yiğit Kurt**: Process Engineer / Proses Mühendisi, Yapı Ürünleri, `yigit.kurt@eczacibasi-demo.test`, OKRs in TR
    - **Emre Öztürk**: Domestic Sales Manager / Yurt İçi Satış Müdürü, Yapı Ürünleri, `emre.ozturk@eczacibasi-demo.test` (Manager role), OKRs in TR
      - **Kaan Sarı**: Regional Sales Manager / Bölge Satış Müdürü, Yapı Ürünleri, `kaan.sari@eczacibasi-demo.test`, OKRs in TR
      - **Gökhan Acar**: Regional Sales Manager / Bölge Satış Müdürü, Yapı Ürünleri, `gokhan.acar@eczacibasi-demo.test`, OKRs in TR
      - **Ece Demir**: Dealer Development Specialist / Bayi Geliştirme Uzmanı, Yapı Ürünleri, `ece.demir@eczacibasi-demo.test`, OKRs in TR
    - **Cem Koç**: Export Manager / İhracat Müdürü, Yapı Ürünleri, `cem.koc@eczacibasi-demo.test` (Manager role), OKRs in TR
      - **Ece Kaplan**: Export Area Manager / İhracat Bölge Yöneticisi, Yapı Ürünleri, `ece.kaplan@eczacibasi-demo.test`, OKRs in TR
      - **Doğan Çetin**: Export Area Manager / İhracat Bölge Yöneticisi, Yapı Ürünleri, `dogan.cetin@eczacibasi-demo.test`, OKRs in TR
  - **Şebnem Uysal**: President, Consumer Products / Tüketim Ürünleri Grubu Başkanı, Tüketim Ürünleri, `sebnem.uysal@eczacibasi-demo.test` (Manager role), OKRs in TR
    - **Pınar Göçmen**: Tissue Plant Manager / Kâğıt Ürünleri Fabrika Müdürü, Tüketim Ürünleri, `pinar.gocmen@eczacibasi-demo.test` (Manager role), OKRs in TR
      - **Duygu Güler**: Shift Engineer / Vardiya Mühendisi, Tüketim Ürünleri, `duygu.guler@eczacibasi-demo.test`, OKRs in TR
      - **Hande Duman**: Shift Engineer / Vardiya Mühendisi, Tüketim Ürünleri, `hande.duman@eczacibasi-demo.test`, OKRs in TR
      - **Batuhan Kılıç**: Production Planner / Üretim Planlama Uzmanı, Tüketim Ürünleri, `batuhan.kilic@eczacibasi-demo.test`, OKRs in TR
    - **Umut Özdemir**: Brand Manager / Marka Müdürü, Tüketim Ürünleri, `umut.ozdemir@eczacibasi-demo.test` (Manager role), OKRs in TR
      - **Elif Aydın**: Senior Brand Executive / Kıdemli Marka Uzmanı, Tüketim Ürünleri, `elif.aydin@eczacibasi-demo.test`, OKRs in TR
      - **Furkan Uçar**: Brand Executive / Marka Uzmanı, Tüketim Ürünleri, `furkan.ucar@eczacibasi-demo.test`, OKRs in TR
    - **Nilay Tuncer**: Modern Trade Sales Manager / Modern Kanal Satış Müdürü, Tüketim Ürünleri, `nilay.tuncer@eczacibasi-demo.test` (Manager role), OKRs in TR
      - **Kerem Sezer**: Key Account Manager / Kilit Müşteri Yöneticisi, Tüketim Ürünleri, `kerem.sezer@eczacibasi-demo.test`, OKRs in TR
      - **Bahar Berber**: Key Account Manager / Kilit Müşteri Yöneticisi, Tüketim Ürünleri, `bahar.berber@eczacibasi-demo.test`, OKRs in TR
  - **Deniz Önal**: President, Healthcare / Sağlık Grubu Başkanı, Sağlık, `deniz.onal@eczacibasi-demo.test` (Manager role), OKRs in TR
    - **Yasemin Şimşek**: Regulatory Affairs Manager / Ruhsatlandırma Müdürü, Sağlık, `yasemin.simsek@eczacibasi-demo.test` (Manager role), OKRs in TR
      - **Pınar Ateş**: Regulatory Affairs Specialist / Ruhsatlandırma Uzmanı, Sağlık, `pinar.ates@eczacibasi-demo.test`, OKRs in TR
      - **Aslı Özdemir**: Regulatory Affairs Specialist / Ruhsatlandırma Uzmanı, Sağlık, `asli.ozdemir@eczacibasi-demo.test`, OKRs in TR
    - **Tarık Bozkurt**: Hospital Channel Sales Manager / Hastane Kanalı Satış Müdürü, Sağlık, `tarik.bozkurt@eczacibasi-demo.test` (Manager role), OKRs in TR
      - **Ali Korkmaz**: Medical Sales Representative / Ürün Satış Temsilcisi, Sağlık, `ali.korkmaz@eczacibasi-demo.test`, OKRs in TR
      - **Bahar Avcı**: Medical Sales Representative / Ürün Satış Temsilcisi, Sağlık, `bahar.avci@eczacibasi-demo.test`, OKRs in TR
    - **Nilay Taş**: R&D Formulation Manager / Ar-Ge Formülasyon Müdürü, Sağlık, `nilay.tas@eczacibasi-demo.test` (Manager role), OKRs in TR
      - **Nilay Polat**: Formulation Scientist / Formülasyon Uzmanı, Sağlık, `nilay.polat@eczacibasi-demo.test`, OKRs in TR
      - **Ayşe Demir**: Formulation Scientist / Formülasyon Uzmanı, Sağlık, `ayse.demir@eczacibasi-demo.test`, OKRs in TR
  - **Ahmet Kara**: Quality & Sustainability Director / Kalite ve Sürdürülebilirlik Direktörü, Kalite ve Sürdürülebilirlik, `ahmet.kara@eczacibasi-demo.test` (Manager role), OKRs in TR
    - **Aslı Duman**: Quality Systems Manager / Kalite Yönetim Sistemleri Müdürü, Kalite ve Sürdürülebilirlik, `asli.duman@eczacibasi-demo.test` (Manager role), OKRs in TR
      - **Ahmet Eren**: Quality Assurance Specialist / Kalite Güvence Uzmanı, Kalite ve Sürdürülebilirlik, `ahmet.eren@eczacibasi-demo.test`, OKRs in TR
      - **Aslı Aktaş**: Quality Assurance Specialist / Kalite Güvence Uzmanı, Kalite ve Sürdürülebilirlik, `asli.aktas@eczacibasi-demo.test`, OKRs in TR
    - **Sinan Ünal**: Sustainability Manager / Sürdürülebilirlik Müdürü, Kalite ve Sürdürülebilirlik, `sinan.unal@eczacibasi-demo.test` (Manager role), OKRs in TR
      - **Hande Sarı**: Environment & Energy Specialist / Çevre ve Enerji Uzmanı, Kalite ve Sürdürülebilirlik, `hande.sari@eczacibasi-demo.test`, OKRs in TR
      - **Can Dinç**: Environment & Energy Specialist / Çevre ve Enerji Uzmanı, Kalite ve Sürdürülebilirlik, `can.dinc@eczacibasi-demo.test`, OKRs in TR
  - **Esra Sezer**: Chief Financial Officer / Mali İşler Direktörü (CFO), Finans, `esra.sezer@eczacibasi-demo.test` (Manager role), OKRs in TR
    - **Selim Başaran**: Financial Control Manager / Finansal Kontrol Müdürü, Finans, `selim.basaran@eczacibasi-demo.test` (Manager role), OKRs in TR
      - **Aslı Aslan**: Controller / Kontrol Uzmanı, Finans, `asli.aslan@eczacibasi-demo.test`, OKRs in TR
      - **Tolga Yıldız**: Controller / Kontrol Uzmanı, Finans, `tolga.yildiz@eczacibasi-demo.test`, OKRs in TR
    - **Şebnem Aktaş**: Treasury Manager / Hazine Müdürü, Finans, `sebnem.aktas@eczacibasi-demo.test` (Manager role), OKRs in TR
      - **Deniz Duman**: Treasury Specialist / Hazine Uzmanı, Finans, `deniz.duman@eczacibasi-demo.test`, OKRs in TR
  - **Murat Aktaş**: HR Director / İnsan Kaynakları Direktörü, İnsan Kaynakları, `murat.aktas@eczacibasi-demo.test` (Manager role), OKRs in TR
    - **Derya Korkmaz**: Recruitment Manager / İşe Alım Müdürü, İnsan Kaynakları, `derya.korkmaz@eczacibasi-demo.test` (Manager role), OKRs in TR
      - **İlker Vural**: Recruitment Specialist / İşe Alım Uzmanı, İnsan Kaynakları, `ilker.vural@eczacibasi-demo.test`, OKRs in TR
      - **İpek Zengin**: Recruitment Specialist / İşe Alım Uzmanı, İnsan Kaynakları, `ipek.zengin@eczacibasi-demo.test`, OKRs in TR
    - **Ali Aktaş**: Organisational Development Manager / Organizasyonel Gelişim Müdürü, İnsan Kaynakları, `ali.aktas@eczacibasi-demo.test` (Manager role), OKRs in TR
      - **Kerem Aslan**: Talent Management Specialist / Yetenek Yönetimi Uzmanı, İnsan Kaynakları, `kerem.aslan@eczacibasi-demo.test`, OKRs in TR
  - **Buse Çakır**: Chief Information Officer / Bilgi Teknolojileri Direktörü (CIO), Bilgi Teknolojileri, `buse.cakir@eczacibasi-demo.test` (Manager role), OKRs in TR
    - **Eren Metin**: Digital Transformation Manager / Dijital Dönüşüm Müdürü, Bilgi Teknolojileri, `eren.metin@eczacibasi-demo.test` (Manager role), OKRs in TR
      - **Yasemin Şahin**: Business Analyst / İş Analisti, Bilgi Teknolojileri, `yasemin.sahin@eczacibasi-demo.test`, OKRs in TR
      - **Melis Kaya**: Data Analyst / Veri Analisti, Bilgi Teknolojileri, `melis.kaya@eczacibasi-demo.test`, OKRs in TR

## Danone Türkiye

61 people, 9 departments, 83 objectives this period.

| Department | Head |
|---|---|
| Ticari Operasyonlar | Ayşe Vural |
| Pazarlama | Bahar Erdoğan |
| Üretim ve Kalite | Tuğba Şimşek |
| Cluster Supply Chain | Sanne Bakker |
| Cluster Finance | Gökhan Göçmen |
| İnsan Kaynakları | Yasemin Sezer |
| Germany Commercial | Anna Meyer |
| France R&D and Quality Liaison | Antoine Moreau |
| Gulf and Export | Rania Al Mansoori |

### Org chart

- **Şebnem Dinç**: General Manager, Türkiye & Middle East Cluster / Türkiye ve Orta Doğu Cluster Genel Müdürü, `sebnem.dinc@danone-demo.test` (Manager role), OKRs in EN
  - **Ayşe Vural**: Commercial Director / Ticari Direktör, Ticari Operasyonlar, `ayse.vural@danone-demo.test` (Manager role), OKRs in TR
    - **Gökhan Gök**: Traditional Trade Sales Manager / Geleneksel Kanal Satış Müdürü, Ticari Operasyonlar, `gokhan.gok@danone-demo.test` (Manager role), OKRs in TR
      - **Burak Dinç**: Area Sales Supervisor / Bölge Satış Şefi, Ticari Operasyonlar, `burak.dinc@danone-demo.test`, OKRs in TR
      - **Levent Polat**: Area Sales Supervisor / Bölge Satış Şefi, Ticari Operasyonlar, `levent.polat@danone-demo.test`, OKRs in TR
      - **Ayşe Arslan**: Sales Representative / Satış Temsilcisi, Ticari Operasyonlar, `ayse.arslan@danone-demo.test`, OKRs in TR
    - **Yasemin Coşkun**: Modern Trade Sales Manager / Modern Kanal Satış Müdürü, Ticari Operasyonlar, `yasemin.coskun@danone-demo.test` (Manager role), OKRs in TR
      - **Gökhan Aydın**: Key Account Manager / Kilit Müşteri Yöneticisi, Ticari Operasyonlar, `gokhan.aydin@danone-demo.test`, OKRs in TR
      - **Ozan Dinç**: Key Account Manager / Kilit Müşteri Yöneticisi, Ticari Operasyonlar, `ozan.dinc@danone-demo.test`, OKRs in TR
  - **Bahar Erdoğan**: Marketing Director / Pazarlama Direktörü, Pazarlama, `bahar.erdogan@danone-demo.test` (Manager role), OKRs in TR
    - **Selin Aydın**: Dairy Brand Manager / Süt Ürünleri Marka Müdürü, Pazarlama, `selin.aydin@danone-demo.test` (Manager role), OKRs in TR
      - **Alper Şahin**: Brand Executive / Marka Uzmanı, Pazarlama, `alper.sahin@danone-demo.test`, OKRs in TR
      - **Kaan Doğan**: Brand Executive / Marka Uzmanı, Pazarlama, `kaan.dogan@danone-demo.test`, OKRs in TR
    - **Arda Yıldırım**: Waters Brand Manager / Su Kategorisi Marka Müdürü, Pazarlama, `arda.yildirim@danone-demo.test` (Manager role), OKRs in TR
      - **Hande Ural**: Brand Executive / Marka Uzmanı, Pazarlama, `hande.ural@danone-demo.test`, OKRs in TR
      - **Yiğit Altun**: Consumer Insights Specialist / Tüketici İçgörü Uzmanı, Pazarlama, `yigit.altun@danone-demo.test`, OKRs in TR
  - **Tuğba Şimşek**: Plant Director / Fabrika Direktörü, Üretim ve Kalite, `tugba.simsek@danone-demo.test` (Manager role), OKRs in TR
    - **Gizem Dinç**: Lüleburgaz Production Manager / Lüleburgaz Üretim Müdürü, Üretim ve Kalite, `gizem.dinc@danone-demo.test` (Manager role), OKRs in TR
      - **Pınar Çelik**: Production Supervisor / Üretim Şefi, Üretim ve Kalite, `pinar.celik@danone-demo.test`, OKRs in TR
      - **Selin Arslan**: Production Supervisor / Üretim Şefi, Üretim ve Kalite, `selin.arslan@danone-demo.test`, OKRs in TR
      - **Hakan Duman**: Maintenance Engineer / Bakım Mühendisi, Üretim ve Kalite, `hakan.duman@danone-demo.test`, OKRs in TR
    - **Özge Gök**: Quality Assurance Manager / Kalite Güvence Müdürü, Üretim ve Kalite, `ozge.gok@danone-demo.test` (Manager role), OKRs in TR
      - **Elif Sezer**: Quality Control Specialist / Kalite Kontrol Uzmanı, Üretim ve Kalite, `elif.sezer@danone-demo.test`, OKRs in TR
      - **Doğan Kaplan**: Quality Control Specialist / Kalite Kontrol Uzmanı, Üretim ve Kalite, `dogan.kaplan@danone-demo.test`, OKRs in TR
  - **Sanne Bakker**: Cluster Supply Chain Director / Tedarik Zinciri Cluster Direktörü, Cluster Supply Chain, Netherlands, `sanne.bakker@danone-demo.test` (Manager role), OKRs in EN
    - **Ebru Eren**: Demand Planning Manager / Talep Planlama Müdürü, Cluster Supply Chain, `ebru.eren@danone-demo.test` (Manager role), OKRs in EN
      - **Ali Metin**: Demand Planner / Talep Planlama Uzmanı, Cluster Supply Chain, `ali.metin@danone-demo.test`, OKRs in TR
      - **Femke Jansen**: Demand Planner / Talep Planlama Uzmanı, Cluster Supply Chain, Netherlands, `femke.jansen@danone-demo.test`, OKRs in EN
    - **Erkan Korkmaz**: Logistics Manager / Lojistik Müdürü, Cluster Supply Chain, `erkan.korkmaz@danone-demo.test` (Manager role), OKRs in EN
      - **Hande Avcı**: Warehouse Operations Supervisor / Depo Operasyon Şefi, Cluster Supply Chain, `hande.avci@danone-demo.test`, OKRs in TR
      - **Tuğba Kara**: Distribution Planner / Dağıtım Planlama Uzmanı, Cluster Supply Chain, `tugba.kara@danone-demo.test`, OKRs in TR
  - **Gökhan Göçmen**: Cluster Chief Financial Officer / Finans Direktörü (CFO), Cluster Finance, `gokhan.gocmen@danone-demo.test` (Manager role), OKRs in TR
    - **Arda Gündoğdu**: FP&A Manager / Finansal Planlama Müdürü, Cluster Finance, `arda.gundogdu@danone-demo.test` (Manager role), OKRs in TR
      - **Alper Dinç**: Financial Analyst / Finansal Analist, Cluster Finance, `alper.dinc@danone-demo.test`, OKRs in TR
      - **Duygu Yılmaz**: Financial Analyst / Finansal Analist, Cluster Finance, `duygu.yilmaz@danone-demo.test`, OKRs in TR
    - **Ebru Uçar**: Controlling Manager / Controlling Manager, Cluster Finance, `ebru.ucar@danone-demo.test` (Manager role), OKRs in TR
      - **Julia Schneider**: Controller / Controller, Cluster Finance, Germany, `julia.schneider@danone-demo.test`, OKRs in EN
      - **Duygu Cengiz**: Cost Controller / Maliyet Kontrol Uzmanı, Cluster Finance, `duygu.cengiz@danone-demo.test`, OKRs in TR
  - **Yasemin Sezer**: HR Director / İnsan Kaynakları Direktörü, İnsan Kaynakları, `yasemin.sezer@danone-demo.test` (Manager role), OKRs in TR
    - **Sinan Başaran**: Talent & Culture Manager / Yetenek ve Kültür Müdürü, İnsan Kaynakları, `sinan.basaran@danone-demo.test` (Manager role), OKRs in TR
      - **Onur Önal**: HR Business Partner / İK İş Ortağı, İnsan Kaynakları, `onur.onal@danone-demo.test`, OKRs in TR
      - **Emre Kalkan**: HR Business Partner / İK İş Ortağı, İnsan Kaynakları, `emre.kalkan@danone-demo.test`, OKRs in TR
  - **Anna Meyer**: Country Manager Germany / Country Manager Germany, Germany Commercial, Germany, `anna.meyer@danone-demo.test` (Manager role), OKRs in EN
    - **Tobias Richter**: Head of Key Accounts / Head of Key Accounts, Germany Commercial, Germany, `tobias.richter@danone-demo.test` (Manager role), OKRs in EN
      - **Lena Hoffmann**: Key Account Manager / Key Account Manager, Germany Commercial, Germany, `lena.hoffmann@danone-demo.test`, OKRs in EN
      - **Lena Schmidt**: Key Account Manager / Key Account Manager, Germany Commercial, Germany, `lena.schmidt@danone-demo.test`, OKRs in EN
    - **Anna Becker**: Trade Marketing Manager / Trade Marketing Manager, Germany Commercial, Germany, `anna.becker@danone-demo.test` (Manager role), OKRs in EN
      - **Sabine Hoffmann**: Trade Marketing Executive / Trade Marketing Executive, Germany Commercial, Germany, `sabine.hoffmann@danone-demo.test`, OKRs in EN
  - **Antoine Moreau**: Head of Nutrition Research / Head of Nutrition Research, France R&D and Quality Liaison, France, `antoine.moreau@danone-demo.test` (Manager role), OKRs in EN
    - **Juliette Mercier**: Product Development Lead / Product Development Lead, France R&D and Quality Liaison, France, `juliette.mercier@danone-demo.test` (Manager role), OKRs in EN
      - **Juliette Martin**: Nutrition Scientist / Nutrition Scientist, France R&D and Quality Liaison, France, `juliette.martin@danone-demo.test`, OKRs in EN
      - **Nicolas Lefebvre**: Nutrition Scientist / Nutrition Scientist, France R&D and Quality Liaison, France, `nicolas.lefebvre@danone-demo.test`, OKRs in EN
    - **Élodie Rousseau**: Food Safety Liaison Manager / Food Safety Liaison Manager, France R&D and Quality Liaison, France, `elodie.rousseau@danone-demo.test` (Manager role), OKRs in EN
      - **Pauline Dubois**: Regulatory Specialist / Regulatory Specialist, France R&D and Quality Liaison, France, `pauline.dubois@danone-demo.test`, OKRs in EN
  - **Rania Al Mansoori**: Head of Gulf & Export / Head of Gulf & Export, Gulf and Export, United Arab Emirates, `rania.almansoori@danone-demo.test` (Manager role), OKRs in EN
    - **Omar Al Mansoori**: Export Sales Manager GCC / Export Sales Manager GCC, Gulf and Export, United Arab Emirates, `omar.almansoori@danone-demo.test` (Manager role), OKRs in EN
      - **Omar Khoury**: Distributor Development Manager / Distributor Development Manager, Gulf and Export, United Arab Emirates, `omar.khoury@danone-demo.test`, OKRs in EN
      - **Rashid Khoury**: Distributor Development Manager / Distributor Development Manager, Gulf and Export, United Arab Emirates, `rashid.khoury@danone-demo.test`, OKRs in EN
    - **Noura Hamdan**: Export Operations Lead / Export Operations Lead, Gulf and Export, United Arab Emirates, `noura.hamdan@danone-demo.test` (Manager role), OKRs in EN
      - **Nadine Haddad**: Export Coordinator / Export Coordinator, Gulf and Export, United Arab Emirates, `nadine.haddad@danone-demo.test`, OKRs in EN
      - **Kerem Berber**: Export Operations Specialist / İhracat Operasyon Uzmanı, Gulf and Export, `kerem.berber@danone-demo.test`, OKRs in EN

## Henkel USA

60 people, 7 departments, 78 objectives this period.

| Department | Head |
|---|---|
| Adhesive Technologies | Elizabeth Adams |
| Consumer Brands | Jennifer Moore |
| Operations | Maria Moore |
| Finance | Maria White |
| People and Culture | Joshua Anderson |
| Digital and IT | Derek Foster |
| Sustainability | Ashley Walker |

### Org chart

- **Jessica Phillips**: President & CEO, Henkel USA / Başkan ve CEO, Henkel ABD, `jessica.phillips@henkel-demo.test` (Manager role), OKRs in EN
  - **Elizabeth Adams**: President, Adhesive Technologies / Başkan, Yapıştırıcı Teknolojileri, Adhesive Technologies, `elizabeth.adams@henkel-demo.test` (Manager role), OKRs in EN
    - **Michael Cook**: Director, Industrial Assembly / Direktör, Endüstriyel Montaj, Adhesive Technologies, `michael.cook@henkel-demo.test` (Manager role), OKRs in EN
      - **Emily Adams**: Regional Sales Manager, Midwest / Bölge Satış Müdürü, Ortabatı, Adhesive Technologies, `emily.adams@henkel-demo.test` (Manager role), OKRs in EN
        - **Jordan Parker**: Account Manager / Hesap Yöneticisi, Adhesive Technologies, `jordan.parker@henkel-demo.test`, OKRs in EN
        - **Natalie Williams**: Account Manager / Hesap Yöneticisi, Adhesive Technologies, `natalie.williams@henkel-demo.test`, OKRs in EN
        - **Amanda Turner**: Technical Sales Representative / Teknik Satış Temsilcisi, Adhesive Technologies, `amanda.turner@henkel-demo.test`, OKRs in EN
      - **Madison Phillips**: Regional Sales Manager, Southeast / Bölge Satış Müdürü, Güneydoğu, Adhesive Technologies, `madison.phillips@henkel-demo.test` (Manager role), OKRs in EN
        - **Luis Young**: Account Manager / Hesap Yöneticisi, Adhesive Technologies, `luis.young@henkel-demo.test`, OKRs in EN
        - **Natalie Brooks**: Account Manager / Hesap Yöneticisi, Adhesive Technologies, `natalie.brooks@henkel-demo.test`, OKRs in EN
    - **Tyler Scott**: Director, Electronics Application Engineering / Direktör, Elektronik Uygulama Mühendisliği, Adhesive Technologies, `tyler.scott@henkel-demo.test` (Manager role), OKRs in EN
      - **Jennifer Foster**: Application Engineering Manager / Uygulama Mühendisliği Müdürü, Adhesive Technologies, `jennifer.foster@henkel-demo.test` (Manager role), OKRs in EN
        - **Elizabeth Gonzalez**: Application Engineer / Uygulama Mühendisi, Adhesive Technologies, `elizabeth.gonzalez@henkel-demo.test`, OKRs in EN
        - **Daniel Patel**: Application Engineer / Uygulama Mühendisi, Adhesive Technologies, `daniel.patel@henkel-demo.test`, OKRs in EN
        - **Stephanie Nguyen**: Application Engineer / Uygulama Mühendisi, Adhesive Technologies, `stephanie.nguyen@henkel-demo.test`, OKRs in EN
    - **Carlos Martin**: Packaging Adhesives Sales Manager / Ambalaj Yapıştırıcıları Satış Müdürü, Adhesive Technologies, `carlos.martin@henkel-demo.test` (Manager role), OKRs in EN
      - **Trevor Taylor**: Key Account Manager / Kilit Müşteri Yöneticisi, Adhesive Technologies, `trevor.taylor@henkel-demo.test`, OKRs in EN
      - **Carlos Davis**: Key Account Manager / Kilit Müşteri Yöneticisi, Adhesive Technologies, `carlos.davis@henkel-demo.test`, OKRs in EN
  - **Jennifer Moore**: President, Consumer Brands / Başkan, Tüketici Markaları, Consumer Brands, `jennifer.moore@henkel-demo.test` (Manager role), OKRs in EN
    - **Jason Jones**: Director, Laundry & Home Care Marketing / Direktör, Çamaşır ve Ev Bakımı Pazarlama, Consumer Brands, `jason.jones@henkel-demo.test` (Manager role), OKRs in EN
      - **Rebecca Rogers**: Senior Brand Manager / Kıdemli Marka Müdürü, Consumer Brands, `rebecca.rogers@henkel-demo.test` (Manager role), OKRs in EN
        - **Luis Evans**: Brand Manager / Marka Müdürü, Consumer Brands, `luis.evans@henkel-demo.test`, OKRs in EN
        - **James Reed**: Associate Brand Manager / Yardımcı Marka Müdürü, Consumer Brands, `james.reed@henkel-demo.test`, OKRs in EN
        - **James Brown**: Associate Brand Manager / Yardımcı Marka Müdürü, Consumer Brands, `james.brown@henkel-demo.test`, OKRs in EN
    - **Jason Wright**: Hair Care Brand Manager / Saç Bakımı Marka Müdürü, Consumer Brands, `jason.wright@henkel-demo.test` (Manager role), OKRs in EN
      - **Amanda Rogers**: Associate Brand Manager / Yardımcı Marka Müdürü, Consumer Brands, `amanda.rogers@henkel-demo.test`, OKRs in EN
      - **Priya Adams**: Associate Brand Manager / Yardımcı Marka Müdürü, Consumer Brands, `priya.adams@henkel-demo.test`, OKRs in EN
    - **Madison Hill**: National Accounts Director / Ulusal Müşteri Direktörü, Consumer Brands, `madison.hill@henkel-demo.test` (Manager role), OKRs in EN
      - **Nathan Jones**: Customer Team Lead / Müşteri Takım Lideri, Consumer Brands, `nathan.jones@henkel-demo.test`, OKRs in EN
      - **Amanda Walker**: Customer Team Lead / Müşteri Takım Lideri, Consumer Brands, `amanda.walker@henkel-demo.test`, OKRs in EN
      - **James Carter**: Category Analyst / Kategori Analisti, Consumer Brands, `james.carter@henkel-demo.test`, OKRs in EN
  - **Maria Moore**: SVP, Operations / Kıdemli Başkan Yardımcısı, Operasyonlar, Operations, `maria.moore@henkel-demo.test` (Manager role), OKRs in EN
    - **William Robinson**: Plant Manager, Ohio / Fabrika Müdürü, Ohio, Operations, `william.robinson@henkel-demo.test` (Manager role), OKRs in EN
      - **Tyler Robinson**: Production Manager / Üretim Müdürü, Operations, `tyler.robinson@henkel-demo.test`, OKRs in EN
      - **Joseph Scott**: Reliability Engineer / Güvenilirlik Mühendisi, Operations, `joseph.scott@henkel-demo.test`, OKRs in EN
      - **Matthew Cox**: Process Engineer / Proses Mühendisi, Operations, `matthew.cox@henkel-demo.test`, OKRs in EN
    - **Luis Robinson**: Quality & EHS Manager / Kalite ve İSG Müdürü, Operations, `luis.robinson@henkel-demo.test` (Manager role), OKRs in EN
      - **Sarah Davis**: Quality Engineer / Kalite Mühendisi, Operations, `sarah.davis@henkel-demo.test`, OKRs in EN
      - **Marcus Harris**: EHS Specialist / İSG Uzmanı, Operations, `marcus.harris@henkel-demo.test`, OKRs in EN
    - **Robert White**: Supply Planning Manager / Tedarik Planlama Müdürü, Operations, `robert.white@henkel-demo.test` (Manager role), OKRs in EN
      - **Kevin Cook**: Supply Planner / Tedarik Planlayıcı, Operations, `kevin.cook@henkel-demo.test`, OKRs in EN
      - **Joshua Gonzalez**: Supply Planner / Tedarik Planlayıcı, Operations, `joshua.gonzalez@henkel-demo.test`, OKRs in EN
  - **Maria White**: Chief Financial Officer / Finans Direktörü (CFO), Finance, `maria.white@henkel-demo.test` (Manager role), OKRs in EN
    - **Megan Cooper**: Director, FP&A / FP&A Direktörü, Finance, `megan.cooper@henkel-demo.test` (Manager role), OKRs in EN
      - **Michael Roberts**: Senior Financial Analyst / Kıdemli Finansal Analist, Finance, `michael.roberts@henkel-demo.test`, OKRs in EN
      - **David Ward**: Senior Financial Analyst / Kıdemli Finansal Analist, Finance, `david.ward@henkel-demo.test`, OKRs in EN
    - **Andrew Thompson**: Controller / Muhasebe Müdürü, Finance, `andrew.thompson@henkel-demo.test` (Manager role), OKRs in EN
      - **Luis Hill**: Staff Accountant / Muhasebeci, Finance, `luis.hill@henkel-demo.test`, OKRs in EN
  - **Joshua Anderson**: Chief Human Resources Officer / İnsan Kaynakları Direktörü (CHRO), People and Culture, `joshua.anderson@henkel-demo.test` (Manager role), OKRs in EN
    - **Brittany Williams**: Talent Acquisition Manager / Yetenek Kazanımı Müdürü, People and Culture, `brittany.williams@henkel-demo.test` (Manager role), OKRs in EN
      - **Luis Edwards**: Recruiter / İşe Alım Uzmanı, People and Culture, `luis.edwards@henkel-demo.test`, OKRs in EN
      - **Madison Johnson**: Recruiter / İşe Alım Uzmanı, People and Culture, `madison.johnson@henkel-demo.test`, OKRs in EN
  - **Derek Foster**: Chief Information Officer / Bilgi Teknolojileri Direktörü (CIO), Digital and IT, `derek.foster@henkel-demo.test` (Manager role), OKRs in EN
    - **Madison Jackson**: Data & Analytics Manager / Veri ve Analitik Müdürü, Digital and IT, `madison.jackson@henkel-demo.test` (Manager role), OKRs in EN
      - **Matthew Smith**: Data Engineer / Veri Mühendisi, Digital and IT, `matthew.smith@henkel-demo.test`, OKRs in EN
      - **Derek Hill**: Data Scientist / Veri Bilimci, Digital and IT, `derek.hill@henkel-demo.test`, OKRs in EN
  - **Ashley Walker**: VP, Sustainability / Sürdürülebilirlik Başkan Yardımcısı, Sustainability, `ashley.walker@henkel-demo.test` (Manager role), OKRs in EN
    - **Megan Patel**: Sustainability Programs Manager / Sürdürülebilirlik Programları Müdürü, Sustainability, `megan.patel@henkel-demo.test` (Manager role), OKRs in EN
      - **Nathan Cook**: Sustainability Analyst / Sürdürülebilirlik Analisti, Sustainability, `nathan.cook@henkel-demo.test`, OKRs in EN
      - **Carlos Young**: Sustainability Analyst / Sürdürülebilirlik Analisti, Sustainability, `carlos.young@henkel-demo.test`, OKRs in EN
