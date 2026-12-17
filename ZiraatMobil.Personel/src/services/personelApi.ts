/**
 * Enkasa Şube Servis Katmanı (personelApi.ts)
 * Backend /api/personel/... uç noktalarıyla JWT Bearer kimlik doğrulaması ile konuşur.
 * Sunucu kapalı veya çevrimdışıyken güvenli çevrimdışı demo hafıza ile çalışır.
 */

import { Platform } from 'react-native';
import {
  PersonelProfili,
  PersonelGirisIstegi,
  PersonelGirisCevabi,
  PersonelMusteriOzeti,
  YeniMusteriIstegi,
  YeniMusteriCevabi,
  KartBasmaIstegi,
  KartBasmaCevabi,
  KrediKartiBilgisi,
  BankaKartiBilgisi,
} from '../types/personel';

const DEFAULT_HOST = Platform.OS === 'android' ? 'http://10.0.2.2:5000' : 'http://localhost:5000';
let API_BASE_URL = DEFAULT_HOST;
let STAFF_AUTH_TOKEN: string | null = null;

export const setApiBaseUrl = (url: string) => {
  API_BASE_URL = url;
};

export const setStaffAuthToken = (token: string | null) => {
  STAFF_AUTH_TOKEN = token;
};

export const getStaffAuthToken = () => STAFF_AUTH_TOKEN;

export const clearStaffAuthToken = () => {
  STAFF_AUTH_TOKEN = null;
};

const getStaffAuthHeaders = (includeJson: boolean = true): Record<string, string> => {
  const headers: Record<string, string> = {};
  if (includeJson) headers['Content-Type'] = 'application/json';
  if (STAFF_AUTH_TOKEN) headers['Authorization'] = `Bearer ${STAFF_AUTH_TOKEN}`;
  return headers;
};

// ==============================================================================
// TCKN Algoritmik Doğrulama (Mod 10 / Mod 11 Standartı)
// ==============================================================================
export const dogrulaTcKimlik = (tcNo?: string): boolean => {
  if (!tcNo) return false;
  const temiz = tcNo.trim();
  if (temiz.length !== 11 || temiz[0] === '0') return false;
  if (!/^\d{11}$/.test(temiz)) return false;

  const h = temiz.split('').map((c: string) => parseInt(c, 10));
  const tekler = h[0] + h[2] + h[4] + h[6] + h[8];
  const ciftler = h[1] + h[3] + h[5] + h[7];

  let h10Hesaplanan = ((tekler * 7) - ciftler) % 10;
  if (h10Hesaplanan < 0) h10Hesaplanan += 10;
  if (h10Hesaplanan !== h[9]) return false;

  const ilkOnToplam = h.slice(0, 10).reduce((sum: number, n: number) => sum + n, 0);
  const h11Hesaplanan = ilkOnToplam % 10;
  return h11Hesaplanan === h[10];
};

// ==============================================================================
// Luhn Algoritması (Mod 10) & Kontrol Hanesi Hesaplama (PCI DSS SAD Uyumu)
// ==============================================================================
export const dogrulaLuhn = (kartNo?: string): boolean => {
  if (!kartNo) return false;
  const temiz = kartNo.replace(/[\s-]/g, '');
  if (temiz.length < 13 || temiz.length > 19 || !/^\d+$/.test(temiz)) return false;

  let toplam = 0;
  let ciftBasamak = false;
  for (let i = temiz.length - 1; i >= 0; i--) {
    let basamak = parseInt(temiz[i], 10);
    if (ciftBasamak) {
      basamak *= 2;
      if (basamak > 9) basamak -= 9;
    }
    toplam += basamak;
    ciftBasamak = !ciftBasamak;
  }
  return toplam % 10 === 0;
};

export const hesaplaLuhnKontrolHanesi = (onBesHane: string): string => {
  if (!onBesHane || onBesHane.length !== 15 || !/^\d{15}$/.test(onBesHane)) {
    throw new Error('15 haneli sayısal değer gereklidir.');
  }
  let toplam = 0;
  let ciftBasamak = true;
  for (let i = onBesHane.length - 1; i >= 0; i--) {
    let basamak = parseInt(onBesHane[i], 10);
    if (ciftBasamak) {
      basamak *= 2;
      if (basamak > 9) basamak -= 9;
    }
    toplam += basamak;
    ciftBasamak = !ciftBasamak;
  }
  const kalan = toplam % 10;
  const kontrol = (10 - kalan) % 10;
  return kontrol.toString();
};

