# Enkasa & ZDES — Mimari ve Güvenlik Dokümantasyonu

> **Amaç:** Bu belge, `E:\BankaVeEticaret` (`ZDES.sln`) platformunun 5 projeli teknik mimarisini, **Enkasa** (masaüstü WinForms ATM/Şube terminalleri + Expo mobil bankacılık istemcileri + **Enkasa Pay 3D Secure 2.0** Sanal POS), **ZDES** çevrimiçi teknoloji mağazasını, çift taraflı muhasebe (Double-Entry Ledger) yapısını, Dört Göz (Maker-Checker) onay akışını ve P0/P1 güvenlik iyileştirmelerini dürüst ve doğrulanabilir biçimde belgeler.

---

## 1. Katmanlı Mimari (N-Tier) ve 5 Projeli Çözüm (`ZDES.sln`)

Platform, çekirdek bankacılık ve muhasebe iş kurallarını web mağazasından, masaüstü ATM/Şube istemcilerinden ve mobil uygulamalardan ayıran modüler bir **Katmanlı Mimari (N-Tier)** kullanır:

| Bileşen | Teknoloji / Tür | Sorumluluk |
| :--- | :--- | :--- |
| **`ZDES.Web`** *(Başlangıç Projesi)* | ASP.NET Core 8.0 Minimal API (`Program.cs`) + Vanilla SPA (`wwwroot/`) | **ZDES** çevrimiçi teknoloji mağazası vitrini (`/`, `/urun/{id}`), sepet/KDV hesaplama, **Enkasa Pay** 3DS Sanal POS uç noktaları, mobil bankacılık/şube REST API'leri, HMAC-SHA256 JWT Bearer doğrulama/yetkilendirme. |
| **`ZDES.Banka.Musteri`** | .NET Framework 4.7.2 Windows Forms (Masaüstü) | **Enkasa ATM Kiosk Terminali** — Müşteri girişi, bakiye sorgulama, para çekme/yatırma, havale, Enkasa Kart görüntüleme/borç ödeme, hesap ekstresi. |
| **`ZDES.Banka.Personel`** | .NET Framework 4.7.2 Windows Forms (Masaüstü) | **Enkasa Şube Portalı** — Personel girişi, müşteri ekleme/arama, tek seferlik CVV/SKT gösterimli kart basımı, Maker-Checker onay talebi yönetimi. |
| **`ZDES.Core`** | .NET 8.0 / .NET Framework 4.7.2 (`multi-target`), C# 12 | İş servisleri (`MusteriServisi`, `PersonelServisi`, `DefterServisi`, `MakerCheckerServisi`, `SanalPosServisi`), kriptografi (`ParolaYardimcisi`, `JwtTokenServisi`), doğrulamalar (`LuhnAlgoritmasi`, `TcKimlikDogrulayici`, `PinDogrulayici`), veri erişim yardımcıları (`BaglantiSaglayici`, `IslemLoglayici`). |
| **`ZDES.Tests`** | xUnit + FluentAssertions | Algoritma, parola hashleme, defter dengesi, Enkasa Pay 3DS, Maker-Checker, JWT ve uçtan uca entegrasyon testleri. |
| **`ZiraatMobil.App`** *(Enkasa Mobil)* | React Native / Expo + TypeScript (Port `8081`) | Mobil telefon / Expo Go üzerinden çalışan bireysel müşteri bankacılık istemcisi (JWT Bearer API erişimi). |
| **`ZiraatMobil.Personel`** *(Enkasa Personel)* | React Native / Expo + TypeScript (Port `8082`) | Mobil telefon / Expo Go üzerinden çalışan şube personel istemcisi (JWT Bearer API erişimi). |

### Kanal ve Güvenlik Sınırı
- **Web vs Masaüstü Ayrımı:** Web tarayıcısı (`http://localhost:5000`) yalnızca **ZDES** e-ticaret mağazası ve **Enkasa Pay** 3D Secure ödeme akışı içindir; bankacılık arayüzü masaüstü **`ZDES.Banka.Musteri`** / **`ZDES.Banka.Personel`** WinForms uygulamaları ile mobil Expo istemcileri üzerinden sunulur.
- **İş Kuralı Bütünlüğü:** Her finansal güncelleme, denetim izi ve muhasebe fişi **`ZDES.Core`** içindeki tek bir `SqlTransaction` sınırında yürütülür.

