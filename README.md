# Enkasa & ZDES — Katmanlı Bankacılık, Çift Taraflı Muhasebe ve Enkasa Pay 3D Secure Platformu

**Enkasa & ZDES** (`ZDES.sln`); **ZDES** çevrimiçi teknoloji mağazasını (ASP.NET Core 8.0 Web API + Responsive SPA), **Enkasa** masaüstü ATM Kiosk ve Şube Yönetim terminallerini (.NET Framework 4.7.2 Windows Forms), Tekdüzen Hesap Planı uyumlu **Çift Taraflı Muhasebe Defterini ($\sum \text{Borç} = \sum \text{Alacak}$)**, **Dört Göz (Maker-Checker)** onay mekanizmasını, **Enkasa Pay 3D Secure 2.0 Sanal POS** altyapısını ve React Native / Expo mobil istemcilerini tek çözümde birleştiren tam yığın finans ve e-ticaret platformudur.

---

## Öne Çıkan Mühendislik Özellikleri

- **5 Projeli Bütünleşik Çözüm (`ZDES.sln`):**
  1. `ZDES.Web` *(Başlangıç Projesi — Port `5000`)*: Yalnızca **ZDES** çevrimiçi mağazası + **Enkasa Pay** 3DS Sanal POS ve banka/personel REST API'leri.
  2. `ZDES.Banka.Musteri` *(Masaüstü WinForms)*: **Enkasa ATM Kiosk Terminali**.
  3. `ZDES.Banka.Personel` *(Masaüstü WinForms)*: **Enkasa Şube Portalı**.
  4. `ZDES.Core` *(Multi-target `net472;net8.0`)*: Ortak iş kuralları, çift taraflı muhasebe ve güvenlik çekirdeği.
  5. `ZDES.Tests` *(xUnit)*: Birim ve SQL Server entegrasyon test paketi.
- **Çift Taraflı Muhasebe Defteri (`DefterServisi`):** Her para çekme, para yatırma, havale, kredi kartı borç ödemesi, sanal POS tahsilatı ve iade işlemi aynı `SqlTransaction` içinde dengeli borç/alacak fişine dönüştürülür (`CK_muhasebe_fisleri_denge`).
- **Dört Göz İlkesi & RBAC (`MakerCheckerServisi`):** `GISE_PERSONELI` hassas işlemler için onay talebi açar; yalnızca `SUBE_MUDURU` (ve farklı bir personel) talebi onaylayabilir (`CK_maker_checker_farkli`).
- **Enkasa Pay 3D Secure 2.0 Sanal POS (`SanalPosServisi`):**
  - ISO/IEC 7812-1 Luhn Mod-10 kart numarası doğrulaması (`9999` **Enkasa Kart Combo** / `9998` **Enkasa Kart Debit**).
  - Sunucu taraflı sepet/varyant fiyat doğrulaması ve doğru KDV (%20 dahil: `tutar * 0.20 / 1.20`) hesabı.
  - CSPRNG (`RandomNumberGenerator`) 6 haneli tek kullanımlık OTP, 180 sn zaman aşımı, 3 hatalı deneme blokajı.
  - Ödeme aracına duyarlı iade: Kredi kartı harcamasının iadesi kart borcunu (`krediKartlari.borc`) düşer, banka kartı iadesi vadesiz hesaba yansır ve ters muhasebe fişi kesilir.
- **JWT Bearer & API Güvenliği:** HMAC-SHA256 imzalı JWT kimlik doğrulama, rol politikaları (`Musteri`, `GISE_PERSONELI`, `SUBE_MUDURU`), JWT claim tabanlı IDOR koruması, PBKDF2-HMAC-SHA256 (`100.000` iterasyon) ve sabit zamanlı karşılaştırma.
- **ZDES Vitrin & `/urun/{id}` Deneyimi:** Yerel varyant duyarlı 12 vektör SVG ürün görseli (`/images/products/z*.svg`), derin bağlantılı `/urun/{id}` ürün detay sayfaları (`zphone-16-pro`, `zbook-pro-14`, `zpad-ultra-11`, `zwatch-ultra-2`, `zpods-pro-2`), WCAG 2.1 AA kontrastı ve Apple HIG uyumlu erişilebilir arayüz.

---

## Sistem Mimarisi