export const uretLuhnKartNumarasi = (tur: 'Kredi' | 'Banka'): string => {
  const prefix = tur === 'Kredi' ? '9999' : '9998';
  const r1 = Math.floor(1000 + Math.random() * 9000).toString();
  const r2 = Math.floor(1000 + Math.random() * 9000).toString();
  const r3 = Math.floor(100 + Math.random() * 900).toString();
  const onBesHane = `${prefix}${r1}${r2}${r3}`;
  const kontrol = hesaplaLuhnKontrolHanesi(onBesHane);
  const onAltiHane = `${onBesHane}${kontrol}`;
  return `${onAltiHane.slice(0, 4)} ${onAltiHane.slice(4, 8)} ${onAltiHane.slice(8, 12)} ${onAltiHane.slice(12, 16)}`;
};

export const DEMO_PERSONEL: PersonelProfili = {
  sicilNo: '1001',
  adSoyad: 'Kemal Arı',
  unvan: 'Gişe Yetkilisi',
  subeKodu: '0100',
  subeAdi: 'Kadıköy Şubesi',
};

export const DEMO_PERSONEL_2: PersonelProfili = {
  sicilNo: '1002',
  adSoyad: 'Selin Yılmaz',
  unvan: 'Operasyon Yönetmeni',
  subeKodu: '0100',
  subeAdi: 'Kadıköy Şubesi',
};

// Şube Müşteri Mock Veritabanı
let mockMusteriler: PersonelMusteriOzeti[] = [
  {
    id: 1,
    tcNo: '11111111110',
    adSoyad: 'Can Demir',
    telefon: '0532 111 22 33',
    adres: 'Bağdat Cad. No: 142 Kadıköy / İstanbul',
    hesapNo: '12345678',
    iban: 'TR33 0001 0000 0000 0012 3456 78',
    bakiye: 14850.50,
    krediKartiAdet: 1,
    bankaKartiAdet: 1,
    krediKarti: {
      id: 101,
      kartNumarasi: '9999 0000 0000 0004',
      limit: 50000.00,
      borc: 3420.00,
      kullanilabilirLimit: 46580.00,
      sonKullanma: '12/30',
      internetYetkisi: true,
      asgariTutar: 684.00,
      cvv: '123',
    },
    bankaKarti: {
      id: 201,
      kartNumarasi: '9998 0000 0000 0005',
      bagliHesapNo: '12345678',
      sonKullanma: '12/30',
      internetYetkisi: true,
      cvv: '123',
    },
  },
  {
    id: 2,
    tcNo: '22222222220',
    adSoyad: 'Ayşe Yılmaz',
    telefon: '0542 333 44 55',
    adres: 'Moda Cad. No: 18 Kadıköy / İstanbul',
    hesapNo: '23456789',
    iban: 'TR33 0001 0000 0000 0023 4567 89',
    bakiye: 45200.00,
    krediKartiAdet: 1,
    bankaKartiAdet: 0,
    krediKarti: {
      id: 102,
      kartNumarasi: '5421 8900 4567 1122',
      limit: 75000.00,
      borc: 12500.00,
      kullanilabilirLimit: 62500.00,
      sonKullanma: '06/29',
      internetYetkisi: true,
      asgariTutar: 2500.00,
    },
    bankaKarti: null,
  },
  {
    id: 3,
    tcNo: '33333333330',
    adSoyad: 'Mehmet Kaya',
    telefon: '0555 666 77 88',
    adres: 'Bahariye Cad. No: 55 Kadıköy / İstanbul',
    hesapNo: '34567890',
    iban: 'TR33 0001 0000 0000 0034 5678 90',
    bakiye: 3200.75,
    krediKartiAdet: 0,
    bankaKartiAdet: 1,
    krediKarti: null,
    bankaKarti: {
      id: 202,
      kartNumarasi: '4543 1100 2233 4455',
      bagliHesapNo: '34567890',
      sonKullanma: '11/27',
      internetYetkisi: true,
    },
  },
  {
    id: 4,
    tcNo: '44444444440',
    adSoyad: 'Zeynep Çelik',
    telefon: '0533 888 99 00',
    adres: 'Fenerbahçe Mah. Lale Sok. No: 8 Kadıköy / İstanbul',
    hesapNo: '45678901',
    iban: 'TR33 0001 0000 0000 0045 6789 01',
    bakiye: 128450.00,
    krediKartiAdet: 1,
    bankaKartiAdet: 1,
    krediKarti: {
      id: 103,
      kartNumarasi: '5421 8900 8877 9900',
      limit: 150000.00,
      borc: 8400.00,
      kullanilabilirLimit: 141600.00,
      sonKullanma: '03/30',
      internetYetkisi: true,
      asgariTutar: 1680.00,
    },
    bankaKarti: {
      id: 203,
      kartNumarasi: '4543 1100 9988 7766',
      bagliHesapNo: '45678901',
      sonKullanma: '03/30',
      internetYetkisi: true,
    },
  },
  // Break-UI Worst-Case Müşterisi: 35 karakterlik uzun ad-soyad ve 999.999.999,99 TL ekstrem bakiye
  {
    id: 999,
    tcNo: '98765432109',
    adSoyad: 'Mehmet Ali Paşazadeoğlu-Güleryüz',
    telefon: '0532 999 88 77',
    adres: 'Bağdat Cad. Paşazade Köşkü No: 99/A Kadıköy / İstanbul',
    hesapNo: '99887766',
    iban: 'TR33 0001 0099 8877 6655 4433 22',
    bakiye: 999999999.99,
    krediKartiAdet: 1,
    bankaKartiAdet: 1,
    krediKarti: {
      id: 901,
      kartNumarasi: '9999 0100 8822 0004',
      limit: 500000.00,
      borc: 125000.00,
      kullanilabilirLimit: 375000.00,
      sonKullanma: '12/32',
      internetYetkisi: true,
      asgariTutar: 25000.00,
    },
    bankaKarti: {
      id: 902,
      kartNumarasi: '9998 0100 7711 0002',
      bagliHesapNo: '99887766',
      sonKullanma: '12/32',
      internetYetkisi: true,
    },
  },
];

