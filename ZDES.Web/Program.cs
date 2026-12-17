using System.IO;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using ZDES.Core.Dogrulama;
using ZDES.Core.Guvenlik;
using ZDES.Core.Hatalar;
using ZDES.Core.Modeller;
using ZDES.Core.Servisler;
using ZDES.Core.Veri;
using ZDES.Web.Modeller;

// WebRoot (wwwroot) dizinini çözümle
string currentDir = Directory.GetCurrentDirectory();
string webRoot = Path.Combine(currentDir, "ZDES.Web", "wwwroot");
if (!Directory.Exists(webRoot))
    webRoot = Path.Combine(currentDir, "wwwroot");
if (!Directory.Exists(webRoot))
    webRoot = Path.Combine(AppContext.BaseDirectory, "wwwroot");

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    WebRootPath = webRoot
});

// ==============================================================================
// 0. GÜVENLİK YAPILANDIRMASI (JWT, CORS, DEMO MODU)
// ==============================================================================
string jwtSecret = Environment.GetEnvironmentVariable("ENKASA_JWT_SECRET")
    ?? builder.Configuration["Jwt:SecretKey"]
    ?? string.Empty;

if (string.IsNullOrWhiteSpace(jwtSecret) || jwtSecret.Length < 32)
{
    if (builder.Environment.IsDevelopment())
    {
        jwtSecret = "Enkasa-Local-Dev-Jwt-Signing-Key-2026-Minimum-32-Chars!";
    }
    else
    {
        // Üretim ortamında env var verilmediyse sabit/zayıf anahtar yerine oturuma özel 256-bit CSPRNG anahtar üret
        byte[] rndKey = new byte[32];
        System.Security.Cryptography.RandomNumberGenerator.Fill(rndKey);
        jwtSecret = Convert.ToBase64String(rndKey);
    }
}

string jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "Enkasa";
string jwtAudience = builder.Configuration["Jwt:Audience"] ?? "EnkasaClients";
int jwtMinutes = builder.Configuration.GetValue<int?>("Jwt:ExpirationMinutes") ?? 120;
bool demoModeEnabled = builder.Configuration.GetValue<bool>("DemoMode:Enabled");
string magazaHesapNo = builder.Configuration["EnkasaPay:MerchantHesapNo"] ?? "900001";
string merchantApiKey = Environment.GetEnvironmentVariable("ENKASAPAY_MERCHANT_API_KEY")
    ?? builder.Configuration["EnkasaPay:MerchantApiKey"]
    ?? string.Empty;

var jwtServisi = new JwtTokenServisi(jwtSecret, jwtIssuer, jwtAudience, jwtMinutes);
builder.Services.AddSingleton(jwtServisi);

builder.Services.AddSingleton<ISanalPosServisi, SanalPosServisi>();
builder.Services.AddSingleton<IDefterServisi, DefterServisi>();
builder.Services.AddSingleton<IMusteriServisi, MusteriServisi>();
builder.Services.AddSingleton<IPersonelServisi, PersonelServisi>();
builder.Services.AddSingleton<IMakerCheckerServisi, MakerCheckerServisi>();

// Gerçek HMAC-SHA256 JWT Bearer kimlik doğrulama ve rol bazlı yetkilendirme
builder.Services
    .AddAuthentication("EnkasaJwt")
    .AddScheme<AuthenticationSchemeOptions, EnkasaJwtAuthenticationHandler>("EnkasaJwt", null);

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("MusteriPolicy", p => p.RequireRole("Musteri"));
    options.AddPolicy("PersonelPolicy", p => p.RequireRole("GISE_PERSONELI", "SUBE_MUDURU"));
    options.AddPolicy("SubeMuduruPolicy", p => p.RequireRole("SUBE_MUDURU"));
});

// Kısıtlı CORS: yalnızca yapılandırmada izin verilen origin'ler (wildcard yasak)
string[] allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? new[]
    {
        "http://localhost:5000",
        "https://localhost:5001",
        "http://127.0.0.1:5000",
        "http://localhost:8081",
        "http://localhost:8082",
        "http://127.0.0.1:8081",
        "http://127.0.0.1:8082"
    };

