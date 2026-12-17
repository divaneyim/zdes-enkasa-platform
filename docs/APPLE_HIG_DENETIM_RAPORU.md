# Apple HIG Web UI Denetim ve İyileştirme Raporu — ZDES (`ZDES.Web`)

> **Referans Metodoloji:** `apple-hig-web-audit` (Apple Human Interface Guidelines web uyarlaması + WCAG 2.1 AA ilkeleri).  
> **Not:** Bu belge, **ZDES** web mağazası ve **Enkasa Pay** 3D Secure ödeme arayüzünün (`ZDES.Web/wwwroot/index.html`, `css/tokens.css`, `css/store.css`, `js/app.js`) başlangıç kaynak kodundaki kanıta dayalı denetim bulgularını ve uygulanan iyileştirme ölçütlerini içerir.

---

## 1. Kapsam ve yöntem

- **Denetlenen uygulama:** **ZDES** Web Teknoloji Mağazası ve **Enkasa Pay** 3D Secure 2.0 ödeme arayüzü (`E:\BankaVeEticaret\ZDES.Web`).
- **İncelenen dosyalar ve rotalar:**
  - `ZDES.Web/wwwroot/index.html` (ana vitrin `/`, kategori filtreleri, alışveriş çantası çekmecesi, ödeme görünümü, 3DS doğrulama modalı, sipariş onay ve geçmiş modalları)
  - `ZDES.Web/wwwroot/css/tokens.css` (tasarım belirteçleri)
  - `ZDES.Web/Program.cs` (katalog, `/urun/{id}` ve sepet API sözleşmeleri)
- **Tarayıcı önizlemesi ve sınırlamalar:** Bu denetim raporu statik kaynak kod, CSS değerleri, renk kontrast matematiği (WCAG 2.1 göreceli parlaklık formülü) ve API sözleşme incelemesine dayanmaktadır. Canlı HTTP ve tarayıcı kontrolleri son doğrulama kapısında yürütülür.

---

## 2. Özet

Başlangıç kod tabanında **Apple HIG** ve **WCAG 2.1 AA** açısından doğrulanmış toplam **11 bulgu** tespit edilmiştir:
- **`P1` (Kullanılabilirliği, erişilebilirliği veya temel akışı engelleyen):** 6 bulgu (`HIG-01` – `HIG-06`)
- **`P2` (Anlamlı tutarsızlık veya etkileşim/erişilebilirlik eksiği):** 4 bulgu (`HIG-07` – `HIG-10`)
- **`P3` (Görsel/veri cilası):** 1 bulgu (`HIG-11`)

---

## 3. Bulgular

