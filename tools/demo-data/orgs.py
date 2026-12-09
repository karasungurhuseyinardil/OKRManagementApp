"""The four demo companies: who reports to whom, and what each unit works on.

Every person is fictional. Names are drawn at random from the pools below for
the country each person works in; positions are listed here so the org chart
reads like the real thing, but nobody here is or stands for a real employee.

A unit is (title_tr, title_en, kind, [reports]); a report is either another
unit (someone who leads people) or a string pair for an individual position.
The first unit of a department is its head. "nat" sets nationality, which
decides the name pool and, at Danone, the language people write OKRs in.
"""

NAMES = {
    "tr": {
        "first": [
            "Ahmet", "Mehmet", "Mustafa", "Ali", "Emre", "Burak", "Can", "Cem", "Deniz", "Eren", "Furkan", "Gökhan",
            "Hakan", "İlker", "Kaan", "Kerem", "Levent", "Murat", "Onur", "Ozan", "Serkan", "Sinan", "Tolga", "Umut",
            "Volkan", "Yiğit", "Barış", "Batuhan", "Doğan", "Erkan", "Arda", "Selim", "Tarık", "Koray", "Alper",
            "Ayşe", "Fatma", "Zeynep", "Elif", "Merve", "Ebru", "Seda", "Pınar", "Gizem", "Derya", "Esra", "Ceren",
            "Burcu", "Özge", "Gamze", "Hande", "İpek", "Melis", "Nazlı", "Selin", "Tuğba", "Yasemin", "Aslı", "Dilek",
            "Duygu", "Ece", "Irmak", "Sena", "Buse", "Damla", "Nilay", "Şebnem", "Bahar", "Cansu", "Gülşen",
        ],
        "last": [
            "Yılmaz", "Kaya", "Demir", "Şahin", "Çelik", "Yıldız", "Yıldırım", "Öztürk", "Aydın", "Özdemir", "Arslan",
            "Doğan", "Kılıç", "Aslan", "Çetin", "Kara", "Koç", "Kurt", "Özkan", "Şimşek", "Polat", "Korkmaz", "Erdoğan",
            "Aktaş", "Güneş", "Bulut", "Keskin", "Tekin", "Ünal", "Acar", "Karaca", "Uçar", "Güler", "Kaplan", "Avcı",
            "Ateş", "Bozkurt", "Coşkun", "Duman", "Eren", "Gündoğdu", "Işık", "Karakaya", "Metin", "Oral", "Sarı",
            "Taş", "Uysal", "Yavuz", "Zengin", "Altun", "Başaran", "Cengiz", "Dinç", "Ekinci", "Gök", "Kalkan",
            "Önal", "Sezer", "Tuncer", "Ural", "Vural", "Yücel", "Akın", "Berber", "Çakır", "Erol", "Göçmen",
        ],
    },
    "us": {
        "first": [
            "James", "Michael", "Robert", "David", "William", "Joseph", "Thomas", "Christopher", "Daniel", "Matthew",
            "Andrew", "Joshua", "Ryan", "Brandon", "Kevin", "Jason", "Justin", "Tyler", "Eric", "Nathan", "Marcus",
            "Jordan", "Derek", "Trevor", "Carlos", "Luis", "Mary", "Jennifer", "Linda", "Elizabeth", "Sarah", "Jessica",
            "Emily", "Ashley", "Amanda", "Megan", "Rachel", "Lauren", "Nicole", "Stephanie", "Rebecca", "Hannah",
            "Olivia", "Madison", "Natalie", "Kayla", "Brittany", "Danielle", "Monica", "Vanessa", "Maria", "Priya",
        ],
        "last": [
            "Smith", "Johnson", "Williams", "Brown", "Jones", "Miller", "Davis", "Wilson", "Anderson", "Taylor",
            "Thomas", "Moore", "Martin", "Jackson", "Thompson", "White", "Harris", "Clark", "Lewis", "Robinson",
            "Walker", "Young", "Allen", "King", "Wright", "Scott", "Hill", "Green", "Adams", "Baker", "Nelson",
            "Carter", "Mitchell", "Roberts", "Turner", "Phillips", "Campbell", "Parker", "Evans", "Edwards", "Collins",
            "Stewart", "Morris", "Murphy", "Cook", "Rogers", "Reed", "Bailey", "Cooper", "Richardson", "Cox", "Ward",
            "Gonzalez", "Ramirez", "Patel", "Nguyen", "Kim", "Brooks", "Foster", "Hayes",
        ],
    },
    "nl": {
        "first": ["Daan", "Sem", "Lucas", "Jeroen", "Bram", "Pieter", "Sanne", "Femke", "Lotte", "Anouk", "Eva", "Maarten"],
        "last": ["de Jong", "Jansen", "de Vries", "van den Berg", "Bakker", "Visser", "Smit", "Meijer", "Mulder", "de Boer"],
    },
    "de": {
        "first": ["Lukas", "Jonas", "Felix", "Maximilian", "Tobias", "Stefan", "Anna", "Laura", "Katharina", "Julia", "Lena", "Sabine"],
        "last": ["Müller", "Schmidt", "Schneider", "Fischer", "Weber", "Meyer", "Wagner", "Becker", "Hoffmann", "Schulz", "Koch", "Richter"],
    },
    "fr": {
        "first": ["Julien", "Nicolas", "Antoine", "Mathieu", "Camille", "Claire", "Juliette", "Manon", "Élodie", "Thomas", "Pauline", "Hugo"],
        "last": ["Martin", "Bernard", "Dubois", "Moreau", "Laurent", "Lefebvre", "Girard", "Fontaine", "Rousseau", "Mercier", "Lambert"],
    },
    "ae": {
        "first": ["Omar", "Khalid", "Rashid", "Faisal", "Yousef", "Hamdan", "Layla", "Noura", "Mariam", "Rania", "Karim", "Nadine"],
        "last": ["Al Mansoori", "Al Hashimi", "Haddad", "Khoury", "Nasser", "Al Suwaidi", "Saab", "Hamdan", "Rahal", "Al Marri"],
    },
}