export const PersonelApi = {
  /**
   * Personel Girişi (JWT Bearer Oturumu)
   * Yalnızca 4-6 Haneli Personel Sicil No (1001 veya 1002) ve PIN kabul edilir.
   */
  async personelGiris(istek: PersonelGirisIstegi): Promise<PersonelGirisCevabi> {
    const cleanSicil = (istek.sicilVeyaTc || '').trim();
    const cleanPin = (istek.pin || '').trim();
    const cleanSube = (istek.subeKodu || '').trim();

    if (cleanSicil.length > 6 || cleanSicil.length === 11) {
      return {
        basarili: false,
        mesaj:
          'Bu terminal yalnızca yetkili banka personeli (Sicil No) girişine açıktır. Bireysel müşteri girişi için Enkasa Mobil Müşteri uygulamasını kullanınız.',
      };
    }

    try {
      const response = await fetch(`${API_BASE_URL}/api/personel/giris`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ sicilVeyaTc: cleanSicil, pin: cleanPin, subeKodu: cleanSube }),
      });
      const data = await response.json().catch(() => ({}));
      if (response.ok && data.basarili) {
        if (data.token) {
          STAFF_AUTH_TOKEN = data.token;
        }
        return {
          basarili: true,
          personel: data.personel ?? DEMO_PERSONEL,
        };
      }
      if (response.status === 400 || response.status === 401 || response.status === 403) {
        return {
          basarili: false,
          mesaj: data.mesaj || 'Hatalı Sicil No veya PIN!',
        };
      }
    } catch {
      // Offline / fallback
    }

    const gecerliSube = cleanSube === '0100' || cleanSube === '100';

    if (cleanSicil === '1001' && cleanPin === '192837' && gecerliSube) {
      return {
        basarili: true,
        personel: { ...DEMO_PERSONEL },
      };
    }

    if (cleanSicil === '1002' && cleanPin === '948201' && gecerliSube) {
      return {
        basarili: true,
        personel: { ...DEMO_PERSONEL_2 },
      };
    }

    return {
      basarili: false,
      mesaj: 'Hatalı Sicil No, PIN veya Şube Kodu! (Yetkili Sicil: 1001 veya 1002, Şube: 0100)',
    };
  },

  /**
   * Müşteri Arama & Listeleme (Authorization: Bearer <token>)
   */
  async musteriAra(sorgu: string = ''): Promise<PersonelMusteriOzeti[]> {
    const q = sorgu.trim();
    try {
      const url = q
        ? `${API_BASE_URL}/api/personel/musteriler?q=${encodeURIComponent(q)}`
        : `${API_BASE_URL}/api/personel/musteriler`;
      const response = await fetch(url, {
        method: 'GET',
        headers: getStaffAuthHeaders(false),
      });
      if (response.ok) {
        const data = await response.json();
        if (Array.isArray(data)) {
          return data;
        }
      }
    } catch {
      // Çevrimdışı demo listesine dön
    }

    const ql = q.toLowerCase();
    if (!ql) {
      return [...mockMusteriler];
    }

    return mockMusteriler.filter(
      (m: PersonelMusteriOzeti) =>
        m.tcNo.includes(ql) ||
        m.adSoyad.toLowerCase().includes(ql) ||
        m.hesapNo.includes(ql)
    );
  },

  /**
   * Yeni Müşteri Kaydı (Authorization: Bearer <token>)
   */
  async musteriEkle(istek: YeniMusteriIstegi): Promise<YeniMusteriCevabi> {
    const cleanTc = (istek.tcNo || '').replace(/[^0-9]/g, '');
    if (cleanTc.length !== 11) {
      return { basarili: false, mesaj: 'T.C. Kimlik Numarası 11 haneli olmalıdır.' };
    }

    if (!dogrulaTcKimlik(cleanTc)) {
      return { basarili: false, mesaj: 'Geçersiz T.C. Kimlik Numarası (Algoritmik kontrol başarısız)!' };
    }

    if (!istek.adSoyad || istek.adSoyad.trim().length < 3) {
      return { basarili: false, mesaj: 'Lütfen geçerli bir ad ve soyad giriniz.' };
    }

    if (!istek.sifre || istek.sifre.trim().length < 6) {
      return { basarili: false, mesaj: 'Dijital bankacılık PIN şifresi en az 6 hane olmalıdır.' };
    }

    const ilkBakiye = Number(istek.ilkBakiye) || 0;
    if (ilkBakiye < 0) {
      return { basarili: false, mesaj: 'Açılış bakiyesi negatif olamaz.' };
    }

    try {
      const response = await fetch(`${API_BASE_URL}/api/personel/musteri-ekle`, {
        method: 'POST',
        headers: getStaffAuthHeaders(true),
        body: JSON.stringify({
          tcNo: cleanTc,
          adSoyad: istek.adSoyad.trim(),
          telefon: (istek.telefon || '').trim(),
          adres: (istek.adres || '').trim(),
          pin: istek.sifre.trim(),
          ilkBakiye,
        }),
      });
      const data = await response.json().catch(() => ({}));
      if (response.ok && data.basarili) {
        return {
          basarili: true,
          mesaj: data.mesaj || `${istek.adSoyad.trim()} başarıyla Enkasa sistemine tanımlandı.`,
          musteri: data.musteri,
        };
      }
      if (response.status >= 400 && response.status < 500) {
        return { basarili: false, mesaj: data.mesaj || 'Müşteri kaydı reddedildi.' };
      }
    } catch {
      // Offline fallback below
    }

    const tcVarMi = mockMusteriler.some((m: PersonelMusteriOzeti) => m.tcNo === cleanTc);
    if (tcVarMi) {
      return { basarili: false, mesaj: 'Bu T.C. Kimlik Numarası ile kayıtlı bir müşteri zaten bulunmaktadır.' };
    }

    const yeniHesapNo = Math.floor(10000000 + Math.random() * 89999999).toString();
    const yeniIban = `TR33 0001 0000 0000 00${yeniHesapNo.slice(0, 4)} ${yeniHesapNo.slice(4)}`;

    const yeniMusteri: PersonelMusteriOzeti = {
      id: Date.now(),
      tcNo: cleanTc,
      adSoyad: istek.adSoyad.trim(),
      telefon: (istek.telefon || '').trim() || '0555 000 00 00',
      adres: (istek.adres || '').trim() || 'Kadıköy / İstanbul',
      hesapNo: yeniHesapNo,
      iban: yeniIban,
      bakiye: ilkBakiye,
      krediKartiAdet: 0,
      bankaKartiAdet: 0,
      krediKarti: null,
      bankaKarti: null,
    };

    mockMusteriler.unshift(yeniMusteri);

    return {
      basarili: true,
      mesaj: `${yeniMusteri.adSoyad} başarıyla Enkasa sistemine tanımlandı. Hesap No: ${yeniHesapNo}`,
      musteri: yeniMusteri,
    };
  },

  /**
   * Kart Basımı & Limit Tahsisi (Authorization: Bearer <token>)
   */
  async kartBas(istek: KartBasmaIstegi): Promise<KartBasmaCevabi> {
    try {
      const response = await fetch(`${API_BASE_URL}/api/personel/kart-bas`, {
        method: 'POST',
        headers: getStaffAuthHeaders(true),
        body: JSON.stringify({
          musteriId: istek.musteriId,
          kartTuru: istek.kartTuru === 'Kredi' ? 'KREDI' : 'BANKA',
          limit: istek.kartTuru === 'Kredi' ? Number(istek.limit) || 50000 : undefined,
        }),
      });
      const data = await response.json().catch(() => ({}));
      if (response.ok && data.basarili) {
        return {
          basarili: true,
          mesaj: data.mesaj || 'Enkasa Kart başarıyla basıldı.',
          kartNumarasi: data.kartNumarasi,
          kartTuru: istek.kartTuru,
          limit: data.limit,
          sonKullanma: data.sonKullanma,
          cvv: data.cvv,
        };
      }
      if (response.status >= 400 && response.status < 500) {
        return { basarili: false, mesaj: data.mesaj || 'Kart basımı reddedildi.' };
      }
    } catch {
      // Offline fallback below
    }

    const musteri = mockMusteriler.find((m: PersonelMusteriOzeti) => m.id === istek.musteriId);
    if (!musteri) {
      return { basarili: false, mesaj: 'Müşteri bulunamadı.' };
    }

    if (istek.kartTuru === 'Kredi') {
      const limit = Number(istek.limit) || 50000;
      const kartNo = uretLuhnKartNumarasi('Kredi');
      const yeniKrediKarti: KrediKartiBilgisi = {
        id: Date.now(),
        kartNumarasi: kartNo,
        limit,
        borc: 0,
        kullanilabilirLimit: limit,
        sonKullanma: '10/31',
        internetYetkisi: true,
        asgariTutar: 0,
      };

      musteri.krediKarti = yeniKrediKarti;
      musteri.krediKartiAdet = (musteri.krediKartiAdet || 0) + 1;

      return {
        basarili: true,
        mesaj: `${musteri.adSoyad} adına ${limit.toLocaleString('tr-TR')} TL limitli Enkasa Kart Combo Kredi Kartı basıldı.`,
        kartNumarasi: kartNo,
        kartTuru: 'Kredi',
        limit,
      };
    } else {
      const kartNo = uretLuhnKartNumarasi('Banka');
      const yeniBankaKarti: BankaKartiBilgisi = {
        id: Date.now(),
        kartNumarasi: kartNo,
        bagliHesapNo: musteri.hesapNo,
        sonKullanma: '10/31',
        internetYetkisi: true,
      };

      musteri.bankaKarti = yeniBankaKarti;
      musteri.bankaKartiAdet = (musteri.bankaKartiAdet || 0) + 1;

      return {
        basarili: true,
        mesaj: `${musteri.adSoyad} adına ${musteri.hesapNo} nolu hesaba bağlı Enkasa Kart Debit Kart basıldı.`,
        kartNumarasi: kartNo,
        kartTuru: 'Banka',
      };
    }
  },
};

export default PersonelApi;