---

## 2. Çift Taraflı Muhasebe Defteri (`DefterServisi`)

**Enkasa**, her finansal hareketin yalnızca bakiye sütununu güncellemesini değil, aynı zamanda **Tekdüzen Hesap Planı** çerçevesinde dengeli muhasebe fişi üretmesini zorunlu kılar (`ZDES.Core/Servisler/DefterServisi.cs`).

### Veritabanı Seviyesinde Korumalar (`docs/01_schema_create.sql`)
- `muhasebe_fisleri`: `CONSTRAINT CK_muhasebe_fisleri_denge CHECK (toplamBorc = toplamAlacak)`
- `muhasebe_satirlari`: `CONSTRAINT CK_satir_pozitif CHECK (borc >= 0 AND alacak >= 0 AND (borc > 0 OR alacak > 0))` ve `CK_satir_tek_taraf CHECK ((borc > 0 AND alacak = 0) OR (alacak > 0 AND borc = 0))`
- Uygulama katmanında da `DefterServisi.MuhasebeFisiOlustur` toplam borç ve toplam alacak eşit değilse `LedgerImbalanceException` fırlatarak transaction'ı geri alır (`Rollback`).

### Hesap Planı ve Hareket Eşleşmeleri

| Hesap Kodu | Hesap Adı | Tür |
| :---: | :--- | :---: |
| `100` | Fiziksel Kasa Hesabı | `AKTIF` |
| `102` | Banka Kredi ve Likidite Hesabı | `AKTIF` |
| `108` | POS Takas ve Transit Hesabı | `AKTIF` |
| `300` | Müşteri Vadesiz Mevduat Yükümlülüğü | `PASIF` |
| `301` | ZDES Sanal POS Alacakları | `PASIF` |
| `600` | Banka Komisyon ve İşlem Gelirleri | `GELIR` |

| İşlem Türü | Borç (Debit) Hesabı | Alacak (Credit) Hesabı |
| :--- | :--- | :--- |
| `PARA_CEKME` | `300` (Müşteri Mevduatı Azalır) | `100` (Fiziksel Kasa Azalır) |
| `PARA_YATIRMA` | `100` (Fiziksel Kasa Artar) | `300` (Müşteri Mevduatı Artar) |
| `HAVALE` | `300` (Gönderen Mevduatı Azalır) | `300` (Alıcı Mevduatı Artar) |
| `KK_ODEME` | `300` (Vadesiz Mevduat Azalır) | `102` (Banka Kredi Alacağı Kapanır) |
| `SANAL_POS_TAHSILAT` | `108` (Kredi Kartı) / `300` (Debit Kart) | `301` (ZDES Üye İşyeri Alacağı) |
| `IADE` *(Debit / Kredi)* | `301` (ZDES Alacağı İptal) | `300` (Debit iade) / `108` (Kredi kartı borç düşümü) |

---

## 3. Dört Göz İlkesi (Maker-Checker) ve RBAC

Hassas şube operasyonları (`BLOKAJ_KALDIRMA`, `MUSTERI_SIL`) tek bir gişe personelinin inisiyatifine bırakılmaz (`MakerCheckerServisi.cs` ve `onay_talepleri` tablosu):

1. **Rol Ayrımı (`personeller.rol`):**
   - `GISE_PERSONELI`: Müşteri kaydı açabilir, kart basabilir ve hassas işlemler için onay talebi (`BEKLEMEDE`) oluşturabilir; ancak talep onaylayamaz veya reddedemez.
   - `SUBE_MUDURU`: Bekleyen talepleri onaylayabilir (`ONAYLANDI`) veya gerekçeli reddedebilir (`REDDEDILDI`).
2. **Çift Katmanlı Dört Göz Kilidi:**
   - **Servis katmanı:** `MakerCheckerServisi.Onayla` içerisinde `checkerRol == "SUBE_MUDURU"` ve `makerId != checkerPersonelId` kontrolü yapılır (`YetkisizOnayException`).
   - **Veritabanı katmanı:** `CONSTRAINT CK_maker_checker_farkli CHECK (checkerPersonelId IS NULL OR makerPersonelId <> checkerPersonelId)` ile aynı personelin kendi talebini onaylaması SQL seviyesinde de engellenir.
