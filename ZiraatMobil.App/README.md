# Enkasa Mobil - React Native / Expo Mobil Bankacılık Uygulaması

Bu proje, **Enkasa Mobil** deneyimini sunan; Apple İnsan Arayüzü Kılavuzları (Apple HIG) ve Emil Kowalski'nin mobil-yerel (`mobile-native`) standartlarına tam uyumlu bağımsız mobil bankacılık uygulamasıdır.

---

## 📱 Ekran Envanteri ve Özellikler

| Ekran Kodu | Ekran Adı | Dosya Yolu | Açıklama & Temel Fonksiyonlar |
| :---: | :--- | :--- | :--- |
| **S01** | **Giriş Ekranı** | `src/screens/LoginScreen.tsx` | TCKN (11 hane numeric klavye), 6 haneli PIN, Beni Hatırla switch'i, Hızlı Demo (Can Demir) yükleme butonu, 3 hatalı denemede blokaj mekanizması. |
| **S02** | **Varlıklarım / Ana Panel** | `src/screens/HomeScreen.tsx` | Enkasa Zümrüt kurumsal header, Vadesiz TL bakiyesi, Göz ikonu ile bakiye gizleme/gösterme, tek dokunuşla IBAN kopyalama, FAST & Kartlar hızlı menüsü, Enkasa Kart borç/limit barı, son hareketler defter dökümü. |
| **S03** | **FAST Para Transferi** | `src/screens/FastTransferScreen.tsx` | Vadesiz hesap seçimi, IBAN / Kolay Adres (KOLAS) seçimi, otomatik TR IBAN formatlama, 100/250/500/1000 TL hızlı çipler, 7/24 FAST rozeti (0 TL masraf), onay bottom sheet modalı. |
| **S04** | **Kartlarım & Borç Ödeme** | `src/screens/CardsScreen.tsx` | Enkasa Kart Combo görsel kartı (EMV altın çip, temassız dalga, kabartma kart no), internet alışverişi yetki switch'i, dönem borcu, asgari ödeme, tek tıkla borç ödeme çekmecesi. |
| **S05** | **Enkasa Resmî Dekont** | `src/screens/ReceiptScreen.tsx` | Yeşil onay damgası, resmî referans no (`ENK-20261028-XXXXXX`), çift taraflı defter fişi ref no, 0,00 TL masraf bildirimi, paylaşım simülasyonu, ana ekrana dönüş. |
| **-** | **Menü & Ayarlar** | `src/screens/MenuScreen.tsx` | Can Demir müşteri profili, biyometrik giriş ayarı, bildirimler, .NET Web API adresi yapılandırması ve güvenli çıkış. |

---

## 🎨 Enkasa Kurumsal Tasarım Token'ları (`src/constants/ZiraatTheme.ts`)

- **Enkasa Zümrüt Yeşili:** `#E30A17`
- **Koyu Kırmızı (Active/Pressed):** `#BA0812`
- **Açık Kırmızı Zemin:** `#FFF0F1`
- **Arka Plan Rengi:** `#F4F5F7`
- **Kart / Panel Beyazı:** `#FFFFFF`
- **Alacak / Para Girişi (Yeşil):** `#107C41`
- **Kart Köşe Radyusu:** `14px`
- **Minimum Dokunma Hedefi:** `44px × 44px` (Apple HIG kuralı)

---

## 🚀 Çalıştırma Yönergeleri

```bash
# Bağımlılıkları yükleyin
cd E:\BankaVeEticaret\ZiraatMobil.App
npm install

# Expo geliştirici sunucusunu başlatın
npx expo start

# Web tarayıcısında görüntülemek için:
npx expo start --web

# Android emülatör veya cihazda:
npx expo start --android

# iOS simülatöründe:
npx expo start --ios
```

---

## 🔗 Backend Web API Entegrasyonu

Uygulama, `E:\BankaVeEticaret\ZDES.Web` projesi altındaki .NET 8 Minimal API uç noktalarıyla entegredir:
- `POST /api/banka/giris`
- `GET /api/banka/hesap-ozeti?musteriId=1`
- `POST /api/banka/havale`
- `POST /api/banka/kart-borc-ode`

> **Kesintisiz Çalışma (Stateful Mock Fallback):** Backend sunucusu kapalı olduğunda veya ağ erişimi bulunmadığında, `src/services/bankaApi.ts` zengin bir stateful mock hafıza üzerinden Can Demir hesabı için bakiye düşüşlerini, yeni hareket kayıtlarını ve dekont üretimini kesintisiz olarak yürütür.