```mermaid
flowchart TD
    Store["ZDES Web Mağazası & Enkasa Pay 3DS<br/>(ZDES.Web SPA — Port 5000)"]
    AtmApp["Enkasa ATM Kiosk Terminali<br/>(ZDES.Banka.Musteri — WinForms)"]
    BranchApp["Enkasa Şube Portalı<br/>(ZDES.Banka.Personel — WinForms)"]
    MobCust["Enkasa Mobil (Expo / RN — Port 8081)"]
    MobStaff["Enkasa Personel Mobil (Expo / RN — Port 8082)"]

    Api["ZDES.Web Minimal API (.NET 8.0)<br/>JWT Bearer Auth + RBAC + CORS"]
    Core["ZDES.Core İş ve Güvenlik Katmanı<br/>Musteri | Personel | SanalPos | Defter | MakerChecker"]
    Sql[("SQL Server Express<br/>zdes_bank")]

    Store -->|HTTPS / JSON| Api
    MobCust -->|Bearer JWT| Api
    MobStaff -->|Bearer JWT| Api
    Api --> Core
    AtmApp --> Core
    BranchApp --> Core
    Core -->|SqlTransaction + Parametrik SQL| Sql
```

---

## Veritabanı İlişki Diyagramı (ER)

```mermaid
erDiagram
    musteriler ||--o{ islemler : "yapar"
    musteriler ||--o| krediKartlari : "aktif_kredi_karti"
    musteriler ||--o| bankaKartlari : "aktif_banka_karti"
    personeller ||--o{ onay_talepleri : "maker_olusturur"
    personeller ||--o{ onay_talepleri : "checker_onaylar"
    muhasebe_fisleri ||--|{ muhasebe_satirlari : "icerir"
    muhasebe_hesap_plani ||--o{ muhasebe_satirlari : "siniflandirir"

    musteriler {
        bigint Id PK
        nvarchar tcNo UK
        nvarchar hesapNo UK
        decimal bakiye
        int durum
    }
    personeller {
        bigint Id PK
        varchar sicilNo UK
        nvarchar tcNo UK
        varchar rol
        int durum
    }
    islemler {
        bigint Id PK
        bigint musteriId FK
        nvarchar islemTuru
        decimal tutar
        decimal sonBakiye
    }
    muhasebe_fisleri {
        int id PK
        varchar fisNo UK
        decimal toplamBorc
        decimal toplamAlacak
    }
    onay_talepleri {
        int id PK
        varchar talepTuru
        bigint makerPersonelId FK
        bigint checkerPersonelId FK
        varchar durum
    }
```

---

## Enkasa Pay 3D Secure 2.0 Ödeme ve Muhasebe Akışı

```mermaid
sequenceDiagram
    actor U as Müşteri (ZDES)
    participant W as ZDES.Web API
    participant P as SanalPosServisi
    participant D as DefterServisi
    participant DB as SQL Server (zdes_bank)

    U->>W: POST /api/sanalpos/3ds-baslat (Kart, CVV, Kalemler, Taksit)
    W->>W: Katalog & Varyant Fiyatını Sunucuda Doğrula
    W->>P: Baslat3DS()
    P->>DB: Kart Durumu, SKT, PBKDF2 CVV & Limit/Bakiye Kontrolü
    P-->>U: 3DS İşlem ID + OTP (Dev Simülasyonu)
    U->>W: POST /api/sanalpos/3ds-dogrula (IslemId, OTP)
    W->>P: Dogrula3DS()
    P->>DB: BEGIN TRAN (Limit/Bakiye Düş + Üye İşyeri Alacak + Islem Log)
    P->>D: MuhasebeFisiOlustur (Borç 108/300 = Alacak 301)
    D->>DB: INSERT muhasebe_fisleri & muhasebe_satirlari + COMMIT
    P-->>U: Resmi Dekont (DEK-...) + İmzalı İade Token
```

---

## Klasör Yapısı