3. **Hesap Kapatma (`MUSTERI_SIL`) Ön Koşulları:** Onay anında müşterinin vadesiz bakiyesi (`bakiye == 0`) ve kredi kartı borcu (`borc == 0`) kontrol edilir, aktif kartlar pasife çekilir ve işlem atomik transaction içinde tamamlanır.

---

## 4. Enkasa Pay 3D Secure 2.0 Sanal POS ve KDV Mimarisi

- **Kart Tipi Ayrımı (ISO/IEC 7812-1 Luhn Mod-10):**
  - `9999...`: **Enkasa Kart Combo (Kredi Kartı)** — Limit kontrolü (`kartLimiti - borc >= tutar`), borç artırma, 1/3/6/9 taksit desteği.
  - `9998...`: **Enkasa Kart Debit (Banka Kartı)** — Doğrudan vadesiz hesap bakiyesinden (`musteriler.bakiye >= tutar`) anlık çekim, taksit kapalı.
- **CVV ve Parola Kriptografisi:** PBKDF2-HMAC-SHA256 (`100.000` iterasyon, `16` bayt salt, `32` bayt hash) ve sabit zamanlı byte karşılaştırması (`ParolaYardimcisi`). Yeni kart basımında üretilen CVV ve SKT yalnızca ilk basım yanıtında (`KartBasimSonucu`) tek seferlik döndürülür, veritabanında yalnızca CVV hash'i saklanır.
- **KDV (%20 Dahil) Matrah Hesabı:** Katalog fiyatları KDV dahil (`netToplam`) olduğundan:
  - `kdvTutari = Math.Round(netToplam * 0.20m / 1.20m, 2)`
  - `araToplam = netToplam - kdvTutari`
- **Sunucu Taraflı Fiyat Doğrulaması:** `/api/sanalpos/3ds-baslat` sepetteki ürün ve varyant (`SeciliKapasite`) fiyatlarını sunucuda yeniden hesaplar; istemciden gelen manipüle edilmiş tutarları reddeder.
- **3DS Oturum Güvenliği:** `RandomNumberGenerator` ile 6 haneli tek kullanımlık OTP, 180 saniye süre sınırı, 3 hatalı denemede oturum iptali ve eşzamanlı çift tüketimi önleyen atomik oturum kilidi.

---

## 5. JWT Bearer Kimlik Doğrulama ve Yetkilendirme

