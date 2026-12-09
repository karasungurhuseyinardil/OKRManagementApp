"""What the demo OKRs say, by kind of work.

Each kind has objective titles for the person who runs the unit and key result
templates. A key result's "focus" is also the objective of whoever takes it on
one level down, which is what makes the cascade read as one story:

    department head KR  "Grow the enterprise customer base"  (focus)
    team lead objective "Grow the enterprise customer base"
    team lead KRs       ... their own templates, whose focus the specialists take

Template fields: focus (tr, en), title (tr, en), baseline range, target range,
decimals, unit. {b}/{g} are baseline and target; {b:abl} {g:dat} add the
Turkish case suffix that fits how the number is read.
"""

# unit -> (Turkish, English) way of writing a value {x}
UNITS = {
    "pct": ("%{x}", "{x}%"),
    "count": ("{x}", "{x}"),
    "days": ("{x} gün", "{x} days"),
    "hours": ("{x} saat", "{x} hours"),
    "min": ("{x} dakika", "{x} minutes"),
    "mtl": ("{x} milyon TL", "TRY {x}M"),
    "musd": ("{x} milyon $", "${x}M"),
    "meur": ("{x} milyon €", "€{x}M"),
    "score": ("{x}", "{x}"),
    "ppm": ("{x} ppm", "{x} ppm"),
    "tons": ("{x} ton", "{x} t"),
    # Filled per company: its currency, see CURRENCIES.
    "money": None,
    "cur": None,
}

# Turkish and English labels for millions and for single units, and how
# amounts written for Turkish lira are scaled for the company's currency.
CURRENCIES = {
    "TRY": {"money": ("milyon TL", "TRY M"), "cur": ("TL", "TRY"), "scale": 1,
            "units": {"money": ("{x} milyon TL", "TRY {x}M"), "cur": ("{x} TL", "TRY {x}")}},
    "USD": {"money": ("milyon $", "$M"), "cur": ("$", "$"), "scale": 0.1,
            "units": {"money": ("{x} milyon $", "${x}M"), "cur": ("{x} $", "${x}")}},
}


def kr(focus_tr, focus_en, tr, en, base, goal, unit="count", decimals=0):
    return {
        "focus": (focus_tr, focus_en),
        "title": (tr, en),
        "base": base,
        "goal": goal,
        "unit": unit,
        "decimals": decimals,
    }