builder.Services.AddCors(options =>
{
    options.AddPolicy("EnkasaCors", policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
});

var app = builder.Build();

app.UseCors("EnkasaCors");
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();

// ==============================================================================
// 1. ZDES TEKNOLOJİ ÜRÜN KATALOĞU (PAYLAŞILAN SÖZLEŞME — YEREL SVG GÖRSELLERİ)
// ==============================================================================
var urunler = new List<UrunTanimi>
{
    new UrunTanimi
    {
        Id = "zphone-16-pro",
        Ad = "ZPhone 16 Pro",
        Kategori = "Telefon",
        BirimFiyat = 75999.00m,
        ResimUrl = "/images/products/zphone-16-pro-col.svg",
        Aciklama = "5. sınıf titanyum kasa. 3nm yüksek performans işlemci. Profesyonel üçlü kamera sistemi.",
        DetayAciklama = "ZPhone 16 Pro; havacılık sınıfı 5. derece titanyum gövde, 120 Hz uyarlanabilir ProMotion OLED ekran, 5x optik zoom destekli 48 MP üçlü kamera sistemi ve tüm gün süren pil ömrüyle profesyonel mobil deneyim sunar.",
        Renkler = new List<string> { "Çöl Titanyum", "Doğal Titanyum", "Beyaz", "Siyah" },
        Kapasiteler = new List<string> { "128 GB", "256 GB", "512 GB", "1 TB" },
        RenkGorselleri = new Dictionary<string, string>
        {
            ["Çöl Titanyum"] = "/images/products/zphone-16-pro-col.svg",
            ["Doğal Titanyum"] = "/images/products/zphone-16-pro-dogal.svg",
            ["Beyaz"] = "/images/products/zphone-16-pro-beyaz.svg",
            ["Siyah"] = "/images/products/zphone-16-pro-siyah.svg"
        },
        KapasiteFiyatFarki = new Dictionary<string, decimal>
        {
            ["128 GB"] = 0m,
            ["256 GB"] = 5000m,
            ["512 GB"] = 12000m,
            ["1 TB"] = 22000m
        },
        TeknikOzellikler = new Dictionary<string, string>
        {
            ["Ekran"] = "6.3 inç Super Retina OLED, 120 Hz ProMotion",
            ["İşlemci"] = "ZSilicon A18 Pro (3nm, 6 çekirdek)",
            ["Kamera"] = "48 MP Ana + 48 MP Ultra Geniş + 12 MP 5x Telefoto",
            ["Gövde"] = "5. Sınıf Titanyum, IP68 Su ve Toz Dayanıklılığı",
            ["Bağlantı"] = "5G, Wi-Fi 7, USB-C (10 Gbps)"
        },
        StokAdedi = 24
    },
    new UrunTanimi
    {
        Id = "zbook-pro-14",
        Ad = "ZBook Pro 14 inç",
        Kategori = "Bilgisayar",
        BirimFiyat = 84999.00m,
        ResimUrl = "/images/products/zbook-pro-14-uzay.svg",
        Aciklama = "14 çekirdekli yeni nesil mimari. Liquid XDR 120 Hz ekran. 24 saate kadar pil ömrü.",
        DetayAciklama = "ZBook Pro 14 inç; ağır yazılım derlemeleri, 4K kurgu ve yapay zekâ iş yükleri için tasarlanmış 14 çekirdekli işlemci, 1600 nit pik parlaklığa sahip Liquid XDR ekran ve sessiz termal mimariyi bir araya getirir.",
        Renkler = new List<string> { "Uzay Grisi", "Gümüş" },
        Kapasiteler = new List<string> { "512 GB SSD", "1 TB SSD", "2 TB SSD" },
        RenkGorselleri = new Dictionary<string, string>
        {
            ["Uzay Grisi"] = "/images/products/zbook-pro-14-uzay.svg",
            ["Gümüş"] = "/images/products/zbook-pro-14-gumus.svg"
        },
        KapasiteFiyatFarki = new Dictionary<string, decimal>
        {
            ["512 GB SSD"] = 0m,
            ["1 TB SSD"] = 10000m,
            ["2 TB SSD"] = 24000m
        },
        TeknikOzellikler = new Dictionary<string, string>
        {
            ["Ekran"] = "14.2 inç Liquid XDR Mini-LED, 3024×1964, 120 Hz",
            ["İşlemci"] = "ZSilicon M4 Pro (14 Çekirdek CPU / 20 Çekirdek GPU)",
            ["Bellek"] = "24 GB Birleşik Bellek",
            ["Pil Ömrü"] = "24 saate kadar video oynatma, 96W USB-C hızlı şarj",
            ["Portlar"] = "3× Thunderbolt 5, HDMI 2.1, SDXC, MagCharge"
        },
        StokAdedi = 14
    },
    new UrunTanimi
    {
        Id = "zpad-ultra-11",
        Ad = "ZPad Ultra 11 inç",
        Kategori = "Tablet",
        BirimFiyat = 45999.00m,
        ResimUrl = "/images/products/zpad-ultra-11-uzay.svg",
        Aciklama = "Tandem OLED ultra parlak ekran. 5.1 mm ultra ince alüminyum gövde. Yeni nesil çip.",
        DetayAciklama = "ZPad Ultra 11 inç; çift katmanlı Tandem OLED ekranıyla gerçek siyahlar ve stüdyo düzeyinde renk doğruluğu sunar. Manyetik kalem ve klavye desteğiyle her yerde üretkenlik sağlar.",
        Renkler = new List<string> { "Uzay Grisi", "Gümüş" },
        Kapasiteler = new List<string> { "256 GB", "512 GB", "1 TB" },
        RenkGorselleri = new Dictionary<string, string>
        {
            ["Uzay Grisi"] = "/images/products/zpad-ultra-11-uzay.svg",
            ["Gümüş"] = "/images/products/zpad-ultra-11-gumus.svg"
        },
        KapasiteFiyatFarki = new Dictionary<string, decimal>
        {
            ["256 GB"] = 0m,
            ["512 GB"] = 8000m,
            ["1 TB"] = 18000m
        },
        TeknikOzellikler = new Dictionary<string, string>
        {
            ["Ekran"] = "11 inç Tandem OLED, 120 Hz, 1600 nit HDR",
            ["İşlemci"] = "ZSilicon M4 (10 Çekirdek CPU + NPU)",
            ["Kalınlık"] = "5.1 mm ultra ince gövde, 444 g",
            ["Kamera"] = "12 MP Geniş + LiDAR Tarayıcı + 12 MP Yatay Ön Kamera",
            ["Ses"] = "4 hoparlörlü uzamsal ses sistemi"
        },
        StokAdedi = 19
    },
    new UrunTanimi
    {
        Id = "zwatch-ultra-2",
        Ad = "ZWatch Ultra Titanyum",
        Kategori = "Saat",
        BirimFiyat = 42999.00m,
        ResimUrl = "/images/products/zwatch-ultra-2-siyah.svg",
        Aciklama = "49 mm korozyona dayanıklı titanyum gövde. 3000 nit parlaklık. Çift frekans GPS.",
        DetayAciklama = "ZWatch Ultra Titanyum; ekstrem doğa sporları, dalış ve günlük sağlık takibi için üretilmiş 49 mm titanyum kasaya, safir ön cama, 72 saate kadar uzanan pil ömrüne ve hassas çift frekans GPS'e sahiptir.",
        Renkler = new List<string> { "Siyah Titanyum", "Doğal Titanyum" },
        Kapasiteler = new List<string> { "GPS + Cellular 49 mm" },
        RenkGorselleri = new Dictionary<string, string>
        {
            ["Siyah Titanyum"] = "/images/products/zwatch-ultra-2-siyah.svg",
            ["Doğal Titanyum"] = "/images/products/zwatch-ultra-2-dogal.svg"
        },
        KapasiteFiyatFarki = new Dictionary<string, decimal>
        {
            ["GPS + Cellular 49 mm"] = 0m
        },
        TeknikOzellikler = new Dictionary<string, string>
        {
            ["Kasa"] = "49 mm Titanyum, Düz Safir Kristal Cam",
            ["Ekran"] = "Hep Açık LTPO OLED, 3000 nit maksimum parlaklık",
            ["Dayanıklılık"] = "EN13319 100 m suya dayanıklılık, 40 m dalış desteği",
            ["Sensörler"] = "EKG, Kandaki Oksijen, Derinlik & Su Sıcaklığı Ölçer",
            ["Pil"] = "36 saat normal, 72 saat düşük güç modu"
        },
        StokAdedi = 16
    },
    new UrunTanimi
    {
        Id = "zpods-pro-2",
        Ad = "ZPods Pro (USB-C)",
        Kategori = "Ses",
        BirimFiyat = 10999.00m,
        ResimUrl = "/images/products/zpods-pro-2-beyaz.svg",
        Aciklama = "Aktif Gürültü Engelleme, Adaptif Ses ve Şeffaf Mod. USB-C hızlı şarj kutusu.",
        DetayAciklama = "ZPods Pro (USB-C); 2 kat daha güçlü Aktif Gürültü Engelleme, kafa hareketlerini izleyen kişiselleştirilmiş uzamsal ses ve IP54 toz/ter dayanıklılığıyla kristal netliğinde dinleme deneyimi sunar.",
        Renkler = new List<string> { "Beyaz", "Grafit" },
        Kapasiteler = new List<string> { "Standart" },
        RenkGorselleri = new Dictionary<string, string>
        {
            ["Beyaz"] = "/images/products/zpods-pro-2-beyaz.svg",
            ["Grafit"] = "/images/products/zpods-pro-2-grafit.svg"
        },
        KapasiteFiyatFarki = new Dictionary<string, decimal>
        {
            ["Standart"] = 0m
        },
        TeknikOzellikler = new Dictionary<string, string>
        {
            ["Ses Çipi"] = "ZAudio H2 kulaklık çipi, düşük gecikmeli akustik",
            ["Gürültü Kontrolü"] = "Aktif Gürültü Engelleme + Adaptif Şeffaf Mod",
            ["Pil Ömrü"] = "6 saat tek şarj, kutu ile 30 saate kadar dinleme",
            ["Şarj Kutusu"] = "USB-C + kablosuz şarj, dahili bulucu hoparlör",
            ["Dayanıklılık"] = "IP54 toz, ter ve suya dayanıklılık"
        },
        StokAdedi = 42
    }
};

// Eski ürün kimlikleri için geriye dönük uyumlu alias haritası
var eskiUrunAliaslari = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
{
    ["denkphone-16-pro"] = "zphone-16-pro",
    ["denkbook-pro-14"] = "zbook-pro-14",
    ["denkpad-ultra-11"] = "zpad-ultra-11",
    ["denkwatch-ultra-2"] = "zwatch-ultra-2",
    ["denkpods-pro-2"] = "zpods-pro-2",
    ["iphone-16-pro"] = "zphone-16-pro",
    ["macbook-pro-14"] = "zbook-pro-14",
    ["ipad-pro-11"] = "zpad-ultra-11",
    ["apple-watch-ultra-2"] = "zwatch-ultra-2",
    ["airpods-pro-2"] = "zpods-pro-2"
};

UrunTanimi? UrunBul(string? id)
{
    if (string.IsNullOrWhiteSpace(id)) return null;
    string temiz = id.Trim();
    if (eskiUrunAliaslari.TryGetValue(temiz, out string? yeniId))
        temiz = yeniId;
    return urunler.FirstOrDefault(u => u.Id.Equals(temiz, StringComparison.OrdinalIgnoreCase));
}

SepetHesaplamaSonucu SepetiHesapla(IEnumerable<SepetKalemi>? kalemler, out string? hataMesaji)
{
    hataMesaji = null;
    if (kalemler == null)
        return new SepetHesaplamaSonucu();

    decimal netToplam = 0m;
    var detaylar = new List<SepetKalemiDetayi>();

    foreach (var k in kalemler)
    {
        if (k == null || k.Adet <= 0)
            continue;

        var urun = UrunBul(k.UrunId);
        if (urun == null)
        {
            hataMesaji = $"Geçersiz ürün kimliği: {k.UrunId}";
            return new SepetHesaplamaSonucu();
        }

        string seciliKapasite = !string.IsNullOrWhiteSpace(k.SeciliKapasite)
            ? k.SeciliKapasite!.Trim()
            : urun.Kapasiteler.FirstOrDefault() ?? string.Empty;

        decimal kapasiteFarki = 0m;
        if (!string.IsNullOrEmpty(seciliKapasite))
        {
            if (urun.KapasiteFiyatFarki.TryGetValue(seciliKapasite, out decimal fark))
            {
                kapasiteFarki = fark;
            }
            else if (urun.KapasiteFiyatFarki.Count > 0)
            {
                hataMesaji = $"Geçersiz kapasite seçeneği: {seciliKapasite}";
                return new SepetHesaplamaSonucu();
            }
        }

        string seciliRenk = !string.IsNullOrWhiteSpace(k.SeciliRenk)
            ? k.SeciliRenk!.Trim()
            : urun.Renkler.FirstOrDefault() ?? string.Empty;

        decimal birimFiyat = urun.BirimFiyat + kapasiteFarki;
        decimal kalemToplami = birimFiyat * k.Adet;
        netToplam += kalemToplami;

        detaylar.Add(new SepetKalemiDetayi
        {
            UrunId = urun.Id,
            UrunAdi = urun.Ad,
            Adet = k.Adet,
            BirimFiyat = birimFiyat,
            ToplamFiyat = kalemToplami,
            SeciliRenk = seciliRenk,
            SeciliKapasite = seciliKapasite
        });
    }

    // %20 KDV Dahil doğru vergi ayrıştırması: KDV = NetToplam * 0.20 / 1.20, Matrah = NetToplam - KDV
    decimal kdvTutari = Math.Round(netToplam * 0.20m / 1.20m, 2, MidpointRounding.AwayFromZero);
    decimal araToplam = netToplam - kdvTutari;

    return new SepetHesaplamaSonucu
    {
        AraToplam = araToplam,
        KdvTutari = kdvTutari,
        KargoUcreti = 0.00m,
        NetToplam = netToplam,
        Kalemler = detaylar
    };
}

// In-Memory Demo State YALNIZCA DemoMode:Enabled == true olduğunda kullanılır (varsayılan: false)
var demoState = new DemoBankaState();

static long? GetClaimLong(ClaimsPrincipal user, string claimType)
{
    string? raw = user.FindFirst(claimType)?.Value;
    return long.TryParse(raw, out long val) ? val : null;
}

// ==============================================================================
// 2. ZDES KATALOG, SEPET VE SANAL POS (ENKASA PAY 3D SECURE) ENDPOINT'LERİ
// ==============================================================================

// 2.1. Ürün Kataloğu
app.MapGet("/api/urunler", (string? kategori) =>
{
    if (string.IsNullOrWhiteSpace(kategori) || kategori.Equals("Tümü", StringComparison.OrdinalIgnoreCase))
        return Results.Ok(urunler);

    var filtrelenmis = urunler
        .Where(u => u.Kategori.Equals(kategori.Trim(), StringComparison.OrdinalIgnoreCase))
        .ToList();
    return Results.Ok(filtrelenmis);
});

// 2.2. Tekil Ürün Detayı (eski alias'ları da destekler)
app.MapGet("/api/urunler/{id}", (string id) =>
{
    var urun = UrunBul(id);
    if (urun == null)
        return Results.NotFound(new { mesaj = "Ürün bulunamadı." });

    return Results.Ok(urun);
});

// 2.3. Sunucu Doğrulamalı Sepet Hesabı — hem { "kalemler": [...] } hem [...] dizisi kabul eder
app.MapPost("/api/sepet/hesapla", (JsonElement body) =>
{
    var jsonOpts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
    List<SepetKalemi>? kalemler = null;

    try
    {
        if (body.ValueKind == JsonValueKind.Array)
        {
            kalemler = JsonSerializer.Deserialize<List<SepetKalemi>>(body.GetRawText(), jsonOpts);
        }
        else if (body.ValueKind == JsonValueKind.Object)
        {
            if (body.TryGetProperty("kalemler", out var kProp) || body.TryGetProperty("Kalemler", out kProp))
            {
                kalemler = JsonSerializer.Deserialize<List<SepetKalemi>>(kProp.GetRawText(), jsonOpts);
            }
        }
    }
    catch
    {
        return Results.BadRequest(new { mesaj = "Geçersiz sepet JSON biçimi." });
    }

    if (kalemler == null || kalemler.Count == 0)
        return Results.Ok(new SepetHesaplamaSonucu());

    var sonuc = SepetiHesapla(kalemler, out string? hata);
    if (!string.IsNullOrEmpty(hata))
        return Results.BadRequest(new { mesaj = hata });

    return Results.Ok(sonuc);
});

// 2.4. Sanal POS 3D Secure Başlatma (Sunucu fiyat doğrulamalı + taksit doğrulamalı)
app.MapPost("/api/sanalpos/3ds-baslat", (SanalPosOdemeIstegi istek, ISanalPosServisi posServisi) =>
{
    if (istek == null)
        return Results.BadRequest(SanalPos3DSBaslatSonucu.Hata(SanalPosHataKodu.GecersizTutar, "İstek boş olamaz."));

    istek.MagazaHesapNo = magazaHesapNo;

    int taksit = istek.TaksitSayisi <= 0 ? 1 : istek.TaksitSayisi;
    if (taksit != 1 && taksit != 3 && taksit != 6 && taksit != 9)
        return Results.BadRequest(SanalPos3DSBaslatSonucu.Hata(SanalPosHataKodu.GecersizTaksit, "Yalnızca 1, 3, 6 veya 9 taksit seçilebilir."));
    istek.TaksitSayisi = taksit;

    // Kalemler gönderildiyse yetkili toplamı sunucu hesaplar; istemcinin manipüle ettiği tutarı reddeder
    if (istek.Kalemler != null && istek.Kalemler.Count > 0)
    {
        var sepet = SepetiHesapla(istek.Kalemler, out string? sepetHata);
        if (!string.IsNullOrEmpty(sepetHata) || sepet.NetToplam <= 0)
            return Results.BadRequest(SanalPos3DSBaslatSonucu.Hata(SanalPosHataKodu.GecersizTutar, sepetHata ?? "Geçersiz sepet kalemleri."));

        if (istek.Tutar > 0 && Math.Abs(istek.Tutar - sepet.NetToplam) > 0.01m)
        {
            return Results.BadRequest(SanalPos3DSBaslatSonucu.Hata(
                SanalPosHataKodu.TutarUyusmazligi,
                $"Gönderilen tutar ({istek.Tutar:N2} TL) sunucu katalog toplamı ({sepet.NetToplam:N2} TL) ile uyuşmuyor."));
        }

        istek.Tutar = sepet.NetToplam;
    }

    try
    {
        var sonuc = posServisi.Baslat3DS(istek);
        if (!sonuc.Basarili)
            return Results.BadRequest(sonuc);

        // OTP kodu YALNIZCA Development ortamında simülasyon için döndürülür; Production'da asla sızdırılmaz
        if (!app.Environment.IsDevelopment())
        {
            sonuc.DemoOtpKodu = null;
        }

        return Results.Ok(sonuc);
    }
    catch (SqlException)
    {
        return Results.Problem(
            title: "Veritabanı bağlantı hatası",
            detail: "Enkasa Pay 3D Secure servisi şu anda veritabanına erişemiyor.",
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});

// 2.5. 3D Secure 2.0 Dinamik OTP Doğrulama ve Tahsilat
app.MapPost("/api/sanalpos/3ds-dogrula", (SanalPos3DSIstegi istek, ISanalPosServisi posServisi, JwtTokenServisi tokenServisi) =>
{
    if (istek == null || string.IsNullOrWhiteSpace(istek.IslemId) || string.IsNullOrWhiteSpace(istek.SmsKodu))
        return Results.BadRequest(SanalPosSonucu.Hata(SanalPosHataKodu.HataliSmsKodu, "İşlem ID ve SMS doğrulama kodu zorunludur."));

    try
    {
        var sonuc = posServisi.Dogrula3DS(istek.IslemId, istek.SmsKodu);
        if (!sonuc.Basarili)
            return Results.BadRequest(sonuc);

        // Başarılı tahsilatta ilgili dekonta bağlı tek-amaçlı imzalı iade belirteci üret
        if (!string.IsNullOrWhiteSpace(sonuc.DekontNo))
            sonuc.IadeToken = tokenServisi.IadeTokenUret(sonuc.DekontNo, magazaHesapNo);

        return Results.Ok(sonuc);
    }
    catch (SqlException)
    {
        return Results.Problem(
            title: "Veritabanı bağlantı hatası",
            detail: "3D Secure tahsilat işlemi şu anda tamamlanamıyor.",
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});

// 2.6. Sanal POS İade — JWT (Müşteri/Personel) veya imzalı IadeToken veya X-Merchant-Api-Key zorunlu!
app.MapPost("/api/sanalpos/iade", (HttpContext ctx, SanalPosIadeIstegi istek, ISanalPosServisi posServisi, JwtTokenServisi tokenServisi) =>
{
    if (istek == null || string.IsNullOrWhiteSpace(istek.OrijinalDekontNo))
        return Results.BadRequest(SanalPosSonucu.Hata(SanalPosHataKodu.IslemBulunamadi, "Orijinal dekont numarası zorunludur."));

    // Mağaza hesabı her zaman sunucu tarafından ezilir (IDOR / BOLA koruması)
    istek.MagazaHesapNo = magazaHesapNo;

    bool yetkili = false;
    long? musteriIdFiltre = null;

    // 1) Bearer JWT ile yetki kontrolü
    if (ctx.User?.Identity?.IsAuthenticated == true)
    {
        if (ctx.User.IsInRole("GISE_PERSONELI") || ctx.User.IsInRole("SUBE_MUDURU"))
        {
            yetkili = true;
        }
        else if (ctx.User.IsInRole("Musteri"))
        {
            musteriIdFiltre = GetClaimLong(ctx.User, "musteriId");
            yetkili = musteriIdFiltre.HasValue;
        }
    }

    // 2) İmzalı tek-sipariş iade token'ı kontrolü (ZDES 3DS dönüşü)
    if (!yetkili && !string.IsNullOrWhiteSpace(istek.IadeToken))
    {
        if (tokenServisi.IadeTokenDogrula(istek.IadeToken, istek.OrijinalDekontNo.Trim(), magazaHesapNo))
            yetkili = true;
    }

    // 3) Mağaza sunucu-sunucu API anahtarı kontrolü
    if (!yetkili && !string.IsNullOrWhiteSpace(merchantApiKey))
    {
        string? headerKey = ctx.Request.Headers["X-Merchant-Api-Key"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(headerKey) && ParolaYardimcisi.SabitZamanliMetinEsitMi(headerKey, merchantApiKey))
            yetkili = true;
    }

    if (!yetkili)
        return Results.Unauthorized();

    var sonuc = posServisi.IadeYap(istek, musteriIdFiltre);
    if (!sonuc.Basarili)
    {
        if (sonuc.HataKodu == SanalPosHataKodu.YetkisizIslem)
            return Results.Json(sonuc, statusCode: StatusCodes.Status403Forbidden);
        return Results.BadRequest(sonuc);
    }

    return Results.Ok(sonuc);
});

// ==============================================================================
// 3. ENKASA BİREYSEL BANKACILIK RESTful API (JWT + IDOR KORUMALI)
// ==============================================================================

// 3.1. Müşteri Giriş (POST /api/banka/giris) -> İmzalı HS256 JWT döner
app.MapPost("/api/banka/giris", (BankaGirisIstegi istek, IMusteriServisi musteriServisi, JwtTokenServisi tokenServisi) =>
{
    string tc = (istek.TcNo ?? "").Trim();
    string parola = (istek.Parola ?? "").Trim();

    if (string.IsNullOrWhiteSpace(tc) || string.IsNullOrWhiteSpace(parola))
    {
        return Results.BadRequest(new BankaGirisYaniti(false, null, null, "T.C. Kimlik Numarası ve Parola boş olamaz."));
    }

    if (tc.Length >= 4 && tc.Length <= 6 && int.TryParse(tc, out _))
    {
        return Results.BadRequest(new BankaGirisYaniti(
            false, null, null,
            "Bu giriş alanı bireysel banka müşterileri içindir. Banka personeli iseniz lütfen Enkasa Şube & Personel Portalı uygulamasını kullanınız."));
    }

    if (tc.Length != 11 || !long.TryParse(tc, out _))
    {
        return Results.BadRequest(new BankaGirisYaniti(false, null, null, "Geçerli bir 11 haneli T.C. Kimlik Numarası giriniz."));
    }

    try
    {
        var sonuc = musteriServisi.GirisYap(tc, parola);
        if (sonuc.Basarili)
        {
            string hesapNo = sonuc.HesapNo ?? "100001";
            string token = tokenServisi.TokenUret(
                subject: sonuc.KullaniciId.ToString(),
                role: "Musteri",
                ekstraClaimler: new Dictionary<string, string>
                {
                    ["musteriId"] = sonuc.KullaniciId.ToString(),
                    ["hesapNo"] = hesapNo
                });

            var musteriDto = new BankaMusteriDto(
                sonuc.KullaniciId,
                sonuc.AdSoyad ?? "Müşteri",
                tc,
                hesapNo,
                sonuc.Bakiye,
                "TR33 0001 0000 0000 00" + hesapNo
            );

            return Results.Ok(new BankaGirisYaniti(
                Basarili: true,
                Token: token,
                Musteri: musteriDto,
                Mesaj: "Giriş başarılı.",
                MusteriId: sonuc.KullaniciId,
                AdSoyad: sonuc.AdSoyad,
                HesapNo: hesapNo,
                Bakiye: sonuc.Bakiye
            ));
        }

        return Results.BadRequest(new BankaGirisYaniti(
            false, null, null,
            sonuc.HataMesaji ?? "T.C. Kimlik Numarası veya parola hatalı.",
            Bloke: sonuc.BlokeOldu));
    }
    catch (SqlException) when (demoModeEnabled)
    {
        if (tc == demoState.TcNo && parola == "584920")
        {
            string token = tokenServisi.TokenUret(
                subject: demoState.Id.ToString(),
                role: "Musteri",
                ekstraClaimler: new Dictionary<string, string>
                {
                    ["musteriId"] = demoState.Id.ToString(),
                    ["hesapNo"] = demoState.HesapNo
                });
            var demoDto = new BankaMusteriDto(demoState.Id, demoState.AdSoyad, tc, demoState.HesapNo, demoState.Bakiye, demoState.Iban);
            return Results.Ok(new BankaGirisYaniti(true, token, demoDto, "Giriş başarılı (Demo Modu).", false, demoState.Id, demoState.AdSoyad, demoState.HesapNo, demoState.Bakiye));
        }
        return Results.BadRequest(new BankaGirisYaniti(false, null, null, "T.C. Kimlik Numarası veya parola hatalı."));
    }
    catch (SqlException)
    {
        return Results.Problem(title: "Veritabanı erişim hatası", statusCode: StatusCodes.Status503ServiceUnavailable);
    }
})
.WithName("BankaGiris");

// 3.2. Müşteri Varlıklar Özeti (GET /api/banka/varliklar) — JWT + IDOR + Maskeli PAN
app.MapGet("/api/banka/varliklar", (ClaimsPrincipal user, long? musteriId, IMusteriServisi musteriServisi) =>
{
    long? claimMusteriId = GetClaimLong(user, "musteriId");
    if (!claimMusteriId.HasValue)
        return Results.Unauthorized();

    if (musteriId.HasValue && musteriId.Value != claimMusteriId.Value)
        return Results.Forbid();

    long id = claimMusteriId.Value;

    try
    {
        var musteri = musteriServisi.MusteriGetir(id);
        if (musteri == null)
            return Results.NotFound(new { mesaj = "Müşteri kaydı bulunamadı." });

        var (krediKarti, bankaKarti) = musteriServisi.KartlariGetir(id);
        var hareketler = musteriServisi.HesapHareketleriGetir(id, 10);

        var mDto = new BankaMusteriDto(
            musteri.Id,
            musteri.AdSoyad,
            musteri.TcNo,
            musteri.HesapNo,
            musteri.Bakiye,
            "TR33 0001 0000 0000 00" + musteri.HesapNo
        );

        var kkDto = krediKarti != null ? new BankaKrediKartiDto(
            krediKarti.Id,
            KartMaskeleme.Maskele(krediKarti.KartNumarasi),
            krediKarti.KartLimiti,
            krediKarti.Borc,
            krediKarti.KartLimiti - krediKarti.Borc,
            $"{krediKarti.SonKullanmaAy:D2}/{krediKarti.SonKullanmaYil % 100:D2}",
            krediKarti.Durum == 1,
            Math.Round(krediKarti.Borc * 0.20m, 2),
            Math.Round(krediKarti.Borc * 0.20m, 2)
        ) : null;

        var bkDto = bankaKarti != null ? new BankaBankaKartiDto(
            bankaKarti.Id,
            KartMaskeleme.Maskele(bankaKarti.KartNumarasi),
            musteri.HesapNo,
            $"{bankaKarti.SonKullanmaAy:D2}/{bankaKarti.SonKullanmaYil % 100:D2}",
            bankaKarti.Durum == 1
        ) : null;

        var islemListesi = hareketler.Select(h =>
        {
            bool giris = h.IslemTuru is "PARA_YATIRMA" or "HAVALE_ALICI" or "SANAL_POS_TAHSILAT" or "SANAL_POS_IADE";
            string yon = giris ? "GIRIS" : "CIKIS";
            decimal imzaliTutar = giris ? Math.Abs(h.Tutar) : -Math.Abs(h.Tutar);
            return new BankaIslemDto(
                h.Id,
                h.IslemTuru,
                imzaliTutar,
                h.IslemTarihi,
                h.KarsiHesapNo != null ? $"{h.IslemTuru} ({h.KarsiHesapNo})" : h.IslemTuru,
                yon,
                yon
            );
        }).ToList();

        return Results.Ok(new BankaVarliklarYaniti(mDto, new BankaKartlarDto(kkDto, bkDto), islemListesi));
    }
    catch (SqlException) when (demoModeEnabled)
    {
        return Results.Ok(GetDemoVarliklar(demoState));
    }
    catch (SqlException)
    {
        return Results.Problem(title: "Veritabanı erişim hatası", statusCode: StatusCodes.Status503ServiceUnavailable);
    }
})
.RequireAuthorization("MusteriPolicy")
.WithName("BankaVarliklar");

// 3.3. FAST Para Transferi (POST /api/banka/fast-transfer) — JWT + IDOR korumalı
app.MapPost("/api/banka/fast-transfer", (ClaimsPrincipal user, BankaFastTransferIstegi istek, IMusteriServisi musteriServisi) =>
{
    long? claimMusteriId = GetClaimLong(user, "musteriId");
    if (!claimMusteriId.HasValue)
        return Results.Unauthorized();

    if (istek.GonderenId > 0 && istek.GonderenId != claimMusteriId.Value)
        return Results.Forbid();

    if (istek.Tutar <= 0)
        return Results.BadRequest(new BankaFastTransferYaniti(false, null, 0m, "Transfer tutarı sıfırdan büyük olmalıdır."));

    if (string.IsNullOrWhiteSpace(istek.AliciHesapNo))
        return Results.BadRequest(new BankaFastTransferYaniti(false, null, 0m, "Alıcı hesap veya IBAN boş olamaz."));

    long gonderenId = claimMusteriId.Value;

    try
    {
        decimal yeniBakiye = musteriServisi.HavaleYap(gonderenId, istek.AliciHesapNo, istek.Tutar, istek.Aciklama);
        string dekontNo = "FAST-" + DateTime.Now.ToString("yyyyMMddHHmmss");
        return Results.Ok(new BankaFastTransferYaniti(
            true,
            dekontNo,
            yeniBakiye,
            $"{istek.Tutar:N2} TL tutarındaki FAST transferiniz başarıyla iletildi."));
    }
    catch (BankaIslemException bex)
    {
        return Results.BadRequest(new BankaFastTransferYaniti(false, null, 0m, bex.Message));
    }
    catch (SqlException)
    {
        return Results.Problem(title: "Veritabanı erişim hatası", statusCode: StatusCodes.Status503ServiceUnavailable);
    }
})
.RequireAuthorization("MusteriPolicy")
.WithName("BankaFastTransfer");

// 3.4. Kredi Kartı Borcu Ödeme (POST /api/banka/kart-borcu-ode) — JWT + IDOR korumalı
app.MapPost("/api/banka/kart-borcu-ode", (ClaimsPrincipal user, BankaKartBorcuOdeIstegi istek, IMusteriServisi musteriServisi) =>
{
    long? claimMusteriId = GetClaimLong(user, "musteriId");
    if (!claimMusteriId.HasValue)
        return Results.Unauthorized();

    if (istek.MusteriId > 0 && istek.MusteriId != claimMusteriId.Value)
        return Results.Forbid();

    if (istek.Tutar <= 0)
        return Results.BadRequest(new BankaKartBorcuOdeYaniti(false, 0m, 0m, null, "Ödeme tutarı sıfırdan büyük olmalıdır."));

    long musteriId = claimMusteriId.Value;

    try
    {
        decimal yeniBakiye = musteriServisi.KrediKartiBorcuOde(musteriId, istek.Tutar);
        var (kk, _) = musteriServisi.KartlariGetir(musteriId);
        decimal kalanBorc = kk?.Borc ?? 0m;
        string dekontNo = "KK-ODE-" + DateTime.Now.ToString("yyyyMMddHHmmss");

        return Results.Ok(new BankaKartBorcuOdeYaniti(
            true,
            yeniBakiye,
            kalanBorc,
            dekontNo,
            $"{istek.Tutar:N2} TL kredi kartı borç ödemesi başarıyla gerçekleştirildi.",
            kalanBorc));
    }
    catch (BankaIslemException bex)
    {
        return Results.BadRequest(new BankaKartBorcuOdeYaniti(false, 0m, 0m, null, bex.Message));
    }
    catch (SqlException)
    {
        return Results.Problem(title: "Veritabanı erişim hatası", statusCode: StatusCodes.Status503ServiceUnavailable);
    }
})
.RequireAuthorization("MusteriPolicy")
.WithName("BankaKartBorcuOde");

// ==============================================================================
// 4. ENKASA PERSONEL (ŞUBE & GİŞE YETKİLİSİ) API'LERİ (RBAC + DÖRT GÖZ)
// ==============================================================================

// 4.1. Personel Giriş (POST /api/personel/giris)
var handlePersonelGiris = (PersonelGirisIstegi istek, IPersonelServisi personelServisi, JwtTokenServisi tokenServisi) =>
{
    string kimlik = istek.TemizKimlik;
    string pin = (istek.Pin ?? "").Trim();

    if (string.IsNullOrWhiteSpace(kimlik) || string.IsNullOrWhiteSpace(pin))
        return Results.BadRequest(new PersonelGirisYaniti(false, null, null, "Sicil No ve şifre (PIN) boş olamaz."));

    if (kimlik.Length == 11 && long.TryParse(kimlik, out _))
    {
        return Results.BadRequest(new PersonelGirisYaniti(
            false, null, null,
            "Bu terminal yalnızca yetkili banka personeli (Sicil No) girişine açıktır. Müşteri girişi için Enkasa ATM / Mobil uygulamasını kullanınız."));
    }

    if (kimlik.Length < 4 || kimlik.Length > 6 || !int.TryParse(kimlik, out _))
    {
        return Results.BadRequest(new PersonelGirisYaniti(
            false, null, null,
            "Personel Sicil Numarası 4-6 haneli sayısal bir değer olmalıdır (Örn: 1001, 1002)."));
    }

    try
    {
        var sonuc = personelServisi.GirisYap(kimlik, pin);
        if (sonuc.Basarili)
        {
            string rol = sonuc.Rol ?? "GISE_PERSONELI";
            string sicil = sonuc.SicilNo ?? kimlik;
            string sube = sonuc.SubeKodu ?? "0100";

            string token = tokenServisi.TokenUret(
                subject: sonuc.KullaniciId.ToString(),
                role: rol,
                ekstraClaimler: new Dictionary<string, string>
                {
                    ["personelId"] = sonuc.KullaniciId.ToString(),
                    ["sicilNo"] = sicil,
                    ["subeKodu"] = sube
                });

            var dto = new PersonelDto(
                sonuc.KullaniciId,
                sicil,
                sonuc.TcNo ?? string.Empty,
                sonuc.AdSoyad ?? "Banka Personeli",
                sonuc.Unvan ?? "Personel",
                rol,
                sube,
                $"{sube} - Kadıköy Şubesi"
            );

            return Results.Ok(new PersonelGirisYaniti(true, token, dto, "Personel girişi başarılı."));
        }

        return Results.BadRequest(new PersonelGirisYaniti(
            false, null, null,
            sonuc.HataMesaji ?? "Sicil No veya şifre hatalı.",
            Bloke: sonuc.BlokeOldu));
    }
    catch (SqlException) when (demoModeEnabled)
    {
        var p = demoState.Personeller.FirstOrDefault(x =>
            x.SicilNo.Equals(kimlik, StringComparison.OrdinalIgnoreCase) && x.Pin == pin);

        if (p != null)
        {
            string token = tokenServisi.TokenUret(
                subject: p.Id.ToString(),
                role: p.Rol,
                ekstraClaimler: new Dictionary<string, string>
                {
                    ["personelId"] = p.Id.ToString(),
                    ["sicilNo"] = p.SicilNo,
                    ["subeKodu"] = p.SubeKodu
                });
            var dto = new PersonelDto(p.Id, p.SicilNo, p.TcNo, p.AdSoyad, p.Unvan, p.Rol, p.SubeKodu, $"{p.SubeKodu} - Kadıköy Şubesi");
            return Results.Ok(new PersonelGirisYaniti(true, token, dto, "Personel girişi başarılı (Demo Modu)."));
        }

        return Results.BadRequest(new PersonelGirisYaniti(false, null, null, "Sicil No veya şifre hatalı."));
    }
    catch (SqlException)
    {
        return Results.Problem(title: "Veritabanı erişim hatası", statusCode: StatusCodes.Status503ServiceUnavailable);
    }
};

app.MapPost("/api/personel/giris", handlePersonelGiris).WithName("PersonelGiris");
app.MapPost("/api/banka/personel-giris", handlePersonelGiris).WithName("BankaPersonelGirisAlias");

// 4.2. Müşteri Arama & Listeleme (GET /api/personel/musteriler?q=...) — Personel JWT + Maskeli PAN
var handlePersonelMusteriler = (string? q, IMusteriServisi musteriServisi) =>
{
    string arama = (q ?? "").Trim();
    try
    {
        var liste = new List<PersonelMusteriDto>();
        using (var conn = new SqlConnection(BaglantiSaglayici.BaglantiDizgesi))
        {
            conn.Open();
            const string sql = @"
                SELECT Id, tcNo, adSoyad, telefon, adres, bakiye, durum, hesapNo
                FROM musteriler
                WHERE (@q = '' OR tcNo LIKE @likeQ OR adSoyad LIKE @likeQ OR hesapNo LIKE @likeQ)
                ORDER BY Id DESC;";

            using (var cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@q", arama);
                cmd.Parameters.AddWithValue("@likeQ", $"%{arama}%");
                using (var dr = cmd.ExecuteReader())
                {
                    while (dr.Read())
                    {
                        long mId = Convert.ToInt64(dr["Id"]);
                        string hNo = dr["hesapNo"].ToString()!;
                        liste.Add(new PersonelMusteriDto(
                            mId,
                            dr["tcNo"].ToString()!,
                            dr["adSoyad"].ToString()!,
                            hNo,
                            Convert.ToDecimal(dr["bakiye"]),
                            Convert.ToInt32(dr["durum"]),
                            dr["telefon"] != DBNull.Value ? dr["telefon"].ToString() : null,
                            dr["adres"] != DBNull.Value ? dr["adres"].ToString() : null,
                            "TR33 0001 0000 0000 00" + hNo
                        ));
                    }
                }
            }
        }

        var zenginlesmisListe = new List<PersonelMusteriDto>();
        foreach (var m in liste)
        {
            var (kk, bk) = musteriServisi.KartlariGetir(m.Id);
            var kkDto = kk != null ? new BankaKrediKartiDto(
                kk.Id,
                KartMaskeleme.Maskele(kk.KartNumarasi),
                kk.KartLimiti,
                kk.Borc,
                kk.KartLimiti - kk.Borc,
                $"{kk.SonKullanmaAy:D2}/{kk.SonKullanmaYil % 100:D2}",
                kk.Durum == 1,
                Math.Round(kk.Borc * 0.20m, 2),
                Math.Round(kk.Borc * 0.20m, 2)
            ) : null;

            var bkDto = bk != null ? new BankaBankaKartiDto(
                bk.Id,
                KartMaskeleme.Maskele(bk.KartNumarasi),
                m.HesapNo,
                $"{bk.SonKullanmaAy:D2}/{bk.SonKullanmaYil % 100:D2}",
                bk.Durum == 1
            ) : null;

            zenginlesmisListe.Add(m with
            {
                KrediKartiAdet = kkDto != null ? 1 : 0,
                BankaKartiAdet = bkDto != null ? 1 : 0,
                KrediKarti = kkDto,
                BankaKarti = bkDto
            });
        }

        return Results.Ok(zenginlesmisListe);
    }
    catch (SqlException)
    {
        return Results.Problem(title: "Veritabanı erişim hatası", statusCode: StatusCodes.Status503ServiceUnavailable);
    }
};

app.MapGet("/api/personel/musteriler", handlePersonelMusteriler).RequireAuthorization("PersonelPolicy").WithName("PersonelMusteriler");
app.MapGet("/api/banka/personel/musteriler", handlePersonelMusteriler).RequireAuthorization("PersonelPolicy").WithName("BankaPersonelMusterilerAlias");

// 4.3. Yeni Müşteri Tanımlama (POST /api/personel/musteri-ekle) — Personel JWT
var handlePersonelMusteriEkle = (PersonelMusteriEkleIstegi istek, IPersonelServisi personelServisi, IMusteriServisi musteriServisi) =>
{
    string tc = (istek.TcNo ?? "").Trim();
    string ad = (istek.AdSoyad ?? "").Trim();
    string pin = istek.TemizPin;

    if (!TcKimlikDogrulayici.Gecerli(tc))
        return Results.BadRequest(new PersonelMusteriEkleYaniti(false, null, null, null, "Geçersiz T.C. Kimlik Numarası (Algoritmik kontrol başarısız)!"));

    if (string.IsNullOrWhiteSpace(ad))
        return Results.BadRequest(new PersonelMusteriEkleYaniti(false, null, null, null, "Müşteri adı soyadı boş olamaz."));

    if (!PinDogrulayici.Gecerli(pin, out string pinHata))
        return Results.BadRequest(new PersonelMusteriEkleYaniti(false, null, null, null, pinHata));

    if (istek.IlkBakiye < 0)
        return Results.BadRequest(new PersonelMusteriEkleYaniti(false, null, null, null, "Başlangıç bakiyesi negatif olamaz."));

    try
    {
        long yeniId = personelServisi.MusteriKaydet(tc, ad, istek.Telefon, istek.Adres, pin);

        if (istek.IlkBakiye > 0)
            musteriServisi.ParaYatir(yeniId, istek.IlkBakiye);

        var m = musteriServisi.MusteriGetir(yeniId);
        string hesapNo = m?.HesapNo ?? ParolaYardimcisi.KriptografikRakamUret(6);
        string iban = "TR33 0001 0000 0000 00" + hesapNo;

        var musteriDto = new PersonelMusteriDto(
            yeniId, tc, ad, hesapNo, istek.IlkBakiye, 1, istek.Telefon, istek.Adres, iban);

        return Results.Ok(new PersonelMusteriEkleYaniti(
            true, yeniId, hesapNo, iban,
            $"{ad} başarıyla Enkasa sistemine kaydedildi. Hesap No: {hesapNo}",
            musteriDto));
    }
    catch (BankaIslemException bex)
    {
        return Results.BadRequest(new PersonelMusteriEkleYaniti(false, null, null, null, bex.Message));
    }
    catch (ArgumentException aex)
    {
        return Results.BadRequest(new PersonelMusteriEkleYaniti(false, null, null, null, aex.Message));
    }
    catch (SqlException)
    {
        return Results.Problem(title: "Veritabanı erişim hatası", statusCode: StatusCodes.Status503ServiceUnavailable);
    }
};

app.MapPost("/api/personel/musteri-ekle", handlePersonelMusteriEkle).RequireAuthorization("PersonelPolicy").WithName("PersonelMusteriEkle");
app.MapPost("/api/banka/personel/musteri-ekle", handlePersonelMusteriEkle).RequireAuthorization("PersonelPolicy").WithName("BankaPersonelMusteriEkleAlias");

// 4.4. Kart Basma & Limit Tahsisi (POST /api/personel/kart-bas) — Gerçek tek seferlik CVV + SKT döner
var handlePersonelKartBas = (PersonelKartBasIstegi istek, IPersonelServisi personelServisi) =>
{
    if (istek.MusteriId <= 0)
        return Results.BadRequest(new PersonelKartBasYaniti(false, null, null, null, "Geçersiz müşteri ID!"));

    bool krediMi = (istek.KartTuru ?? "").Equals("KREDI", StringComparison.OrdinalIgnoreCase);
    decimal limit = istek.Limit ?? 25000.00m;

    try
    {
        if (krediMi)
        {
            var basim = personelServisi.KrediKartiBas(istek.MusteriId, limit);
            return Results.Ok(new PersonelKartBasYaniti(
                Basarili: true,
                KartNumarasi: basim.KartNumarasi,
                KartTuru: "KREDI",
                Limit: basim.Limit,
                Mesaj: $"{limit:N2} TL limitli Enkasa Kart Combo Kredi Kartı başarıyla basıldı. CVV yalnızca bu ekranda gösterilir.",
                Cvv: basim.Cvv,
                SonKullanma: basim.SonKullanma
            ));
        }
        else
        {
            var basim = personelServisi.BankaKartiBas(istek.MusteriId);
            return Results.Ok(new PersonelKartBasYaniti(
                Basarili: true,
                KartNumarasi: basim.KartNumarasi,
                KartTuru: "BANKA",
                Limit: null,
                Mesaj: "Enkasa Kart Debit Banka Kartı başarıyla basıldı. CVV yalnızca bu ekranda gösterilir.",
                Cvv: basim.Cvv,
                SonKullanma: basim.SonKullanma
            ));
        }
    }
    catch (BankaIslemException bex)
    {
        return Results.BadRequest(new PersonelKartBasYaniti(false, null, null, null, bex.Message));
    }
    catch (ArgumentException aex)
    {
        return Results.BadRequest(new PersonelKartBasYaniti(false, null, null, null, aex.Message));
    }
    catch (SqlException)
    {
        return Results.Problem(title: "Veritabanı erişim hatası", statusCode: StatusCodes.Status503ServiceUnavailable);
    }
};

app.MapPost("/api/personel/kart-bas", handlePersonelKartBas).RequireAuthorization("PersonelPolicy").WithName("PersonelKartBas");
app.MapPost("/api/banka/personel/kart-bas", handlePersonelKartBas).RequireAuthorization("PersonelPolicy").WithName("BankaPersonelKartBasAlias");

// 4.5. Dört Göz (Maker-Checker) Onay Havuzu Endpoint'leri
app.MapGet("/api/personel/onay-talepleri", (IMakerCheckerServisi mcServisi) =>
{
    try
    {
        return Results.Ok(mcServisi.BekleyenTalepleriGetir());
    }
    catch (SqlException)
    {
        return Results.Problem(title: "Veritabanı erişim hatası", statusCode: StatusCodes.Status503ServiceUnavailable);
    }
})
.RequireAuthorization("PersonelPolicy")
.WithName("OnayTalepleriListele");

app.MapPost("/api/personel/onay-talepleri", (ClaimsPrincipal user, OnayTalebiOlusturIstegi istek, IMakerCheckerServisi mcServisi) =>
{
    long? makerId = GetClaimLong(user, "personelId");
    if (!makerId.HasValue)
        return Results.Unauthorized();

    if (string.IsNullOrWhiteSpace(istek.TalepTuru) || string.IsNullOrWhiteSpace(istek.ReferansId))
        return Results.BadRequest(new { basarili = false, mesaj = "Talep türü ve referans ID zorunludur." });

    try
    {
        int talepId = mcServisi.TalepOlustur(istek.TalepTuru, istek.ReferansId, istek.Detay ?? string.Empty, makerId.Value);
        return Results.Ok(new { basarili = true, talepId, mesaj = "Onay talebi Dört Göz havuzuna eklendi." });
    }
    catch (SqlException)
    {
        return Results.Problem(title: "Veritabanı erişim hatası", statusCode: StatusCodes.Status503ServiceUnavailable);
    }
})
.RequireAuthorization("PersonelPolicy")
.WithName("OnayTalebiOlustur");

app.MapPost("/api/personel/onay-talepleri/{id:int}/onayla", (ClaimsPrincipal user, int id, IMakerCheckerServisi mcServisi) =>
{
    long? checkerId = GetClaimLong(user, "personelId");
    if (!checkerId.HasValue)
        return Results.Unauthorized();

    try
    {
        mcServisi.Onayla(id, checkerId.Value);
        return Results.Ok(new { basarili = true, talepId = id, mesaj = "Talep Dört Göz onayı ile tamamlandı." });
    }
    catch (YetkisizOnayException yex)
    {
        return Results.Json(new { basarili = false, mesaj = yex.Message }, statusCode: StatusCodes.Status403Forbidden);
    }
    catch (BankaIslemException bex)
    {
        return Results.BadRequest(new { basarili = false, mesaj = bex.Message });
    }
    catch (SqlException)
    {
        return Results.Problem(title: "Veritabanı erişim hatası", statusCode: StatusCodes.Status503ServiceUnavailable);
    }
})
.RequireAuthorization("SubeMuduruPolicy")
.WithName("OnayTalebiOnayla");

app.MapPost("/api/personel/onay-talepleri/{id:int}/reddet", (ClaimsPrincipal user, int id, OnayTalebiReddetIstegi? istek, IMakerCheckerServisi mcServisi) =>
{
    long? checkerId = GetClaimLong(user, "personelId");
    if (!checkerId.HasValue)
        return Results.Unauthorized();

    try
    {
        bool ok = mcServisi.Reddet(id, checkerId.Value, istek?.RedNedeni ?? "Şube müdürü tarafından reddedildi.");
        if (!ok)
            return Results.BadRequest(new { basarili = false, mesaj = "Talep bulunamadı, zaten işlendi veya kendi talebiniz." });

        return Results.Ok(new { basarili = true, talepId = id, mesaj = "Talep reddedildi." });
    }
    catch (YetkisizOnayException yex)
    {
        return Results.Json(new { basarili = false, mesaj = yex.Message }, statusCode: StatusCodes.Status403Forbidden);
    }
    catch (SqlException)
    {
        return Results.Problem(title: "Veritabanı erişim hatası", statusCode: StatusCodes.Status503ServiceUnavailable);
    }
})
.RequireAuthorization("SubeMuduruPolicy")
.WithName("OnayTalebiReddet");

// ==============================================================================
// 5. GERİYE DÖNÜK UYUMLULUK BANKA UÇ NOKTALARI (JWT + IDOR + MASKELİ PAN)
// ==============================================================================

app.MapGet("/api/banka/hesap-ozeti", (ClaimsPrincipal user, long? musteriId, IMusteriServisi musteriServisi) =>
{
    long? claimMusteriId = GetClaimLong(user, "musteriId");
    if (!claimMusteriId.HasValue)
        return Results.Unauthorized();

    if (musteriId.HasValue && musteriId.Value != claimMusteriId.Value)
        return Results.Forbid();

    long id = claimMusteriId.Value;
    try
    {
        var musteri = musteriServisi.MusteriGetir(id);
        if (musteri == null)
            return Results.NotFound(new { mesaj = "Müşteri bulunamadı." });

        var (krediKarti, bankaKarti) = musteriServisi.KartlariGetir(id);
        var hareketler = musteriServisi.HesapHareketleriGetir(id, 10);

        return Results.Ok(new
        {
            Id = musteri.Id,
            TcNo = musteri.TcNo,
            AdSoyad = musteri.AdSoyad,
            HesapNo = musteri.HesapNo,
            Bakiye = musteri.Bakiye,
            Iban = "TR33 0001 0000 0000 00" + musteri.HesapNo,
            KrediKarti = krediKarti != null ? new
            {
                Id = krediKarti.Id,
                KartNumarasi = KartMaskeleme.Maskele(krediKarti.KartNumarasi),
                Limit = krediKarti.KartLimiti,
                Borc = krediKarti.Borc,
                KullanilabilirLimit = krediKarti.KartLimiti - krediKarti.Borc,
                SonKullanma = $"{krediKarti.SonKullanmaAy:D2}/{krediKarti.SonKullanmaYil % 100:D2}",
                InternetYetkisi = krediKarti.Durum == 1
            } : null,
            BankaKarti = bankaKarti != null ? new
            {
                Id = bankaKarti.Id,
                KartNumarasi = KartMaskeleme.Maskele(bankaKarti.KartNumarasi),
                BagliHesapNo = musteri.HesapNo,
                SonKullanma = $"{bankaKarti.SonKullanmaAy:D2}/{bankaKarti.SonKullanmaYil % 100:D2}",
                InternetYetkisi = bankaKarti.Durum == 1
            } : null,
            SonIslemler = hareketler
        });
    }
    catch (SqlException)
    {
        return Results.Problem(title: "Veritabanı erişim hatası", statusCode: StatusCodes.Status503ServiceUnavailable);
    }
})
.RequireAuthorization("MusteriPolicy");

app.MapPost("/api/banka/havale", (ClaimsPrincipal user, BankaHavaleIstegi istek, IMusteriServisi musteriServisi) =>
{
    long? claimMusteriId = GetClaimLong(user, "musteriId");
    if (!claimMusteriId.HasValue)
        return Results.Unauthorized();

    if (istek.MusteriId > 0 && istek.MusteriId != claimMusteriId.Value)
        return Results.Forbid();

    if (istek.Tutar <= 0)
        return Results.BadRequest(new { basarili = false, mesaj = "Transfer tutarı sıfırdan büyük olmalıdır." });

    try
    {
        decimal yeniBakiye = musteriServisi.HavaleYap(claimMusteriId.Value, istek.AliciHesapNo, istek.Tutar, istek.Aciklama);
        string dekontNo = "FAST-" + DateTime.Now.ToString("yyyyMMddHHmmss");
        return Results.Ok(new
        {
            basarili = true,
            yeniBakiye,
            dekontNo,
            mesaj = $"{istek.Tutar:N2} TL tutarındaki transferiniz başarıyla iletildi."
        });
    }
    catch (BankaIslemException bex)
    {
        return Results.BadRequest(new { basarili = false, mesaj = bex.Message });
    }
    catch (SqlException)
    {
        return Results.Problem(title: "Veritabanı erişim hatası", statusCode: StatusCodes.Status503ServiceUnavailable);
    }
})
.RequireAuthorization("MusteriPolicy");

app.MapPost("/api/banka/kart-borc-ode", (ClaimsPrincipal user, BankaBorcOdeIstegi istek, IMusteriServisi musteriServisi) =>
{
    long? claimMusteriId = GetClaimLong(user, "musteriId");
    if (!claimMusteriId.HasValue)
        return Results.Unauthorized();

    if (istek.MusteriId > 0 && istek.MusteriId != claimMusteriId.Value)
        return Results.Forbid();

    if (istek.Tutar <= 0)
        return Results.BadRequest(new { basarili = false, mesaj = "Ödeme tutarı sıfırdan büyük olmalıdır." });

    try
    {
        decimal yeniBakiye = musteriServisi.KrediKartiBorcuOde(claimMusteriId.Value, istek.Tutar);
        var (kk, _) = musteriServisi.KartlariGetir(claimMusteriId.Value);
        decimal kalanBorc = kk?.Borc ?? 0m;
        return Results.Ok(new
        {
            basarili = true,
            yeniBorc = kalanBorc,
            yeniBakiye,
            mesaj = $"{istek.Tutar:N2} TL borç ödemesi başarıyla gerçekleştirildi."
        });
    }
    catch (BankaIslemException bex)
    {
        return Results.BadRequest(new { basarili = false, mesaj = bex.Message });
    }
    catch (SqlException)
    {
        return Results.Problem(title: "Veritabanı erişim hatası", statusCode: StatusCodes.Status503ServiceUnavailable);
    }
})
.RequireAuthorization("MusteriPolicy");

// ==============================================================================
// 6. SPA VE ÜRÜN DETAY (/urun/{id}) FALLBACK ROTALARI
// ==============================================================================
app.MapGet("/", () =>
{
    string indexPath = Path.Combine(webRoot, "index.html");
    return File.Exists(indexPath)
        ? Results.File(indexPath, "text/html; charset=utf-8")
        : Results.NotFound("index.html bulunamadı.");
});

app.MapFallbackToFile("/urun/{id}", "index.html");
app.MapFallbackToFile("index.html");

app.Run();

// ==============================================================================
// YARDIMCI SINIFLAR VE DEMO FALLBACK
// ==============================================================================
static BankaVarliklarYaniti GetDemoVarliklar(DemoBankaState s)
{
    var mDto = new BankaMusteriDto(s.Id, s.AdSoyad, s.TcNo, s.HesapNo, s.Bakiye, s.Iban);
    var kkDto = new BankaKrediKartiDto(
        1L,
        KartMaskeleme.Maskele(s.KrediKartNo),
        s.KrediLimiti,
        s.KrediBorcu,
        s.KrediLimiti - s.KrediBorcu,
        "12/30",
        true,
        Math.Round(s.KrediBorcu * 0.20m, 2),
        Math.Round(s.KrediBorcu * 0.20m, 2)
    );
    var bkDto = new BankaBankaKartiDto(
        2L,
        KartMaskeleme.Maskele(s.BankaKartNo),
        s.HesapNo,
        "12/30",
        true
    );
    return new BankaVarliklarYaniti(mDto, new BankaKartlarDto(kkDto, bkDto), s.SonIslemler);
}

public sealed class EnkasaJwtAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private readonly JwtTokenServisi _jwtServisi;

    public EnkasaJwtAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        JwtTokenServisi jwtServisi)
        : base(options, logger, encoder)
    {
        _jwtServisi = jwtServisi;
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        string? authHeader = Request.Headers["Authorization"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(authHeader) || !authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(AuthenticateResult.NoResult());

        string token = authHeader.Substring("Bearer ".Length).Trim();
        if (!_jwtServisi.TokenDogrula(token, out ClaimsPrincipal? principal) || principal == null)
            return Task.FromResult(AuthenticateResult.Fail("Geçersiz veya süresi dolmuş JWT token."));

        var ticket = new AuthenticationTicket(principal, Scheme.Name);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}

public partial class Program { }