- **Gerçek İmzalı JWT:** `/api/banka/giris` ve `/api/personel/giris` uç noktaları sahte GUID yerine HMAC-SHA256 ile imzalanmış, süreli JWT Bearer token üretir (`role`, `musteriId` veya `personelId` claim'leri ile).
- **IDOR Koruması:** `/api/banka/*` uç noktaları yalnızca `Musteri` rolüne açıktır; işlem yapılan `musteriId` JWT claim'inden okunur veya token sahibiyle eşleşmediğinde `403 Forbidden` döner.
- **Personel Yetkilendirmesi:** `/api/personel/*` uç noktaları `GISE_PERSONELI` / `SUBE_MUDURU` yetkisi gerektirir; onay/ret uç noktaları yalnızca `SUBE_MUDURU` rolüne açıktır.
- **Maskelenmiş Kart Numaraları:** Okuma ve listeleme API'lerinde 16 haneli kart numaraları maskelenerek (`9999 **** **** 0004`) döndürülür.

---

## 6. Önceki Raporun Düzeltilmesi ve Güvenlik İyileştirme Matrisi (P0 / P1)

> **Düzeltme Notu:** Önceki aşamadan kalan QA ve güvenlik raporu, aşağıdaki kritik açıklar kod tabanında mevcutken gerçeğe aykırı biçimde `"100 / 100 — ÜRETİME HAZIR (0 Sızıntı)"` iddiasında bulunuyordu. İlgili yanıltıcı rapor kaldırılmış, tüm bulgular doğrulanarak aşağıdaki kapatma matrisine bağlanmıştır:

| Öncelik | Önceki Kritik Bulgu | Önceki Kod Konumu | Revizyon / Kapatma Önlemi |
| :---: | :--- | :--- | :--- |
| **P0** | Sahte JWT (`"zdes-jwt-" + Guid`) ve tüm `/api/banka/*`, `/api/personel/*`, `/api/sanalpos/iade` uç noktalarında kimlik doğrulama yokluğu | `ZDES.Web/Program.cs` | Gerçek imzalı HMAC-SHA256 JWT Bearer doğrulaması, rol politikaları (`Musteri`, `GISE_PERSONELI`, `SUBE_MUDURU`), JWT claim tabanlı IDOR engeli ve imzalı `iadeToken`/JWT ile korunan iade uç noktası. |
| **P0** | Açık wildcard CORS (`SetIsOriginAllowed(_ => true)` + `AllowCredentials()`) | `ZDES.Web/Program.cs` | Geliştirme kökenlerinin (`localhost:8081`, `localhost:8082`, `localhost:5000` vb.) yapılandırmadan açık izin listesiyle yönetilmesi. |
| **P0** | Sabit kodlanmış arka kapılar (personel `1001` için `123456`/`192837` atlaması, `9999000000000004` borç sıfırlama, `"123456"` / `"19*"` evrensel OTP) | `PersonelServisi.cs`, `SanalPosServisi.cs`, `Program.cs` | Tüm arka kapıların ve sihirli SQL TCKN takma adlarının tamamen kaldırılması; OTP simülasyon alanının yalnızca `Development` ortamında kontrollü sunulması. |
| **P0** | Kart basımında DB'ye rastgele CVV/SKT yazılıp istemciye sahte `"123"` / `"12/30"` dönülmesi | `PersonelServisi.cs`, `Program.cs`, `PersonelAnaForm.cs` | Kart basım metodunun gerçek üretilen tek kullanımlık CVV ve SKT bilgisini `KartBasimSonucu` modeliyle dönmesi ve şube ekranında/API'de bir kez gösterilmesi. |
| **P0** | Kredi kartı harcamalarının iadesinde kart borcu yerine vadesiz nakit bakiyeye iade (arbitraj açığı), çift iade ve 3DS yarış durumları | `SanalPosServisi.cs`, `MusteriServisi.cs`, `MakerCheckerServisi.cs` | İşlemlerde `E-TICARET_KK_HARCAMA` / `E-TICARET_BK_HARCAMA` ayrımı, orijinal ödeme aracına göre iade (`krediKartlari.borc` düşümü vs `musteriler.bakiye` artışı + uygun `108`/`300` defter kaydı), `UX_islemler_TekilIade` filtrelenmiş tekil indeksi, üye işyeri sahiplik + imzalı `iadeToken`/JWT kontrolü, `UPDLOCK` ve atomik 3DS tüketimi, `AND borc >= @tutar`. |
| **P0** | Sessiz `catch` bloklarının gerçek SQL hatalarını yutup sahte `demoState` başarısı dönmesi | `ZDES.Web/Program.cs` | `DemoMode:Enabled` yapılandırması açık değilse sessiz `demoState` düşüşünün kapatılması; gerçek hatalarda uygun HTTP 4xx/5xx yanıtı. |
| **P1** | Kriptografik olmayan `new Random()` kullanımı ve `SahteHash` timing savunmasının eksikliği (CWE-204) | `PersonelServisi.cs`, `MusteriServisi.cs`, `SanalPosServisi.cs` | `RandomNumberGenerator` CSPRNG kullanımı, sahte hash ile sabit zamanlı giriş yanıtı ve genel hata mesajı. |
| **P1** | `/api/sepet/hesapla` HTTP 400 JSON sözleşme uyuşmazlığı, client-side fiyat güveni ve hatalı KDV formülü (`* 0.20`) | `ZDES.Web/Program.cs`, `wwwroot/index.html` | Hem `{ kalemler: [...] }` hem `[...]` gövdesinin desteklenmesi, `3ds-baslat` içinde sunucu taraflı tutar doğrulaması, `* 0.20m / 1.20m` KDV dahil hesabı. |
| **P1** | Üçüncü taraf banka/mağaza markalarının kullanımı ve `System.Data.SqlClient` eski sürücüsü | Tüm katmanlar | **Enkasa** (Banka/Kart/Pay) ve **ZDES** (Web Mağaza) markalamasına tam geçiş ve `Microsoft.Data.SqlClient` göçü. |