### `HIG-01` — Yetersiz ikincil metin ve karanlık hero aksiyon kontrastı (`P1`)
- **Durum:** `Doğrulandı`
- **Konum:** `ZDES.Web/wwwroot/index.html` (başlangıç `:root` değişkenleri, `.product-description`, `.input-label`, `.tx-info-label`, `.receipt-row`, `.btn-apple-ghost`)
- **Kanıt:**
  - `#86868b` renginin `#ffffff` zemin üzerindeki kontrast oranı **3.62:1**; `#fbfbfd` zemin üzerindeki kontrast oranı **3.51:1** olarak hesaplanmıştır (WCAG 2.1 AA normal metin eşiği olan `4.5:1`'in altındadır).
  - `#0071e3` buton metninin `#000000` hero zemini üzerindeki kontrast oranı **4.47:1** ile `4.5:1` eşiğinin altında kalmıştır.
- **Etki:** Düşük görme keskinliğine sahip kullanıcılar ve parlak gün ışığında mobil ekran kullanan müşteriler ürün açıklamalarını, form etiketlerini ve dekont özet satırlarını okumakta zorlanır.
- **Öneri:** İkincil metin tonunu `#59595e` (`#ffffff` üzerinde `6.96:1`) veya `tokens.css` içindeki `--color-text-muted` değerine çekmek; koyu hero zemininde ikincil aksiyon metnini `#2997ff` (`6.44:1`) kontrastına taşımak.
- **Doğrulama yöntemi:** CSS renk değerleri üzerinden WCAG kontrast oranı kontrolü ve masaüstü/mobil görünümde görsel kontrol.

### `HIG-02` — 44×44 px minimum dokunma hedefi ihlalleri (`P1`)
- **Durum:** `Doğrulandı`
- **Konum:** `ZDES.Web/wwwroot/index.html` (`.color-swatch`, `.bag-close-btn`, `.qty-btn`, navigasyon bağlantıları)
- **Kanıt:**
  - `.color-swatch`: `width: 22px; height: 22px;` ve `<div>` öğesi olarak tanımlı.
  - `.bag-close-btn`: `width: 32px; height: 32px;`.
  - `.qty-btn` (`padding: 2px 6px`) ve üst navigasyon bağlantıları `44×44 px` dokunma alanını karşılamıyor.
- **Etki:** Dokunmatik cihazlarda renk seçimi, sepet miktarı güncelleme ve modal kapatma işlemlerinde yanlış dokunma ve frustrasyon oluşur.
- **Öneri:** Tüm etkileşimli buton, kapatma düğmesi, adet artır/azalt düğmesi, navigasyon linki ve renk seçici kapsayıcılarının en az `min-width: 44px; min-height: 44px` dokunma alanına kavuşturulması ve `<div>` yerine semantik `<button>` kullanılması.
- **Doğrulama yöntemi:** CSS kuralları ve tarayıcı DevTools `getBoundingClientRect()` ölçümüyle tüm etkileşimli kontrollerin `>= 44×44 px` olduğunun doğrulanması.

### `HIG-03` — Ürün detay sayfası (`/urun/{id}`) ve derin bağlantı (deep-link) eksikliği (`P1`)
- **Durum:** `Doğrulandı`
- **Konum:** `ZDES.Web/wwwroot/index.html` (`renderProducts`, navbar bağlantıları) ve `ZDES.Web/Program.cs`
- **Kanıt:** Başlangıç sürümünde ne `GET /api/urunler/{id}` ne de `/urun/{id}` görünümü/rotası mevcuttur. Ürün görselleri (`<img>`) ve başlıkları (`<h3>`) tıklanabilir bağlantı değildir; tüm ürünler yalnızca ana grid içinde düz kart olarak listelenir.
- **Etki:** Müşteriler bir ürünün detaylı teknik özelliklerini, taksit tablosunu ve büyük stüdyo görselini ayrı bir sayfada inceleyemez veya ürün bağlantısını paylaşamaz.
- **Öneri:** History API (`pushState` / `popstate` + sunucu SPA fallback `/urun/{id}`) ile çalışan tam kapsamlı `/urun/{id}` ürün detay görünümü ve `<a href="/urun/...">` ürün bağlantıları eklemek.
- **Doğrulama yöntemi:** `/urun/zphone-16-pro` adresine doğrudan istek atıldığında `200 OK` HTML döndüğünü ve karttan detaya geçişin URL'yi güncellediğini doğrulamak.

### `HIG-04` — Kırık üst navigasyon kategori bağlantıları ve görsel durum senkronizasyonu eksikliği (`P1`)
- **Durum:** `Doğrulandı`
- **Konum:** `ZDES.Web/wwwroot/index.html` (navigasyon bağlantıları, `filterCategory`)
- **Kanıt:** Başlangıç sürümünde kategori `<a>` etiketlerinin `href` niteliği yoktur; `onclick="filterCategory('Bilgisayar')"` çağrısı ikinci parametre olan `element` bilgisini geçirmediği için `.category-pill.active` sınıfı güncellenmez ve sayfa `#store` bölümüne kaydırılmaz.
- **Etki:** Üst menüden kategori seçen kullanıcı görsel geri bildirim alamaz, klavye ile `Tab` odağı/yeni sekmede açma çalışmaz.
- **Öneri:** Tüm navigasyon bağlantılarına geçerli `href="/#store"` eklemek, `filterCategory` içinde kategori adına göre `.category-pill.active` ve nav aktif durumunu senkronize etmek ve `#store` bölümüne yumuşak kaydırma (`scrollIntoView`) uygulamak.
- **Doğrulama yöntemi:** Klavye `Tab` gezinmesi ve üst menüden kategori tıklamasında `.category-pill.active` değişiminin gözlenmesi.

### `HIG-05` — Sepet API HTTP 400 sözleşme hatası ve yanıltıcı `"Hemen Al"` akışı (`P1`)
- **Durum:** `Doğrulandı`
- **Konum:** `ZDES.Web/wwwroot/index.html` (`renderBagItems`, `directBuy`, `openCheckoutView`) ve `ZDES.Web/Program.cs` (`/api/sepet/hesapla`)
- **Kanıt:**
  - İstemci `/api/sepet/hesapla` uç noktasına `{ kalemler: [...] }` nesnesi gönderirken sunucu bare `List<SepetKalemi>` beklediğinden istek `400 Bad Request` ile başarısız olup istemci fallback hesabına (`araToplam * 0.20`) düşmektedir.
  - `directBuy()` mevcut sepetin üzerine ekleyip tüm sepeti ödemeye açmakta; `openCheckoutView()` ise kullanıcının formunu sabit test kartıyla (`9999000000000004`) zorla doldurmaktadır.
- **Etki:** KDV ve sepet tutarı sunucuyla tutarsızlaşır; tek ürün hızlı satın almak isteyen kullanıcı farkında olmadan sepetteki diğer ürünleri de satın alabilir.
- **Öneri:** API sözleşmesini her iki gövde formatını destekleyecek şekilde düzeltmek, kapasite seçiminin birim fiyatı canlı güncellemesini sağlamak, `"Hemen Al"` akışını mevcut sepeti bozmadan izole ekspres ödeme olarak çalıştırmak ve test kartı doldurmayı açık bir `"Demo Kart Bilgisi Doldur"` aksiyonuna bırakmak.
- **Doğrulama yöntemi:** `POST /api/sepet/hesapla` çağrısının `200 OK` ve doğru `0.20 / 1.20` KDV değerini döndürmesi.

### `HIG-06` — Modal erişilebilirliği, form etiket bağları ve klavye/odak yönetimi eksikliği (`P1`)
- **Durum:** `Doğrulandı`
- **Konum:** `ZDES.Web/wwwroot/index.html` (`#bagDrawerOverlay`, `#checkoutViewOverlay`, `#modal3DS`, `#orderSuccessModal`, `#ordersModal`, `.input-group`)
- **Kanıt:**
  - Hiçbir modal/çekmecede `role="dialog"`, `aria-modal="true"`, `Escape` tuşu ile kapatma, odak yakalama (focus trap) veya kapanışta odağı tetikleyen öğeye iade etme mekanizması yoktur.
  - `.input-label` etiketlerinde `for="..."` niteliği bulunmamaktadır.
- **Etki:** Ekran okuyucu ve yalnızca klavye kullanan kullanıcılar modal dışına taşan odak veya anonim alanlarla karşılaşır.
- **Öneri:** Her modal ve çekmeceye `role="dialog"`, `aria-modal="true"`, `aria-labelledby`, `Escape` kapatma, odak yönetimi ve tüm `<label>` öğelerine `for="<inputId>"` eklemek.
- **Doğrulama yöntemi:** Klavye ile `Tab` / `Shift+Tab` / `Escape` testi ve DOM nitelik denetimi.

### `HIG-07` — Ham `innerHTML` şablonları ile XSS riski (`P2`)
- **Durum:** `Doğrulandı`
- **Konum:** `ZDES.Web/wwwroot/index.html` (`renderProducts`, `renderBagItems`, `renderCheckoutSummary`, sipariş listesi)
- **Kanıt:** Ürün ve sipariş alanları kaçış fonksiyonu (`escapeHtml`) olmadan doğrudan şablon dizgileriyle `innerHTML`'e yazılmaktadır.
- **Öneri:** Tüm dinamik metin interpolasyonlarını güvenli `escapeHtml(...)` veya `textContent` ile sarmalamak.
- **Doğrulama yöntemi:** Özel HTML karakterleri içeren metinlerde DOM enjeksiyonu oluşmadığının kontrolü.

### `HIG-08` — Dış görsel bağımlılığı, yanlış ürün görseli ve renk değişiminde görsel güncellenmemesi (`P2`)
- **Durum:** `Doğrulandı`
- **Konum:** `ZDES.Web/wwwroot/index.html` (`loadProducts`, `onSelectColor`, `.product-image`)
- **Kanıt:** Başlangıçta tüm görseller harici stok fotoğraf bağlantılarına bağımlıdır; akıllı saat kartında analog saat fotoğrafı kullanılmaktadır; `.product-image` `object-fit: cover` ile donanımı kırpar; `onSelectColor()` yalnızca renk adını günceller, görseli değiştirmez.
- **Öneri:** Tüm ürünler ve renk varyantları için yerel yüksek kaliteli vektör SVG varlıkları (`/images/products/z*.svg`) kullanmak, `object-fit: contain` uygulamak ve renk seçiminde görseli canlı değiştirmek.
- **Doğrulama yöntemi:** 12 ürün/renk SVG dosyasının `200 OK` döndüğünün ve renk seçiminde `img.src` değişiminin doğrulanması.

### `HIG-09` — Tasarım belirteçlerinin (`tokens.css`) kullanılmaması ve üçüncü taraf marka sızıntısı (`P2`)
- **Durum:** `Doğrulandı`
- **Konum:** `ZDES.Web/wwwroot/index.html` ve `ZDES.Web/wwwroot/css/tokens.css`
- **Kanıt:** Başlangıç `index.html` dosyası `/css/tokens.css` dosyasını bağlamasına karşın tek bir `--color-*` değişkeni tüketmemekte; yerel `:root` bloğunda üçüncü taraf banka/mağaza renk ve marka metinlerini sabit kodlamaktadır.
- **Öneri:** Arayüzü `tokens.css` renk, tipografi ve boşluk belirteçleriyle **ZDES** (mağaza) ve **Enkasa / Enkasa Pay** (banka & 3DS POS) kimliğine bağlamak ve üçüncü taraf marka/logo varlıklarını tamamen kaldırmak.
- **Doğrulama yöntemi:** Kod tabanında üçüncü taraf marka adı veya logosu kalmadığının metin taraması ile doğrulanması.

### `HIG-10` — `prefers-reduced-motion` desteği eksikliği (`P2`)
- **Durum:** `Doğrulandı`
- **Konum:** `ZDES.Web/wwwroot/index.html` (CSS geçişleri ve `@keyframes`)
- **Kanıt:** CSS içinde `@media (prefers-reduced-motion: reduce)` kuralı bulunmamaktadır.
- **Öneri:** Hareket hassasiyeti olan kullanıcılar için animasyon ve geçiş sürelerini sıfıra yakınlaştıran `@media (prefers-reduced-motion: reduce)` kuralı eklemek.
- **Doğrulama yöntemi:** CSS medya sorgusu varlığı ve tarayıcı emülasyonu.

### `HIG-11` — Taksit beyanları ve kapasite fiyat farkı tutarsızlığı (`P3`)
- **Durum:** `Doğrulandı`
- **Konum:** `ZDES.Web/wwwroot/index.html` (banner, ürün kartı, ödeme taksit seçici)
- **Kanıt:** Ribbon `"9 aya varan taksit"`, kart alt metni `"12 Ay Taksit"` yazarken ödeme adımı `1, 3, 6, 9` taksit sunmakta; seçilen taksit sayısı `3ds-baslat` isteğine gönderilmemekte ve kapasite seçimi fiyatı değiştirmemektedir.
- **Öneri:** Taksit seçeneklerini tüm alanlarda `1, 3, 6, 9` olarak hizalamak, `taksitSayisi` alanını API'ye iletmek ve kapasite fiyat farklarını canlı yansıtmak.
- **Doğrulama yöntemi:** Farklı kapasite seçimlerinde fiyatın güncellendiğinin ve ödeme isteğinde `taksitSayisi` taşındığının kontrolü.

---

## 4. Tasarım sistemi tutarlılığı

- **Mevcut `tokens.css` belirteçleri:**
  - Zemin/Yüzey: `--color-bg: #ffffff`, `--color-surface: #f8fafc`
  - Metin: `--color-text: #0f172a`, `--color-text-muted: #59595e`
  - Marka vurguları: **ZDES** (`--color-accent: #3730a3`, `--color-accent-hover: #312e81`), **Enkasa** (`--color-bank-primary: #065f46`, `--color-bank-primary-text: #047857`)
  - Dokunma alanı ve köşe yarıçapı: `--touch-target-min: 44px`, `--radius-lg: 18px`, `--radius-sheet: 24px`, `--radius-pill: 9999px`
  - Tipografi ölçeği: `--text-xs: 12px`, `--text-sm: 14px`, `--text-base: 16px`, `--text-lg: 21px`, `--text-xl: 28px`, `--text-display: 40px`
- **Uyumsuzluk özeti:** Başlangıç `index.html` dosyası `tokens.css` içindeki hiçbir token'ı tüketmeyip üçüncü taraf tema değişkenleriyle çakışan bir stil katmanı kurmuştur; revizyonda CSS modülerleştirilerek (`css/tokens.css` + `css/store.css`) tek kaynaklı token kullanımı sağlanmıştır.

---

## 5. Önerilen düzeltme sırası

1. **Görsel ve erişilebilirlik temel düzeltmeleri (davranışı bozmadan):** Kontrast tokenlarını düzeltme (`HIG-01`), `44×44 px` dokunma hedefleri (`HIG-02`), `tokens.css` bağlama ve **ZDES / Enkasa** marka temizliği (`HIG-09`), `prefers-reduced-motion` (`HIG-10`).
2. **Erişilebilirlik ve güvenlik kabuğu:** `role="dialog"` / `aria-modal` / `Escape` / focus trap / `<label for>` (`HIG-06`) ve `escapeHtml` (`HIG-07`).
3. **Mağaza bilgi mimarisi ve akış düzeltmeleri:** `/urun/{id}` detay sayfası (`HIG-03`), yerel renk varyantlı `z*.svg` görseller (`HIG-08`), kategori navigasyon senkronizasyonu (`HIG-04`), API `/api/sepet/hesapla` + ekspres `"Hemen Al"` + kapasite/taksit uyumu (`HIG-05`, `HIG-11`).

---

## 6. Kontroller ve eksikler

- **Bu belge kapsamında yürütülen kontroller:** `ZDES.Web/wwwroot/index.html`, `ZDES.Web/wwwroot/css/tokens.css` ve `ZDES.Web/Program.cs` kaynak kodu incelemesi; hex kontrast oranı doğrulamaları.
- **Bu belge kapsamında yürütülmemiş kontroller:** Canlı tarayıcı render testi (`375px`, `768px`, `1280px` viewport ekran görüntüsü), klavye fokus sırası deneyi ve HTTP uçtan uca doğrulama (bunlar bağımsız doğrulama kapısında yürütülür).

---

## 7. Değişiklik özeti

Bu denetim belgesi `docs/` altında dokümantasyon çıktısı olarak üretilmiştir; ön yüz ve backend kaynak kodlarındaki düzeltmeler ilgili uygulama sorumluları tarafından ayrı dosya sahipliği altında yürütülmektedir.