KINDS = {
    "software": {
        "objectives": [
            ("Ürün teslim hızını ve kalitesini birlikte artır", "Ship faster without trading off quality"),
            ("Bulut ürün yol haritasını zamanında hayata geçir", "Deliver the cloud product roadmap on time"),
        ],
        "krs": [
            kr("Sürüm döngüsünü kısalt", "Shorten the release cycle",
               "Sürüm döngüsünü {b:abl} {g:dat} indir (gün)", "Cut the release cycle from {b} to {g} days", (28, 35), (14, 18), "days"),
            kr("Otomatik test kapsamını genişlet", "Widen automated test coverage",
               "Birim test kapsamını %{b:abl} %{g:dat} çıkar", "Raise unit test coverage from {b}% to {g}%", (52, 61), (75, 82), "pct"),
            kr("Kritik hataları üretime ulaşmadan yakala", "Catch critical defects before production",
               "Üretimde bulunan kritik hata sayısını çeyrekte {b:abl} {g:dat} düşür", "Reduce critical production defects per quarter from {b} to {g}", (14, 19), (4, 6)),
            kr("Yeni bulut modüllerini canlıya al", "Take the new cloud modules live",
               "Canlıya alınan bulut modülü sayısını {b:abl} {g:dat} çıkar", "Take cloud modules live: from {b} to {g}", (2, 3), (6, 7)),
            kr("Kod inceleme sürecini hızlandır", "Speed up code review",
               "Pull request onay süresini {b:abl} {g:dat} indir (saat)", "Cut pull request review time from {b} to {g} hours", (30, 40), (10, 14), "hours"),
            kr("Teknik borcu azalt", "Pay down technical debt",
               "Statik analizdeki kritik bulgu sayısını {b:abl} {g:dat} düşür", "Reduce critical static analysis findings from {b} to {g}", (180, 240), (60, 90)),
            kr("Performans darboğazlarını gider", "Remove performance bottlenecks",
               "Fatura kaydetme ekranının yanıt süresini {b:abl} {g:dat} indir (ms)", "Cut invoice save response time from {b} to {g} ms", (1400, 1800), (500, 700)),
            kr("Mobil uygulama deneyimini iyileştir", "Improve the mobile app experience",
               "Mobil uygulama mağaza puanını {b:abl} {g:dat} çıkar", "Raise the mobile app store rating from {b} to {g}", (3.6, 3.9), (4.4, 4.6), "score", 1),
        ],
    },
    "platform": {
        "objectives": [
            ("Platformu kesintisiz ve ölçeklenebilir hale getir", "Make the platform reliable at scale"),
        ],
        "krs": [
            kr("Servis erişilebilirliğini yükselt", "Raise service availability",
               "Bulut servis erişilebilirliğini %{b:abl} %{g:dat} çıkar", "Raise cloud service availability from {b}% to {g}%", (99.5, 99.6), (99.9, 99.95), "pct", 2),
            kr("Olay müdahale süresini kısalt", "Respond to incidents faster",
               "Ortalama olay çözüm süresini {b:abl} {g:dat} indir (dakika)", "Cut mean time to recovery from {b} to {g} minutes", (95, 130), (30, 45), "min"),
            kr("Dağıtımları tamamen otomatikleştir", "Fully automate deployments",
               "Otomatik dağıtım oranını %{b:abl} %{g:dat} çıkar", "Raise automated deployment share from {b}% to {g}%", (55, 65), (95, 100), "pct"),
            kr("Altyapı maliyetini optimize et", "Optimise infrastructure cost",
               "Aylık bulut altyapı maliyetini {b:abl} {g:dat} düşür (bin $)", "Cut monthly cloud spend from ${b}k to ${g}k", (210, 240), (165, 180)),
            kr("Güvenlik açıklarını kapat", "Close security vulnerabilities",
               "Açık yüksek riskli zafiyet sayısını {b:abl} {g:dat} indir", "Reduce open high-risk vulnerabilities from {b} to {g}", (35, 48), (0, 5)),
            kr("Gözlemlenebilirliği artır", "Improve observability",
               "Uyarı tanımı olan servis oranını %{b:abl} %{g:dat} çıkar", "Raise share of services with alerting from {b}% to {g}%", (40, 55), (90, 95), "pct"),
        ],
    },
    "qa": {
        "objectives": [
            ("Test otomasyonunu ürün geneline yay", "Scale test automation across the product"),
        ],
        "krs": [
            kr("Regresyon testlerini otomatikleştir", "Automate regression testing",
               "Otomatik regresyon senaryo sayısını {b:abl} {g:dat} çıkar", "Grow automated regression scenarios from {b} to {g}", (320, 420), (800, 950)),
            kr("Regresyon süresini kısalt", "Shorten the regression run",
               "Tam regresyon süresini {b:abl} {g:dat} indir (saat)", "Cut full regression time from {b} to {g} hours", (36, 48), (8, 12), "hours"),
            kr("Hata kaçağını azalt", "Reduce escaped defects",
               "Müşteriye kaçan hata oranını %{b:abl} %{g:dat} düşür", "Reduce escaped defect rate from {b}% to {g}%", (8, 11), (3, 4), "pct"),
            kr("Performans testini sürece kat", "Build performance testing into the pipeline",
               "Yük testi yapılan kritik akış sayısını {b:abl} {g:dat} çıkar", "Load-test critical flows: from {b} to {g}", (3, 5), (15, 18)),
        ],
    },
    "sales_b2b": {
        "objectives": [
            ("Kurumsal satışta pazar payını büyüt", "Grow share in enterprise accounts"),
            ("Satış hunisini öngörülebilir hale getir", "Make the sales pipeline predictable"),
        ],
        "krs": [
            kr("Kurumsal müşteri tabanını büyüt", "Grow the enterprise customer base",
               "Yeni kurumsal müşteri sayısını {b:abl} {g:dat} çıkar", "Increase new enterprise customers from {b} to {g}", (18, 26), (40, 48)),
            kr("Satış hunisini güçlendir", "Build a stronger pipeline",
               "Nitelikli satış fırsatı tutarını {b:abl} {g:dat} çıkar ({money})", "Grow qualified pipeline from {b} to {g} ({money})", (45, 60), (95, 120), "money"),
            kr("Teklif dönüşüm oranını artır", "Convert more proposals",
               "Teklif kazanma oranını %{b:abl} %{g:dat} çıkar", "Raise proposal win rate from {b}% to {g}%", (21, 26), (32, 36), "pct"),
            kr("Mevcut müşterilerde genişle", "Expand within existing accounts",
               "Çapraz satış gelirini {b:abl} {g:dat} çıkar ({money})", "Grow cross-sell revenue from {b} to {g} ({money})", (8, 12), (18, 24), "money"),
            kr("Satış döngüsünü kısalt", "Shorten the sales cycle",
               "Ortalama satış döngüsünü {b:abl} {g:dat} indir (gün)", "Cut the average sales cycle from {b} to {g} days", (95, 120), (60, 70), "days"),
            kr("Stratejik müşterilerle ilişkiyi derinleştir", "Deepen strategic account relationships",
               "Üst yönetim düzeyinde müşteri ziyareti sayısını {b:abl} {g:dat} çıkar", "Increase executive-level customer visits from {b} to {g}", (12, 18), (36, 45)),
            kr("İş ortağı kanalını büyüt", "Grow the partner channel",
               "Aktif iş ortağı sayısını {b:abl} {g:dat} çıkar", "Grow active partners from {b} to {g}", (140, 170), (210, 240)),
            kr("İş ortağı gelirini artır", "Increase partner-sourced revenue",
               "İş ortağı kaynaklı gelir payını %{b:abl} %{g:dat} çıkar", "Raise partner-sourced revenue share from {b}% to {g}%", (38, 44), (52, 58), "pct"),
        ],
    },
    "sales_retail": {
        "objectives": [
            ("Raf görünürlüğünü ve satış hacmini büyüt", "Win on shelf and grow volume"),
            ("Kanal karlılığını iyileştir", "Improve channel profitability"),
        ],
        "krs": [
            kr("Sayısal dağılımı genişlet", "Widen numeric distribution",
               "Sayısal dağılımı %{b:abl} %{g:dat} çıkar", "Raise numeric distribution from {b}% to {g}%", (68, 74), (82, 86), "pct"),
            kr("Satış hacmini büyüt", "Grow sales volume",
               "Aylık satış hacmini {b:abl} {g:dat} çıkar (ton)", "Grow monthly sales volume from {b} t to {g} t", (2400, 2900), (3300, 3700), "tons"),
            kr("Raf payını artır", "Grow share of shelf",
               "Öncelikli mağazalarda raf payını %{b:abl} %{g:dat} çıkar", "Raise share of shelf in priority stores from {b}% to {g}%", (22, 26), (30, 33), "pct"),
            kr("Stok yokluğunu azalt", "Cut out-of-stocks",
               "Mağaza stok yokluğu oranını %{b:abl} %{g:dat} düşür", "Reduce store out-of-stock rate from {b}% to {g}%", (7, 9), (2, 3), "pct"),
            kr("Yeni satış noktaları kazan", "Open new points of sale",
               "Aktif satış noktası sayısını {b:abl} {g:dat} çıkar", "Grow active points of sale from {b} to {g}", (4200, 4800), (5600, 6100)),
            kr("Promosyon verimliliğini artır", "Make promotions pay back",
               "Promosyon yatırım getirisini {b:abl} {g:dat} çıkar", "Raise promotion ROI from {b} to {g}", (1.1, 1.3), (1.7, 1.9), "score", 1),
            kr("Kilit zincirlerle ortak planı hayata geçir", "Run joint business plans with key chains",
               "Ortak iş planı imzalanan zincir sayısını {b:abl} {g:dat} çıkar", "Sign joint business plans with chains: from {b} to {g}", (2, 3), (7, 8)),
            kr("Tahsilat süresini kısalt", "Collect cash faster",
               "Ortalama tahsilat süresini {b:abl} {g:dat} indir (gün)", "Cut days sales outstanding from {b} to {g}", (62, 70), (45, 50), "days"),
        ],
    },
    "marketing": {
        "objectives": [
            ("Marka tercihini ve bilinirliği artır", "Grow brand preference and awareness"),
            ("Dijital kanallardan büyümeyi hızlandır", "Accelerate growth through digital channels"),
        ],
        "krs": [
            kr("Marka bilinirliğini yükselt", "Raise brand awareness",
               "Yardımsız marka bilinirliğini %{b:abl} %{g:dat} çıkar", "Raise unaided brand awareness from {b}% to {g}%", (31, 36), (40, 44), "pct"),
            kr("Nitelikli potansiyel müşteri üret", "Generate qualified leads",
               "Pazarlama kaynaklı nitelikli lead sayısını {b:abl} {g:dat} çıkar", "Grow marketing-qualified leads from {b} to {g}", (900, 1200), (1900, 2300)),
            kr("Dijital etkileşimi artır", "Increase digital engagement",
               "Sosyal medya etkileşim oranını %{b:abl} %{g:dat} çıkar", "Raise social engagement rate from {b}% to {g}%", (2.1, 2.6), (3.8, 4.4), "pct", 1),
            kr("Yeni ürünü başarılı lanse et", "Land the new product launch",
               "Lansman ürününün deneme oranını %{b:abl} %{g:dat} çıkar", "Raise launch product trial rate from {b}% to {g}%", (4, 6), (12, 15), "pct"),
            kr("Müşteri edinme maliyetini düşür", "Lower customer acquisition cost",
               "Müşteri edinme maliyetini {b:abl} {g:dat} düşür ({cur})", "Cut customer acquisition cost from {b} to {g} ({cur})", (850, 1000), (600, 680), "cur"),
            kr("Web sitesi dönüşümünü artır", "Convert more website visitors",
               "Web sitesi dönüşüm oranını %{b:abl} %{g:dat} çıkar", "Raise website conversion from {b}% to {g}%", (1.4, 1.8), (2.6, 3.0), "pct", 1),
            kr("Marka sağlığını güçlendir", "Strengthen brand health",
               "Marka tavsiye skorunu (NPS) {b:abl} {g:dat} çıkar", "Raise brand NPS from {b} to {g}", (28, 34), (42, 48), "score"),
            kr("İçerik üretimini ölçeklendir", "Scale content production",
               "Aylık yayınlanan içerik sayısını {b:abl} {g:dat} çıkar", "Grow monthly published content from {b} to {g}", (24, 30), (55, 65)),
        ],
    },
    "customer_success": {
        "objectives": [
            ("Müşteri memnuniyetini ve bağlılığını artır", "Raise customer satisfaction and loyalty"),
            ("Destek süreçlerini hızlandır", "Make support faster and easier"),
        ],
        "krs": [
            kr("Müşteri memnuniyetini yükselt", "Raise customer satisfaction",
               "Müşteri memnuniyeti skorunu (CSAT) %{b:abl} %{g:dat} çıkar", "Raise CSAT from {b}% to {g}%", (78, 82), (89, 92), "pct"),
            kr("İlk yanıt süresini kısalt", "Answer customers sooner",
               "Ortalama ilk yanıt süresini {b:abl} {g:dat} indir (dakika)", "Cut average first response time from {b} to {g} minutes", (95, 130), (25, 35), "min"),
            kr("Abonelik kaybını azalt", "Reduce subscription churn",
               "Yıllık müşteri kaybı oranını %{b:abl} %{g:dat} düşür", "Reduce annual churn from {b}% to {g}%", (11, 14), (6, 7), "pct"),
            kr("İlk temasta çözümü artır", "Resolve more on first contact",
               "İlk temasta çözüm oranını %{b:abl} %{g:dat} çıkar", "Raise first-contact resolution from {b}% to {g}%", (58, 64), (75, 80), "pct"),
            kr("Self servis bilgi bankasını büyüt", "Grow the self-service knowledge base",
               "Bilgi bankası makale sayısını {b:abl} {g:dat} çıkar", "Grow knowledge base articles from {b} to {g}", (310, 380), (600, 700)),
            kr("Müşteri tavsiyesini artır", "Earn more recommendations",
               "Müşteri NPS skorunu {b:abl} {g:dat} çıkar", "Raise customer NPS from {b} to {g}", (22, 28), (38, 44), "score"),
        ],
    },
    "finance": {
        "objectives": [
            ("Karlılığı ve nakit yaratımını güçlendir", "Strengthen profitability and cash generation"),
            ("Finansal raporlamayı hızlandır", "Close the books faster and cleaner"),
        ],
        "krs": [
            kr("Ay sonu kapanışını hızlandır", "Speed up the month-end close",
               "Ay sonu kapanış süresini {b:abl} {g:dat} indir (iş günü)", "Cut month-end close from {b} to {g} working days", (9, 11), (4, 5), "days"),
            kr("İşletme sermayesini iyileştir", "Improve working capital",
               "Nakit dönüşüm süresini {b:abl} {g:dat} indir (gün)", "Cut the cash conversion cycle from {b} to {g} days", (58, 66), (40, 45), "days"),
            kr("Bütçe sapmasını azalt", "Tighten budget accuracy",
               "Gider bütçesi sapmasını %{b:abl} %{g:dat} düşür", "Reduce opex budget variance from {b}% to {g}%", (8, 11), (2, 3), "pct"),
            kr("Maliyet tasarrufu sağla", "Deliver cost savings",
               "Gerçekleşen maliyet tasarrufunu {b:abl} {g:dat} çıkar ({money})", "Grow realised cost savings from {b} to {g} ({money})", (12, 18), (35, 42), "money"),
            kr("Tahmin doğruluğunu artır", "Forecast more accurately",
               "Gelir tahmini doğruluğunu %{b:abl} %{g:dat} çıkar", "Raise revenue forecast accuracy from {b}% to {g}%", (86, 89), (95, 97), "pct"),
            kr("Denetim bulgularını kapat", "Close audit findings",
               "Açık iç denetim bulgusu sayısını {b:abl} {g:dat} indir", "Reduce open internal audit findings from {b} to {g}", (18, 26), (2, 4)),
        ],
    },
    "hr": {
        "objectives": [
            ("Doğru yetenekleri kazan ve elde tut", "Hire and keep the right talent"),
            ("Çalışan bağlılığını ve gelişimini artır", "Raise engagement and development"),
        ],
        "krs": [
            kr("İşe alım süresini kısalt", "Hire faster",
               "Ortalama işe alım süresini {b:abl} {g:dat} indir (gün)", "Cut average time to hire from {b} to {g} days", (52, 60), (32, 36), "days"),
            kr("Çalışan bağlılığını artır", "Raise employee engagement",
               "Çalışan bağlılık skorunu %{b:abl} %{g:dat} çıkar", "Raise employee engagement from {b}% to {g}%", (64, 69), (75, 79), "pct"),
            kr("İstenmeyen ayrılmaları azalt", "Reduce regretted attrition",
               "İstenmeyen çalışan devir oranını %{b:abl} %{g:dat} düşür", "Reduce regretted attrition from {b}% to {g}%", (12, 15), (7, 8), "pct"),
            kr("Eğitim programlarını yaygınlaştır", "Broaden learning programmes",
               "Kişi başı yıllık eğitim saatini {b:abl} {g:dat} çıkar", "Raise annual training hours per person from {b} to {g}", (14, 18), (30, 36), "hours"),
            kr("Kadın yönetici oranını artır", "Increase women in leadership",
               "Kadın yönetici oranını %{b:abl} %{g:dat} çıkar", "Raise share of women in management from {b}% to {g}%", (31, 36), (40, 44), "pct"),
            kr("İşveren markasını güçlendir", "Strengthen the employer brand",
               "Kariyer sayfası başvuru sayısını {b:abl} {g:dat} çıkar", "Grow careers page applications from {b} to {g}", (1800, 2400), (3800, 4500)),
        ],
    },
    "manufacturing": {
        "objectives": [
            ("Üretim verimliliğini ve kapasite kullanımını artır", "Raise plant efficiency and capacity use"),
            ("Güvenli ve israfsız üretim yap", "Produce safely with less waste"),
        ],
        "krs": [
            kr("Ekipman etkinliğini artır", "Raise equipment effectiveness",
               "Toplam ekipman etkinliğini (OEE) %{b:abl} %{g:dat} çıkar", "Raise OEE from {b}% to {g}%", (64, 70), (78, 82), "pct"),
            kr("Planlı olmayan duruşları azalt", "Cut unplanned downtime",
               "Aylık planlı olmayan duruş süresini {b:abl} {g:dat} indir (saat)", "Cut monthly unplanned downtime from {b} to {g} hours", (70, 90), (25, 35), "hours"),
            kr("Fire oranını düşür", "Reduce scrap",
               "Üretim fire oranını %{b:abl} %{g:dat} düşür", "Reduce scrap rate from {b}% to {g}%", (4.2, 5.1), (2.0, 2.5), "pct", 1),
            kr("İş güvenliğini güçlendir", "Strengthen workplace safety",
               "Kayıp günlü iş kazası sayısını {b:abl} {g:dat} indir", "Reduce lost-time incidents from {b} to {g}", (5, 7), (0, 1)),
            kr("Enerji tüketimini azalt", "Use less energy",
               "Ton başına enerji tüketimini {b:abl} {g:dat} düşür (kWh)", "Cut energy per tonne from {b} to {g} kWh", (410, 450), (340, 360)),
            kr("Hat değişim süresini kısalt", "Speed up changeovers",
               "Ortalama hat değişim süresini {b:abl} {g:dat} indir (dakika)", "Cut average changeover time from {b} to {g} minutes", (85, 110), (40, 50), "min"),
            kr("Otomasyon yatırımını devreye al", "Commission the automation upgrade",
               "Robotik paketlemeye geçen hat sayısını {b:abl} {g:dat} çıkar", "Move lines to robotic packing: from {b} to {g}", (1, 2), (5, 6)),
            kr("Kaizen kültürünü yaygınlaştır", "Spread continuous improvement",
               "Hayata geçen iyileştirme önerisi sayısını {b:abl} {g:dat} çıkar", "Grow implemented improvement ideas from {b} to {g}", (35, 50), (110, 140)),
        ],
    },
    "quality": {
        "objectives": [
            ("Ürün kalitesinde sıfır hata hedefine yaklaş", "Move towards zero-defect quality"),
        ],
        "krs": [
            kr("Müşteri şikayetlerini azalt", "Reduce customer complaints",
               "Milyon adet başına şikayeti {b:abl} {g:dat} düşür", "Reduce complaints per million units from {b} to {g}", (14, 19), (5, 7), "ppm"),
            kr("İlk seferde doğru üretimi artır", "Get it right first time",
               "İlk seferde doğru oranını %{b:abl} %{g:dat} çıkar", "Raise right-first-time rate from {b}% to {g}%", (91, 93), (97, 98), "pct"),
            kr("Tedarikçi kalitesini iyileştir", "Improve supplier quality",
               "Reddedilen hammadde partisi oranını %{b:abl} %{g:dat} düşür", "Reduce rejected raw material lots from {b}% to {g}%", (3.5, 4.5), (1.0, 1.5), "pct", 1),
            kr("Denetimlere hazır ol", "Be audit-ready",
               "Açık uygunsuzluk sayısını {b:abl} {g:dat} indir", "Reduce open non-conformities from {b} to {g}", (22, 30), (3, 5)),
            kr("Laboratuvar analizlerini hızlandır", "Speed up lab release",
               "Ürün serbest bırakma süresini {b:abl} {g:dat} indir (saat)", "Cut product release time from {b} to {g} hours", (40, 52), (18, 24), "hours"),
        ],
    },
    "supply": {
        "objectives": [
            ("Tedarik zincirini çevik ve maliyet etkin yap", "Make the supply chain agile and cost-efficient"),
        ],
        "krs": [
            kr("Talep tahminini iyileştir", "Improve demand forecasting",
               "Talep tahmini doğruluğunu %{b:abl} %{g:dat} çıkar", "Raise forecast accuracy from {b}% to {g}%", (68, 73), (82, 85), "pct"),
            kr("Zamanında ve eksiksiz teslimatı artır", "Deliver on time, in full",
               "OTIF oranını %{b:abl} %{g:dat} çıkar", "Raise OTIF from {b}% to {g}%", (86, 89), (95, 97), "pct"),
            kr("Stok gün sayısını düşür", "Carry less stock",
               "Stok gün sayısını {b:abl} {g:dat} indir", "Cut days of inventory from {b} to {g}", (48, 56), (32, 36), "days"),
            kr("Lojistik maliyetini optimize et", "Optimise logistics cost",
               "Ton başına taşıma maliyetini {b:abl} {g:dat} düşür ({cur})", "Cut freight cost per tonne from {b} to {g} ({cur})", (2300, 2600), (1850, 1950), "cur"),
            kr("Tedarikçi çeşitliliğini artır", "Diversify suppliers",
               "Kritik hammaddede tek kaynaklı kalem sayısını {b:abl} {g:dat} indir", "Reduce single-sourced critical materials from {b} to {g}", (14, 18), (4, 6)),
            kr("Depo verimliliğini artır", "Raise warehouse productivity",
               "Saatte toplanan sipariş satırını {b:abl} {g:dat} çıkar", "Raise order lines picked per hour from {b} to {g}", (85, 100), (130, 145)),
        ],
    },
    "regulatory": {
        "objectives": [
            ("Ruhsat süreçlerini hızlandır ve tam uyumlu kal", "Speed up registrations and stay fully compliant"),
        ],
        "krs": [
            kr("Ruhsat başvurularını zamanında tamamla", "File registrations on time",
               "Sunulan ruhsat dosyası sayısını {b:abl} {g:dat} çıkar", "File registration dossiers: from {b} to {g}", (3, 5), (10, 12)),
            kr("Onay süresini kısalt", "Shorten approval lead time",
               "Ortalama ruhsat onay süresini {b:abl} {g:dat} indir (gün)", "Cut average approval time from {b} to {g} days", (210, 260), (150, 170), "days"),
            kr("Farmakovijilans raporlamasını iyileştir", "Tighten pharmacovigilance reporting",
               "Zamanında bildirilen yan etki raporu oranını %{b:abl} %{g:dat} çıkar", "Raise on-time adverse event reporting from {b}% to {g}%", (91, 94), (99, 100), "pct"),
            kr("Etiket uyumunu güvenceye al", "Keep labels compliant",
               "Güncellenmesi gereken ürün etiketi sayısını {b:abl} {g:dat} indir", "Reduce labels needing update from {b} to {g}", (40, 55), (0, 5)),
        ],
    },
    "rnd": {
        "objectives": [
            ("İnovasyon hattını ticari başarıya dönüştür", "Turn the innovation pipeline into commercial wins"),
        ],
        "krs": [
            kr("Yeni ürün formülasyonlarını tamamla", "Complete new formulations",
               "Pilot ölçeğe geçen formülasyon sayısını {b:abl} {g:dat} çıkar", "Move formulations to pilot scale: from {b} to {g}", (2, 4), (8, 10)),
            kr("İnovasyon gelir payını artır", "Grow revenue from innovation",
               "Son üç yılda çıkan ürünlerin ciro payını %{b:abl} %{g:dat} çıkar", "Raise revenue share of products under 3 years old from {b}% to {g}%", (14, 18), (22, 25), "pct"),
            kr("Geliştirme süresini kısalt", "Develop faster",
               "Fikirden pilota geçiş süresini {b:abl} {g:dat} indir (gün)", "Cut idea-to-pilot time from {b} to {g} days", (150, 190), (90, 110), "days"),
            kr("Patent portföyünü büyüt", "Grow the patent portfolio",
               "Yapılan patent başvurusu sayısını {b:abl} {g:dat} çıkar", "File patent applications: from {b} to {g}", (1, 2), (5, 6)),
            kr("Şeker ve tuz içeriğini azalt", "Improve nutritional profile",
               "Portföyde şeker içeriğini 100 g başına {b:abl} {g:dat} düşür (g)", "Cut sugar per 100 g across the portfolio from {b} g to {g} g", (11.5, 12.5), (9.0, 9.5), "count", 1),
            kr("Müşteri uygulama testlerini artır", "Run more customer application trials",
               "Tamamlanan müşteri uygulama testi sayısını {b:abl} {g:dat} çıkar", "Complete customer application trials: from {b} to {g}", (12, 18), (35, 45)),
        ],
    },
    "export": {
        "objectives": [
            ("İhracat pazarlarında büyümeyi hızlandır", "Accelerate growth in export markets"),
        ],
        "krs": [
            kr("İhracat gelirini büyüt", "Grow export revenue",
               "Çeyreklik ihracat gelirini {b:abl} {g:dat} çıkar", "Grow quarterly export revenue from {b} to {g}", (8, 11), (14, 17), "musd", 1),
            kr("Yeni ülkelere gir", "Enter new markets",
               "Aktif ihracat ülkesi sayısını {b:abl} {g:dat} çıkar", "Grow active export countries from {b} to {g}", (38, 45), (52, 58)),
            kr("Distribütör performansını artır", "Lift distributor performance",
               "Hedefini tutturan distribütör oranını %{b:abl} %{g:dat} çıkar", "Raise distributors on target from {b}% to {g}%", (52, 60), (75, 80), "pct"),
            kr("Sipariş teslim süresini kısalt", "Ship export orders faster",
               "İhracat sipariş teslim süresini {b:abl} {g:dat} indir (gün)", "Cut export order lead time from {b} to {g} days", (38, 45), (24, 28), "days"),
        ],
    },
    "sustainability": {
        "objectives": [
            ("Karbon ayak izini ve atığı azalt", "Cut the carbon footprint and waste"),
        ],
        "krs": [
            kr("Karbon emisyonunu düşür", "Cut carbon emissions",
               "Kapsam 1-2 emisyonunu {b:abl} {g:dat} indir (bin ton CO2e)", "Cut scope 1-2 emissions from {b} to {g} kt CO2e", (48, 55), (38, 42), "count", 1),
            kr("Yenilenebilir enerjiye geç", "Switch to renewable power",
               "Yenilenebilir elektrik payını %{b:abl} %{g:dat} çıkar", "Raise renewable electricity share from {b}% to {g}%", (35, 45), (65, 75), "pct"),
            kr("Geri dönüştürülebilir ambalajı artır", "Use recyclable packaging",
               "Geri dönüştürülebilir ambalaj oranını %{b:abl} %{g:dat} çıkar", "Raise recyclable packaging share from {b}% to {g}%", (72, 78), (88, 92), "pct"),
            kr("Su kullanımını azalt", "Use less water",
               "Ton başına su kullanımını {b:abl} {g:dat} düşür (m³)", "Cut water use per tonne from {b} to {g} m³", (3.4, 3.8), (2.6, 2.8), "count", 1),
            kr("Düzenli depolamaya giden atığı sıfırla", "Reach zero waste to landfill",
               "Düzenli depolamaya giden atık oranını %{b:abl} %{g:dat} düşür", "Reduce waste to landfill from {b}% to {g}%", (8, 12), (0, 2), "pct"),
        ],
    },
    "it": {
        "objectives": [
            ("Dijital dönüşümü iş sonuçlarına bağla", "Tie digital transformation to business results"),
        ],
        "krs": [
            kr("Süreçleri otomatikleştir", "Automate processes",
               "Robotik süreç otomasyonuna alınan süreç sayısını {b:abl} {g:dat} çıkar", "Automate processes with RPA: from {b} to {g}", (6, 9), (20, 25)),
            kr("Veriye dayalı karar almayı yaygınlaştır", "Spread data-driven decisions",
               "Aktif dashboard kullanıcı sayısını {b:abl} {g:dat} çıkar", "Grow active dashboard users from {b} to {g}", (150, 220), (450, 520)),
            kr("Siber güvenliği güçlendir", "Strengthen cyber security",
               "Oltalama testinde tıklama oranını %{b:abl} %{g:dat} düşür", "Reduce phishing test click rate from {b}% to {g}%", (14, 18), (4, 5), "pct"),
            kr("BT destek hizmetini iyileştir", "Improve IT service",
               "BT taleplerinin SLA içinde çözülme oranını %{b:abl} %{g:dat} çıkar", "Raise IT tickets solved within SLA from {b}% to {g}%", (78, 83), (93, 95), "pct"),
            kr("Veri kalitesini yükselt", "Raise data quality",
               "Ana veri hatası oranını %{b:abl} %{g:dat} düşür", "Reduce master data error rate from {b}% to {g}%", (6, 8), (1, 2), "pct"),
        ],
    },
    # A second, personal objective; not linked to anyone above.
    "growth": {
        "objectives": [
            ("Mesleki gelişimimi hızlandır", "Accelerate my professional growth"),
        ],
        "krs": [
            kr("Sertifika programını tamamla", "Complete a certification",
               "Tamamlanan sertifika modülü sayısını {b:abl} {g:dat} çıkar", "Complete certification modules: from {b} to {g}", (0, 1), (5, 6)),
            kr("Bilgi paylaşımına katkı ver", "Share what I know",
               "Ekibe verilen iç eğitim sayısını {b:abl} {g:dat} çıkar", "Run internal knowledge sessions: from {b} to {g}", (0, 1), (3, 4)),
            kr("Mentorluk programına katıl", "Take part in mentoring",
               "Tamamlanan mentorluk görüşmesi sayısını {b:abl} {g:dat} çıkar", "Hold mentoring sessions: from {b} to {g}", (0, 1), (6, 8)),
            kr("Eğitim saatlerini tamamla", "Complete learning hours",
               "Tamamlanan eğitim saatini {b:abl} {g:dat} çıkar", "Complete learning hours: from {b} to {g}", (2, 4), (20, 24), "hours"),
        ],
    },
}