```text
E:\BankaVeEticaret\
├── ZDES.Core\              # Çekirdek iş kuralları, defter, Maker-Checker, Sanal POS
├── ZDES.Web\               # .NET 8.0 Minimal API + ZDES Mağaza & Enkasa Pay SPA
├── ZDES.Banka.Musteri\     # Enkasa ATM Kiosk Terminali (WinForms .NET 4.7.2)
├── ZDES.Banka.Personel\    # Enkasa Şube Portalı (WinForms .NET 4.7.2)
├── ZDES.Tests\             # xUnit birim & entegrasyon test paketi
├── ZiraatMobil.App\        # Enkasa Mobil (Expo / React Native — mobil cihaz)
├── ZiraatMobil.Personel\   # Enkasa Personel Mobil (Expo / React Native — mobil cihaz)
├── docs\
│   ├── 01_schema_create.sql                # İdempotent DDL şema betiği
│   ├── 02_seed_demo.sql                    # İdempotent demo tohum verisi
│   ├── MIMARI_VE_GUVENLIK_DOKUMANTASYONU.md
│   └── APPLE_HIG_DENETIM_RAPORU.md
├── tum-sistemi-baslat.bat  # ZDES Web + Enkasa ATM + Enkasa Şube başlatıcısı
└── ZDES.sln
```

---

## Hızlı Başlangıç

### 1. Veritabanı Kurulumu (`.\SQLEXPRESS`)

İdempotent SQL betiklerini sırayla çalıştırın (`sqlcmd` veya SSMS ile):

```powershell
sqlcmd -S .\SQLEXPRESS -E -i docs\01_schema_create.sql
sqlcmd -S .\SQLEXPRESS -E -i docs\02_seed_demo.sql
```

*(Alternatif olarak `powershell -ExecutionPolicy Bypass -File scripts\setup_zdes_db.ps1` komutu da kullanılabilir.)*

### 2. Derleme ve Test

```powershell
dotnet build ZDES.sln
dotnet test ZDES.sln
```

### 3. Visual Studio (`F5`) veya Tek Tıkla Başlatma

- **Visual Studio ile (`F5`):** `ZDES.sln` dosyasını açın; `ZDES.Web` ilk/varsayılan başlangıç projesidir (`launchSettings.json` `http://localhost:5000` adresini tarayıcıda açar). Çoklu başlangıç (`Multiple Startup Projects`) ile `ZDES.Web`, `ZDES.Banka.Musteri` ve `ZDES.Banka.Personel` eşzamanlı başlatılabilir.
- **Komut satırı / Batch ile tüm sistemi başlatma:**

```cmd
tum-sistemi-baslat.bat
```

Bu komut;
1. **ZDES** Web Mağazası ve API'yi (`http://localhost:5000`),
2. **Enkasa ATM Kiosk Terminali** masaüstü uygulamasını (`ZDES.Banka.Musteri`),
3. **Enkasa Şube Portalı** masaüstü uygulamasını (`ZDES.Banka.Personel`)
başlatır.

- **Doğrudan Web API ve ZDES Mağazasını başlatma:**

```powershell
dotnet run --project ZDES.Web\ZDES.Web.csproj --launch-profile http
```

Tarayıcıda: `http://localhost:5000` (ürün detay örneği: `http://localhost:5000/urun/zphone-16-pro`).

### 4. Mobil İstemciler (Opsiyonel — Expo Go / Mobil Cihaz)

```powershell
# Enkasa Mobil (Expo Metro — Port 8081)
cd ZiraatMobil.App && npm install && npm start

# Enkasa Personel Mobil (Expo Metro — Port 8082)
cd ZiraatMobil.Personel && npm install && npm start
```

---

## Yerel Geliştirme / Demo Test Hesapları

> Bu hesaplar yalnızca yerel geliştirme ve sunum ortamında `docs/02_seed_demo.sql` ile yüklenen test verileridir.

| Rol | Kimlik / Sicil | Demo PIN / Şifre | Not |
| :--- | :--- | :--- | :--- |
| **Bireysel Müşteri** | TCKN: `12345678901` (Can Demir) | `584920` | Hesap No: `100001` |
| **Gişe Personeli** | Sicil: `1001` / TCKN: `11111111110` | `192837` | `GISE_PERSONELI` |
| **Şube Müdürü** | Sicil: `1002` / TCKN: `22222222220` | `948201` | `SUBE_MUDURU` |
| **ZDES Üye İşyeri** | Hesap No: `900001` | — | Sanal POS tahsilat hesabı |

---

## İlgili Belgeler

- [Mimari ve Güvenlik Dokümantasyonu](docs/MIMARI_VE_GUVENLIK_DOKUMANTASYONU.md)
- [Apple HIG Web UI Denetim ve İyileştirme Raporu](docs/APPLE_HIG_DENETIM_RAPORU.md)
- [İdempotent Şema Betiği (SQL)](docs/01_schema_create.sql)
- [İdempotent Demo Tohum Betiği (SQL)](docs/02_seed_demo.sql)