COUNTRY_NAME = {"tr": ("Türkiye", "Türkiye"), "us": ("ABD", "United States"), "nl": ("Hollanda", "Netherlands"),
                "de": ("Almanya", "Germany"), "fr": ("Fransa", "France"), "ae": ("BAE", "United Arab Emirates")}


def unit(title_tr, title_en, kind, reports, nat=None):
    return {"title": (title_tr, title_en), "kind": kind, "reports": reports, "nat": nat}


def solo(title_tr, title_en, n=1, nat=None):
    return [{"title": (title_tr, title_en), "nat": nat} for _ in range(n)]


def dept(name, head, nat=None):
    return {"name": name, "head": head, "nat": nat}


# --- Logo Yazılım: product-led software company, flat and squad-shaped. -------

LOGO = {
    "name": "Logo Yazılım",
    "domain": "logo-demo.test",
    "nat": "tr",
    "ceo": ("Genel Müdür (CEO)", "Chief Executive Officer"),
    "company_objectives": [
        ("Bulut ERP aboneliklerini büyüterek tekrarlayan geliri artır", "Grow recurring revenue through cloud ERP subscriptions", ["software", "sales_b2b", "marketing"]),
        ("KOBİ segmentinde pazar liderliğini koru", "Keep market leadership in the SMB segment", ["sales_b2b", "marketing", "customer_success"]),
        ("Ürün kalitesini ve müşteri deneyimini üst seviyeye taşı", "Lift product quality and customer experience", ["software", "qa", "platform", "customer_success"]),
        ("Mühendislik verimliliğini artır", "Raise engineering productivity", ["software", "platform", "qa"]),
        ("Karlı büyüme için operasyonel verimliliği artır", "Improve operational efficiency for profitable growth", ["finance", "hr", "customer_success"]),
        ("Yapay zeka destekli özellikleri ürünlere kazandır", "Bring AI-assisted features into the products", ["software", "platform", "marketing"]),
        ("Yeteneği çek, geliştir ve elde tut", "Attract, grow and keep talent", ["hr"]),
        ("İş ortağı ekosistemini güçlendir", "Strengthen the partner ecosystem", ["sales_b2b", "customer_success"]),
    ],
    "departments": [
        dept("Ürün ve Teknoloji", unit("Teknoloji Direktörü (CTO)", "Chief Technology Officer", "software", [
            unit("ERP Geliştirme Müdürü", "ERP Engineering Manager", "software",
                 solo("Kıdemli Yazılım Geliştirici", "Senior Software Engineer", 2) + solo("Yazılım Geliştirici", "Software Engineer", 2)),
            unit("Bulut Platform Müdürü", "Cloud Platform Manager", "platform",
                 solo("DevOps Mühendisi", "DevOps Engineer", 2) + solo("Site Güvenilirlik Mühendisi", "Site Reliability Engineer")),
            unit("Kalite Güvence Takım Lideri", "QA Team Lead", "qa",
                 solo("Test Otomasyon Mühendisi", "Test Automation Engineer", 2) + solo("Test Uzmanı", "QA Specialist")),
            unit("Mobil Geliştirme Takım Lideri", "Mobile Engineering Lead", "software",
                 solo("Mobil Uygulama Geliştirici", "Mobile Developer", 2)),
        ])),
        dept("Satış", unit("Satış Direktörü", "Sales Director", "sales_b2b", [
            unit("Kurumsal Satış Müdürü", "Enterprise Sales Manager", "sales_b2b",
                 solo("Kurumsal Müşteri Yöneticisi", "Enterprise Account Executive", 3)),
            unit("İş Ortakları Kanal Müdürü", "Partner Channel Manager", "sales_b2b",
                 solo("İş Ortağı Geliştirme Uzmanı", "Partner Development Specialist", 3)),
        ])),
        dept("Pazarlama", unit("Pazarlama Direktörü", "Marketing Director", "marketing", [
            unit("Dijital Pazarlama Müdürü", "Digital Marketing Manager", "marketing",
                 solo("Performans Pazarlama Uzmanı", "Performance Marketing Specialist") + solo("İçerik Pazarlama Uzmanı", "Content Marketing Specialist")),
            unit("Ürün Pazarlama Müdürü", "Product Marketing Manager", "marketing",
                 solo("Ürün Pazarlama Uzmanı", "Product Marketing Specialist", 2)),
        ])),
        dept("Müşteri Başarısı ve Destek", unit("Müşteri Deneyimi Direktörü", "Customer Experience Director", "customer_success", [
            unit("Teknik Destek Müdürü", "Technical Support Manager", "customer_success",
                 solo("Teknik Destek Uzmanı", "Technical Support Specialist", 3)),
            unit("Müşteri Başarısı Takım Lideri", "Customer Success Lead", "customer_success",
                 solo("Müşteri Başarısı Yöneticisi", "Customer Success Manager", 2)),
        ])),
        dept("Finans", unit("Finans Direktörü (CFO)", "Chief Financial Officer", "finance", [
            unit("Finansal Planlama ve Analiz Müdürü", "FP&A Manager", "finance",
                 solo("Finansal Analist", "Financial Analyst", 2)),
            unit("Muhasebe Müdürü", "Accounting Manager", "finance",
                 solo("Muhasebe Uzmanı", "Accounting Specialist", 2)),
        ])),
        dept("İnsan Kaynakları", unit("İnsan Kaynakları Direktörü", "HR Director", "hr", [
            unit("Yetenek Kazanımı Müdürü", "Talent Acquisition Manager", "hr",
                 solo("Teknik İşe Alım Uzmanı", "Technical Recruiter", 2)),
            unit("Eğitim ve Gelişim Takım Lideri", "Learning & Development Lead", "hr",
                 solo("Eğitim Uzmanı", "L&D Specialist")),
        ])),
    ],
}

# --- Eczacıbaşı: a group of businesses, each run by a group president. -------

ECZACIBASI = {
    "name": "Eczacıbaşı",
    "domain": "eczacibasi-demo.test",
    "nat": "tr",
    "ceo": ("Topluluk CEO'su", "Group CEO"),
    "company_objectives": [
        ("Yapı ürünlerinde ihracatla büyümeyi sürdür", "Keep growing building products through exports", ["manufacturing", "export", "sales_retail"]),
        ("Tüketim ürünlerinde marka gücünü ve karlılığı artır", "Grow brand strength and margin in consumer products", ["marketing", "sales_retail", "manufacturing"]),
        ("Sağlık işinde ruhsatlı ürün portföyünü genişlet", "Broaden the registered portfolio in healthcare", ["regulatory", "rnd", "sales_b2b"]),
        ("Üretimde verimlilik ve kalite mükemmelliğine ulaş", "Reach efficiency and quality excellence in production", ["manufacturing", "quality"]),
        ("2030 sürdürülebilirlik taahhütlerinde ilerle", "Advance on the 2030 sustainability commitments", ["sustainability", "manufacturing", "quality"]),
        ("Dijital dönüşümle süreçleri hızlandır", "Speed up processes through digital transformation", ["it", "finance", "hr"]),
        ("Nakit yaratımını ve finansal dayanıklılığı güçlendir", "Strengthen cash generation and financial resilience", ["finance"]),
        ("Geleceğin liderlerini yetiştir", "Develop the leaders of the future", ["hr"]),
    ],
    "departments": [
        dept("Yapı Ürünleri", unit("Yapı Ürünleri Grubu Başkanı", "President, Building Products", "manufacturing", [
            unit("Seramik Üretim Direktörü", "Ceramics Production Director", "manufacturing", [
                unit("Bozüyük Fabrika Müdürü", "Bozüyük Plant Manager", "manufacturing",
                     solo("Üretim Mühendisi", "Production Engineer", 2) + solo("Bakım Planlama Uzmanı", "Maintenance Planner")),
                unit("Proses Geliştirme Müdürü", "Process Engineering Manager", "manufacturing",
                     solo("Proses Mühendisi", "Process Engineer", 2)),
            ]),
            unit("Yurt İçi Satış Müdürü", "Domestic Sales Manager", "sales_retail",
                 solo("Bölge Satış Müdürü", "Regional Sales Manager", 2) + solo("Bayi Geliştirme Uzmanı", "Dealer Development Specialist")),
            unit("İhracat Müdürü", "Export Manager", "export",
                 solo("İhracat Bölge Yöneticisi", "Export Area Manager", 2)),
        ])),
        dept("Tüketim Ürünleri", unit("Tüketim Ürünleri Grubu Başkanı", "President, Consumer Products", "marketing", [
            unit("Kâğıt Ürünleri Fabrika Müdürü", "Tissue Plant Manager", "manufacturing",
                 solo("Vardiya Mühendisi", "Shift Engineer", 2) + solo("Üretim Planlama Uzmanı", "Production Planner")),
            unit("Marka Müdürü", "Brand Manager", "marketing",
                 solo("Kıdemli Marka Uzmanı", "Senior Brand Executive") + solo("Marka Uzmanı", "Brand Executive")),
            unit("Modern Kanal Satış Müdürü", "Modern Trade Sales Manager", "sales_retail",
                 solo("Kilit Müşteri Yöneticisi", "Key Account Manager", 2)),
        ])),
        dept("Sağlık", unit("Sağlık Grubu Başkanı", "President, Healthcare", "rnd", [
            unit("Ruhsatlandırma Müdürü", "Regulatory Affairs Manager", "regulatory",
                 solo("Ruhsatlandırma Uzmanı", "Regulatory Affairs Specialist", 2)),
            unit("Hastane Kanalı Satış Müdürü", "Hospital Channel Sales Manager", "sales_b2b",
                 solo("Ürün Satış Temsilcisi", "Medical Sales Representative", 2)),
            unit("Ar-Ge Formülasyon Müdürü", "R&D Formulation Manager", "rnd",
                 solo("Formülasyon Uzmanı", "Formulation Scientist", 2)),
        ])),
        dept("Kalite ve Sürdürülebilirlik", unit("Kalite ve Sürdürülebilirlik Direktörü", "Quality & Sustainability Director", "quality", [
            unit("Kalite Yönetim Sistemleri Müdürü", "Quality Systems Manager", "quality",
                 solo("Kalite Güvence Uzmanı", "Quality Assurance Specialist", 2)),
            unit("Sürdürülebilirlik Müdürü", "Sustainability Manager", "sustainability",
                 solo("Çevre ve Enerji Uzmanı", "Environment & Energy Specialist", 2)),
        ])),
        dept("Finans", unit("Mali İşler Direktörü (CFO)", "Chief Financial Officer", "finance", [
            unit("Finansal Kontrol Müdürü", "Financial Control Manager", "finance",
                 solo("Kontrol Uzmanı", "Controller", 2)),
            unit("Hazine Müdürü", "Treasury Manager", "finance",
                 solo("Hazine Uzmanı", "Treasury Specialist")),
        ])),
        dept("İnsan Kaynakları", unit("İnsan Kaynakları Direktörü", "HR Director", "hr", [
            unit("İşe Alım Müdürü", "Recruitment Manager", "hr",
                 solo("İşe Alım Uzmanı", "Recruitment Specialist", 2)),
            unit("Organizasyonel Gelişim Müdürü", "Organisational Development Manager", "hr",
                 solo("Yetenek Yönetimi Uzmanı", "Talent Management Specialist")),
        ])),
        dept("Bilgi Teknolojileri", unit("Bilgi Teknolojileri Direktörü (CIO)", "Chief Information Officer", "it", [
            unit("Dijital Dönüşüm Müdürü", "Digital Transformation Manager", "it",
                 solo("İş Analisti", "Business Analyst") + solo("Veri Analisti", "Data Analyst")),
        ])),
    ],
}

# --- Danone Türkiye: a country business that also runs a regional cluster. ----
# Turkish colleagues set OKRs together in Turkish; anyone working with or for
# someone from another country writes in English.

DANONE = {
    "name": "Danone Türkiye",
    "domain": "danone-demo.test",
    "nat": "tr",
    "ceo": ("Türkiye ve Orta Doğu Cluster Genel Müdürü", "General Manager, Türkiye & Middle East Cluster"),
    "objectives_language": "en",
    "company_objectives": [
        ("Grow dairy and waters volume ahead of the market", "Grow dairy and waters volume ahead of the market", ["sales_retail", "marketing"]),
        ("Win in modern and traditional trade", "Win in modern and traditional trade", ["sales_retail", "supply"]),
        ("Deliver a healthier portfolio through renovation", "Deliver a healthier portfolio through renovation", ["rnd", "quality", "marketing"]),
        ("Run a resilient, cost-efficient cluster supply chain", "Run a resilient, cost-efficient cluster supply chain", ["supply", "manufacturing", "quality"]),
        ("Expand the cluster's export and international business", "Expand the cluster's export and international business", ["export", "sales_retail"]),
        ("Progress towards B Corp and carbon commitments", "Progress towards B Corp and carbon commitments", ["sustainability", "manufacturing", "supply"]),
        ("Protect margin through productivity", "Protect margin through productivity", ["finance", "manufacturing", "supply"]),
        ("Build an engaged, future-fit organisation", "Build an engaged, future-fit organisation", ["hr"]),
    ],
    "departments": [
        dept("Ticari Operasyonlar", unit("Ticari Direktör", "Commercial Director", "sales_retail", [
            unit("Geleneksel Kanal Satış Müdürü", "Traditional Trade Sales Manager", "sales_retail",
                 solo("Bölge Satış Şefi", "Area Sales Supervisor", 2) + solo("Satış Temsilcisi", "Sales Representative")),
            unit("Modern Kanal Satış Müdürü", "Modern Trade Sales Manager", "sales_retail",
                 solo("Kilit Müşteri Yöneticisi", "Key Account Manager", 2)),
        ])),
        dept("Pazarlama", unit("Pazarlama Direktörü", "Marketing Director", "marketing", [
            unit("Süt Ürünleri Marka Müdürü", "Dairy Brand Manager", "marketing",
                 solo("Marka Uzmanı", "Brand Executive", 2)),
            unit("Su Kategorisi Marka Müdürü", "Waters Brand Manager", "marketing",
                 solo("Marka Uzmanı", "Brand Executive") + solo("Tüketici İçgörü Uzmanı", "Consumer Insights Specialist")),
        ])),
        dept("Üretim ve Kalite", unit("Fabrika Direktörü", "Plant Director", "manufacturing", [
            unit("Lüleburgaz Üretim Müdürü", "Lüleburgaz Production Manager", "manufacturing",
                 solo("Üretim Şefi", "Production Supervisor", 2) + solo("Bakım Mühendisi", "Maintenance Engineer")),
            unit("Kalite Güvence Müdürü", "Quality Assurance Manager", "quality",
                 solo("Kalite Kontrol Uzmanı", "Quality Control Specialist", 2)),
        ])),
        dept("Cluster Supply Chain", unit("Tedarik Zinciri Cluster Direktörü", "Cluster Supply Chain Director", "supply", [
            unit("Talep Planlama Müdürü", "Demand Planning Manager", "supply",
                 solo("Talep Planlama Uzmanı", "Demand Planner", 1) + solo("Talep Planlama Uzmanı", "Demand Planner", 1, nat="nl")),
            unit("Lojistik Müdürü", "Logistics Manager", "supply",
                 solo("Depo Operasyon Şefi", "Warehouse Operations Supervisor") + solo("Dağıtım Planlama Uzmanı", "Distribution Planner")),
        ]), nat="nl"),
        dept("Cluster Finance", unit("Finans Direktörü (CFO)", "Cluster Chief Financial Officer", "finance", [
            unit("Finansal Planlama Müdürü", "FP&A Manager", "finance",
                 solo("Finansal Analist", "Financial Analyst", 2)),
            unit("Controlling Manager", "Controlling Manager", "finance",
                 solo("Controller", "Controller", 1, nat="de") + solo("Maliyet Kontrol Uzmanı", "Cost Controller")),
        ], nat=None)),
        dept("İnsan Kaynakları", unit("İnsan Kaynakları Direktörü", "HR Director", "hr", [
            unit("Yetenek ve Kültür Müdürü", "Talent & Culture Manager", "hr",
                 solo("İK İş Ortağı", "HR Business Partner", 2)),
        ])),
        dept("Germany Commercial", unit("Country Manager Germany", "Country Manager Germany", "sales_retail", [
            unit("Head of Key Accounts", "Head of Key Accounts", "sales_retail",
                 solo("Key Account Manager", "Key Account Manager", 2)),
            unit("Trade Marketing Manager", "Trade Marketing Manager", "marketing",
                 solo("Trade Marketing Executive", "Trade Marketing Executive")),
        ], nat="de"), nat="de"),
        dept("France R&D and Quality Liaison", unit("Head of Nutrition Research", "Head of Nutrition Research", "rnd", [
            unit("Product Development Lead", "Product Development Lead", "rnd",
                 solo("Nutrition Scientist", "Nutrition Scientist", 2)),
            unit("Food Safety Liaison Manager", "Food Safety Liaison Manager", "quality",
                 solo("Regulatory Specialist", "Regulatory Specialist")),
        ], nat="fr"), nat="fr"),
        dept("Gulf and Export", unit("Head of Gulf & Export", "Head of Gulf & Export", "export", [
            unit("Export Sales Manager GCC", "Export Sales Manager GCC", "export",
                 solo("Distributor Development Manager", "Distributor Development Manager", 2)),
            unit("Export Operations Lead", "Export Operations Lead", "supply",
                 solo("Export Coordinator", "Export Coordinator") + solo("İhracat Operasyon Uzmanı", "Export Operations Specialist", 1, nat="tr")),
        ], nat="ae"), nat="ae"),
    ],
}

# --- Henkel USA: two business units plus functions, deeper hierarchy. ---------

HENKEL = {
    "name": "Henkel USA",
    "domain": "henkel-demo.test",
    "nat": "us",
    "currency": "USD",
    "ceo": ("Başkan ve CEO, Henkel ABD", "President & CEO, Henkel USA"),
    "company_objectives": [
        ("Grow Adhesive Technologies share in industrial and electronics markets", "Grow Adhesive Technologies share in industrial and electronics markets", ["sales_b2b", "rnd"]),
        ("Win with Consumer Brands at our largest retail partners", "Win with Consumer Brands at our largest retail partners", ["marketing", "sales_retail"]),
        ("Run safe, efficient and reliable plants", "Run safe, efficient and reliable plants", ["manufacturing", "quality", "supply"]),
        ("Deliver the margin expansion plan", "Deliver the margin expansion plan", ["finance", "supply", "manufacturing"]),
        ("Hit 2030 climate-positive milestones", "Hit 2030 climate-positive milestones", ["sustainability", "manufacturing"]),
        ("Use data and digital to serve customers better", "Use data and digital to serve customers better", ["it", "marketing", "sales_b2b"]),
        ("Build a diverse, high-performing team", "Build a diverse, high-performing team", ["hr"]),
        ("Launch the next wave of innovation", "Launch the next wave of innovation", ["rnd", "marketing"]),
    ],
    "departments": [
        dept("Adhesive Technologies", unit("Başkan, Yapıştırıcı Teknolojileri", "President, Adhesive Technologies", "sales_b2b", [
            unit("Direktör, Endüstriyel Montaj", "Director, Industrial Assembly", "sales_b2b", [
                unit("Bölge Satış Müdürü, Ortabatı", "Regional Sales Manager, Midwest", "sales_b2b",
                     solo("Hesap Yöneticisi", "Account Manager", 2) + solo("Teknik Satış Temsilcisi", "Technical Sales Representative")),
                unit("Bölge Satış Müdürü, Güneydoğu", "Regional Sales Manager, Southeast", "sales_b2b",
                     solo("Hesap Yöneticisi", "Account Manager", 2)),
            ]),
            unit("Direktör, Elektronik Uygulama Mühendisliği", "Director, Electronics Application Engineering", "rnd", [
                unit("Uygulama Mühendisliği Müdürü", "Application Engineering Manager", "rnd",
                     solo("Uygulama Mühendisi", "Application Engineer", 3)),
            ]),
            unit("Ambalaj Yapıştırıcıları Satış Müdürü", "Packaging Adhesives Sales Manager", "sales_b2b",
                 solo("Kilit Müşteri Yöneticisi", "Key Account Manager", 2)),
        ])),
        dept("Consumer Brands", unit("Başkan, Tüketici Markaları", "President, Consumer Brands", "marketing", [
            unit("Direktör, Çamaşır ve Ev Bakımı Pazarlama", "Director, Laundry & Home Care Marketing", "marketing", [
                unit("Kıdemli Marka Müdürü", "Senior Brand Manager", "marketing",
                     solo("Marka Müdürü", "Brand Manager") + solo("Yardımcı Marka Müdürü", "Associate Brand Manager", 2)),
            ]),
            unit("Saç Bakımı Marka Müdürü", "Hair Care Brand Manager", "marketing",
                 solo("Yardımcı Marka Müdürü", "Associate Brand Manager", 2)),
            unit("Ulusal Müşteri Direktörü", "National Accounts Director", "sales_retail",
                 solo("Müşteri Takım Lideri", "Customer Team Lead", 2) + solo("Kategori Analisti", "Category Analyst")),
        ])),
        dept("Operations", unit("Kıdemli Başkan Yardımcısı, Operasyonlar", "SVP, Operations", "manufacturing", [
            unit("Fabrika Müdürü, Ohio", "Plant Manager, Ohio", "manufacturing",
                 solo("Üretim Müdürü", "Production Manager") + solo("Güvenilirlik Mühendisi", "Reliability Engineer") + solo("Proses Mühendisi", "Process Engineer")),
            unit("Kalite ve İSG Müdürü", "Quality & EHS Manager", "quality",
                 solo("Kalite Mühendisi", "Quality Engineer") + solo("İSG Uzmanı", "EHS Specialist")),
            unit("Tedarik Planlama Müdürü", "Supply Planning Manager", "supply",
                 solo("Tedarik Planlayıcı", "Supply Planner", 2)),
        ])),
        dept("Finance", unit("Finans Direktörü (CFO)", "Chief Financial Officer", "finance", [
            unit("FP&A Direktörü", "Director, FP&A", "finance",
                 solo("Kıdemli Finansal Analist", "Senior Financial Analyst", 2)),
            unit("Muhasebe Müdürü", "Controller", "finance",
                 solo("Muhasebeci", "Staff Accountant")),
        ])),
        dept("People and Culture", unit("İnsan Kaynakları Direktörü (CHRO)", "Chief Human Resources Officer", "hr", [
            unit("Yetenek Kazanımı Müdürü", "Talent Acquisition Manager", "hr",
                 solo("İşe Alım Uzmanı", "Recruiter", 2)),
        ])),
        dept("Digital and IT", unit("Bilgi Teknolojileri Direktörü (CIO)", "Chief Information Officer", "it", [
            unit("Veri ve Analitik Müdürü", "Data & Analytics Manager", "it",
                 solo("Veri Mühendisi", "Data Engineer") + solo("Veri Bilimci", "Data Scientist")),
        ])),
        dept("Sustainability", unit("Sürdürülebilirlik Başkan Yardımcısı", "VP, Sustainability", "sustainability", [
            unit("Sürdürülebilirlik Programları Müdürü", "Sustainability Programs Manager", "sustainability",
                 solo("Sürdürülebilirlik Analisti", "Sustainability Analyst", 2)),
        ])),
    ],
}

COMPANIES = [LOGO, ECZACIBASI, DANONE, HENKEL]
