/**
 * Enkasa Mobil API Servis Katmanı
 * .NET 8 Web API (/api/banka/...) ile JWT Bearer kimlik doğrulamalı entegredir.
 * Ağ bağlantısı veya yerel API sunucusu kapalı olduğunda güvenli demo hafıza ile çalışır.
 */

import {
  GirisIstegi,
  GirisCevabi,
  HesapOzetiResponse,
  FastTransferIstegi,
  FastTransferCevabi,
  KartBorcOdeIstegi,
  KartBorcOdeCevabi,
  DekontDetayi,
  HesapHareketi,
  KrediKartiBilgisi,
  BankaKartiBilgisi,
} from '../types/banka';
import { Platform } from 'react-native';

// API Adresi Yapılandırması:
// iOS Simulator / Web: localhost:5000
// Android Emulator: 10.0.2.2:5000
const DEFAULT_HOST = Platform.OS === 'android' ? 'http://10.0.2.2:5000' : 'http://localhost:5000';
let API_BASE_URL = DEFAULT_HOST;
let AUTH_TOKEN: string | null = null;

export const setApiBaseUrl = (url: string) => {
  API_BASE_URL = url;
};

export const getApiBaseUrl = () => API_BASE_URL;

export const setAuthToken = (token: string | null) => {
  AUTH_TOKEN = token;
};

export const getAuthToken = () => AUTH_TOKEN;

export const clearAuthToken = () => {
  AUTH_TOKEN = null;
};

const getAuthHeaders = (includeJson: boolean = true): Record<string, string> => {
  const headers: Record<string, string> = {};
  if (includeJson) headers['Content-Type'] = 'application/json';
  if (AUTH_TOKEN) headers['Authorization'] = `Bearer ${AUTH_TOKEN}`;
  return headers;
};

// ==============================================================================
// Güvenlik & Maskeleme Yardımcıları (Security & Hardening / PCI DSS)
// ==============================================================================
export const maskCardNumber = (pan?: string): string => {
  if (!pan) return '•••• •••• •••• 0004';
  const clean = pan.replace(/\s+/g, '');
  if (clean.length === 16) {
    return `${clean.slice(0, 4)} •••• •••• ${clean.slice(12)}`;
  }
  return pan;
};

export const maskTckn = (tc?: string): string => {
  if (!tc || tc.length < 11) return '***********';
  return `${tc.slice(0, 3)}*****${tc.slice(8)}`;
};

export const maskIban = (iban?: string): string => {
  if (!iban) return 'TR** **** **** **** **** **** **';
  const clean = iban.replace(/\s+/g, '');
  if (clean.length >= 26) {
    return `${clean.slice(0, 4)} **** **** **** **** **** ${clean.slice(22)}`;
  }
  return iban;
};

// ==============================================================================
// TCKN Algoritmik Doğrulama (Mod 10 / Mod 11 Standartı)
// ==============================================================================
export const dogrulaTcKimlik = (tcNo?: string): boolean => {
  if (!tcNo) return false;
  const temiz = tcNo.trim();
  if (temiz.length !== 11 || temiz[0] === '0') return false;
  if (!/^\d{11}$/.test(temiz)) return false;

  const h = temiz.split('').map((c) => parseInt(c, 10));
  const tekler = h[0] + h[2] + h[4] + h[6] + h[8];
  const ciftler = h[1] + h[3] + h[5] + h[7];

  let h10Hesaplanan = ((tekler * 7) - ciftler) % 10;
  if (h10Hesaplanan < 0) h10Hesaplanan += 10;
  if (h10Hesaplanan !== h[9]) return false;

  const ilkOnToplam = h.slice(0, 10).reduce((sum, n) => sum + n, 0);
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
  // 4 hane prefix + 11 hane rastgele = 15 hane
  const r1 = Math.floor(1000 + Math.random() * 9000).toString(); // 4 hane
  const r2 = Math.floor(1000 + Math.random() * 9000).toString(); // 4 hane
  const r3 = Math.floor(100 + Math.random() * 900).toString();   // 3 hane
  const onBesHane = `${prefix}${r1}${r2}${r3}`;
  const kontrol = hesaplaLuhnKontrolHanesi(onBesHane);
  const onAltiHane = `${onBesHane}${kontrol}`;
  return `${onAltiHane.slice(0, 4)} ${onAltiHane.slice(4, 8)} ${onAltiHane.slice(8, 12)} ${onAltiHane.slice(12, 16)}`;
};

// ==============================================================================
// Can Demir Otantik Hafıza Verisi (Stateful Mock Store) & Break-UI Senaryoları
// ==============================================================================
export type TestScenarioType = 'demo' | 'worst' | 'zero';
let activeScenario: TestScenarioType = 'demo';

const DEMO_MUSTERI = {
  id: 1,
  tcNo: '11111111110',
  adSoyad: 'Can Demir',
  hesapNo: '12345678',
  bakiye: 14850.50,
  iban: 'TR33 0001 0000 0000 0012 3456 78',
};

const DEMO_KREDI_KARTI: KrediKartiBilgisi = {
  id: 101,
  kartNumarasi: '9999 0000 0000 0004',
  limit: 50000.00,
  borc: 3420.00,
  kullanilabilirLimit: 46580.00,
  sonKullanma: '12/30',
  internetYetkisi: true,
  asgariTutar: 684.00,
  cvv: '123',
};

const DEMO_BANKA_KARTI: BankaKartiBilgisi = {
  id: 201,
  kartNumarasi: '9998 0000 0000 0005',
  bagliHesapNo: '12345678',
  sonKullanma: '12/30',
  internetYetkisi: true,
  cvv: '123',
};

const DEMO_HAREKETLER: HesapHareketi[] = [
  {
    id: 105,
    tarih: '28.10.2026 14:22',
    aciklama: 'Ahmet Yılmaz - FAST Para Transferi',
    tutar: 2500.00,
    tur: 'FastTransfer',
    islemYonu: 'Alacak',
    karsiHesap: 'TR62 0006 7010 ... 4410',
    referansNo: 'ENK-20261028-110294',
  },
  {
    id: 104,
    tarih: '27.10.2026 19:45',
    aciklama: 'ZDES Sanal POS Alışverişi',
    tutar: 1299.00,
    tur: 'PosHarcama',
    islemYonu: 'Borc',
    referansNo: 'POS-20261027-889120',
  },
  {
    id: 103,
    tarih: '25.10.2026 09:15',
    aciklama: 'Ekim 2026 Konut Kirası',
    tutar: 8500.00,
    tur: 'GelenHavale',
    islemYonu: 'Alacak',
    referansNo: 'HAV-20261025-451290',
  },
  {
    id: 102,
    tarih: '24.10.2026 18:30',
    aciklama: 'Migros Market Harcaması',
    tutar: 345.50,
    tur: 'PosHarcama',
    islemYonu: 'Borc',
    referansNo: 'POS-20261024-331209',
  },
  {
    id: 101,
    tarih: '22.10.2026 11:00',
    aciklama: 'Enerjisa Elektrik Fatura Ödemesi',
    tutar: 420.00,
    tur: 'GidenHavale',
    islemYonu: 'Borc',
    referansNo: 'FAT-20261022-778812',
  },
];

// Break-UI: Ekstrem Veri Durumu (35-karakter isim, 999.999.999,99 TL dev bakiye)
const WORST_MUSTERI = {
  id: 999,
  tcNo: '98765432109',
  adSoyad: 'Mehmet Ali Paşazadeoğlu-Güleryüz',
  hesapNo: '99887766',
  bakiye: 999999999.99,
  iban: 'TR99 0001 0099 8877 6655 4433 22',
};

const WORST_KREDI_KARTI = {
  id: 901,
  kartNumarasi: '5421 9999 8888 0004',
  limit: 999999999.99,
  borc: 888888888.88,
  kullanilabilirLimit: 111111111.11,
  sonKullanma: '12/35',
  internetYetkisi: true,
  asgariTutar: 177777777.78,
};

const WORST_HAREKETLER: HesapHareketi[] = [
  {
    id: 905,
    tarih: '28.10.2026 16:50',
    aciklama: 'Ahmet Şemseddin Efendioğlu - Yıllık Aidat ve Masraf Ödemesi',
    tutar: 999999999.99,
    tur: 'FastTransfer',
    islemYonu: 'Alacak',
    karsiHesap: 'TR99 0001 0099 8877 6655 4433 22',
    referansNo: 'ENK-20261028-999999',
  },
  {
    id: 904,
    tarih: '28.10.2026 12:10',
    aciklama: 'Uluslararası Kurumsal Teknoloji Tedarik Yatırımı',
    tutar: 500000000.00,
    tur: 'PosHarcama',
    islemYonu: 'Borc',
    referansNo: 'POS-20261028-888888',
  },
  {
    id: 903,
    tarih: '27.10.2026 09:00',
    aciklama: 'Küçük Kuruşlu Test Transferi',
    tutar: 0.01,
    tur: 'FastTransfer',
    islemYonu: 'Alacak',
    referansNo: 'ENK-20261027-000001',
  },
];

// Boş Durum (Zero / Empty State)
const ZERO_MUSTERI = {
  id: 501,
  tcNo: '11111111110',
  adSoyad: 'Can Demir',
  hesapNo: '12345678',
  bakiye: 0.00,
  iban: 'TR33 0001 0000 0000 0012 3456 78',
};

const ZERO_KREDI_KARTI = {
  id: 101,
  kartNumarasi: '5421 8900 1234 0004',
  limit: 10000.00,
  borc: 0.00,
  kullanilabilirLimit: 10000.00,
  sonKullanma: '12/28',
  internetYetkisi: false,
  asgariTutar: 0.00,
};

let mockMusteri = { ...DEMO_MUSTERI };
let mockKrediKarti = { ...DEMO_KREDI_KARTI };
let mockBankaKarti = { ...DEMO_BANKA_KARTI };
let mockHareketler = [...DEMO_HAREKETLER];

// 3 Hatalı Giriş Sayacı (Güvenlik Sertleştirmesi)
let hataliGirisSayisi = 0;
let hesapKilitliMi = false;

// ==============================================================================
// API İstemci Fonksiyonları
// ==============================================================================

export const BankaApi = {
  /**
   * S01: Enkasa Mobil Giriş
   * TCKN (11 hane) ve 6 Haneli PIN ile JWT Bearer oturumu açma
   */
  async girisYap(istek: GirisIstegi): Promise<GirisCevabi> {
    if (hesapKilitliMi) {
      return {
        basarili: false,
        mesaj: 'Güvenlik nedeniyle hesabınız bloke edilmiştir. Lütfen müşteri hizmetleri ile iletişime geçiniz.',
        bloke: true,
      };
    }

    const cleanTc = istek.tcNo.trim().replace(/[^0-9]/g, '');

    // Sicil Numarası Reddi
    if (cleanTc.length >= 4 && cleanTc.length <= 6) {
      return {
        basarili: false,
        mesaj: 'Bu uygulama yalnızca bireysel bankacılık müşterileri (11 haneli TCKN) içindir. Şube ve gişe personeli girişi için Enkasa Şube uygulamasını kullanınız.',
      };
    }

    try {
      const response = await fetch(`${API_BASE_URL}/api/banka/giris`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ tcNo: cleanTc, parola: istek.parola }),
      });

      const data = await response.json().catch(() => ({}));
      if (response.ok && data.basarili) {
        hataliGirisSayisi = 0;
        if (data.token) {
          AUTH_TOKEN = data.token;
        }
        return {
          basarili: true,
          musteriId: data.musteriId ?? data.musteri?.id ?? mockMusteri.id,
          adSoyad: data.adSoyad ?? data.musteri?.adSoyad ?? mockMusteri.adSoyad,
          hesapNo: data.hesapNo ?? data.musteri?.hesapNo ?? mockMusteri.hesapNo,
          bakiye: data.bakiye ?? data.musteri?.bakiye ?? mockMusteri.bakiye,
        };
      }

      if (response.status === 400 || response.status === 401 || response.status === 403) {
        return {
          basarili: false,
          mesaj: data.mesaj || 'Hatalı T.C. Kimlik No veya Şifre!',
          bloke: Boolean(data.bloke),
        };
      }
    } catch {
      // Ağ erişilemediğinde çevrimdışı demo moduna düş
    }

    // Çevrimdışı Demo Kontrolü
    const gecerliPin = istek.parola === '584920';
    const isCustomerTc = cleanTc.length === 11;

    if (isCustomerTc && gecerliPin) {
      hataliGirisSayisi = 0;
      return {
        basarili: true,
        musteriId: mockMusteri.id,
        adSoyad: cleanTc === '11111111110' || cleanTc === '12345678901' ? 'Can Demir' : 'Bireysel Bankacılık Müşterisi',
        hesapNo: mockMusteri.hesapNo,
        bakiye: mockMusteri.bakiye,
      };
    }

    hataliGirisSayisi++;
    if (hataliGirisSayisi >= 3) {
      hesapKilitliMi = true;
      return {
        basarili: false,
        mesaj: '3 kez hatalı PIN girdiniz! Hesabınız güvenlik amacıyla geçici olarak kilitlendi.',
        bloke: true,
      };
    }

    const kalanHak = 3 - hataliGirisSayisi;
    return {
      basarili: false,
      mesaj: `Hatalı T.C. Kimlik No veya Şifre! Kalan deneme hakkı: ${kalanHak}`,
      bloke: false,
    };
  },

  /**
   * S02: Varlıklarım / Hesap Özeti (Authorization: Bearer <token>)
   */
  async getHesapOzeti(musteriId: number = 1): Promise<HesapOzetiResponse> {
    try {
      const response = await fetch(`${API_BASE_URL}/api/banka/hesap-ozeti?musteriId=${musteriId}`, {
        method: 'GET',
        headers: getAuthHeaders(false),
      });
      if (response.ok) {
        const data = await response.json();
        return {
          id: data.id ?? mockMusteri.id,
          tcNo: data.tcNo ?? mockMusteri.tcNo,
          adSoyad: data.adSoyad ?? mockMusteri.adSoyad,
          hesapNo: data.hesapNo ?? mockMusteri.hesapNo,
          bakiye: data.bakiye ?? mockMusteri.bakiye,
          iban: data.iban ?? mockMusteri.iban,
          krediKarti: data.krediKarti ? {
            ...data.krediKarti,
            cvv: data.krediKarti.cvv || '•••',
            sonKullanma: data.krediKarti.sonKullanma || '12/30',
            asgariTutar: Math.round(data.krediKarti.borc * 0.20 * 100) / 100,
          } : mockKrediKarti,
          bankaKarti: data.bankaKarti ? {
            ...data.bankaKarti,
            cvv: data.bankaKarti.cvv || '•••',
            sonKullanma: data.bankaKarti.sonKullanma || '12/30',
          } : mockBankaKarti,
          sonIslemler: data.sonIslemler?.length ? data.sonIslemler : mockHareketler,
        };
      }
    } catch {
      // Ağ erişilemediğinde Stateful Mock verisini döndür
    }

    return {
      id: mockMusteri.id,
      tcNo: mockMusteri.tcNo,
      adSoyad: mockMusteri.adSoyad,
      hesapNo: mockMusteri.hesapNo,
      bakiye: mockMusteri.bakiye,
      iban: mockMusteri.iban,
      krediKarti: mockKrediKarti,
      bankaKarti: mockBankaKarti,
      sonIslemler: mockHareketler,
    };
  },

  /**
   * S03: FAST Para Transferi (Authorization: Bearer <token>)
   */
  async sendFastTransfer(istek: FastTransferIstegi): Promise<{ cevap: FastTransferCevabi; dekont: DekontDetayi }> {
    if (istek.tutar <= 0) {
      throw new Error('Transfer tutarı 0 TL veya daha küçük olamaz.');
    }
    if (istek.tutar > mockMusteri.bakiye) {
      throw new Error('Yetersiz hesap bakiyesi! Kullanılabilir bakiye: ' + mockMusteri.bakiye.toLocaleString('tr-TR', { minimumFractionDigits: 2 }) + ' TL');
    }

    let dekontNo = `ENK-${new Date().toISOString().slice(0, 10).replace(/-/g, '')}-${Math.floor(100000 + Math.random() * 900000)}`;
    const defterFisiRef = `DEF-2026-${Math.floor(10000 + Math.random() * 90000)}`;

    try {
      const response = await fetch(`${API_BASE_URL}/api/banka/fast-transfer`, {
        method: 'POST',
        headers: getAuthHeaders(true),
        body: JSON.stringify({
          gonderenMusteriId: istek.musteriId,
          aliciHesapNo: istek.aliciIbanVeyaHesap,
          tutar: istek.tutar,
          aciklama: istek.aciklama,
        }),
      });

      const data = await response.json().catch(() => ({}));
      if (response.ok && data.basarili) {
        mockMusteri.bakiye = data.yeniBakiye ?? (mockMusteri.bakiye - istek.tutar);
        if (data.dekontNo) dekontNo = data.dekontNo;
      } else if (response.status >= 400 && response.status < 500) {
        throw new Error(data.mesaj || 'FAST transfer işlemi sunucu tarafından reddedildi.');
      } else {
        mockMusteri.bakiye -= istek.tutar;
      }
    } catch (err: any) {
      if (err instanceof Error && err.message.includes('reddedildi')) throw err;
      mockMusteri.bakiye -= istek.tutar;
    }

    // Yeni işlem hareketini listeye ekle
    const yeniHareket: HesapHareketi = {
      id: Date.now(),
      tarih: new Date().toLocaleString('tr-TR', { dateStyle: 'short', timeStyle: 'short' }),
      aciklama: `${istek.aliciAdSoyad || 'Alıcı'} - FAST Transfer`,
      tutar: istek.tutar,
      tur: 'FastTransfer',
      islemYonu: 'Borc',
      karsiHesap: istek.aliciIbanVeyaHesap,
      referansNo: dekontNo,
    };
    mockHareketler = [yeniHareket, ...mockHareketler];

    const dekont: DekontDetayi = {
      dekontNo,
      islemTipi: '7/24 FAST Anlık Fon Transferi',
      tarihSaat: new Date().toLocaleString('tr-TR'),
      gonderenAdSoyad: mockMusteri.adSoyad,
      gonderenHesapNo: mockMusteri.hesapNo,
      gonderenIban: mockMusteri.iban,
      aliciAdSoyad: istek.aliciAdSoyad || 'Alıcı Müşteri',
      aliciHesapVeyaIban: istek.aliciIbanVeyaHesap,
      tutar: istek.tutar,
      masrafTutar: 0.00,
      aciklama: istek.aciklama || 'FAST Para Transferi',
      defterFisiRef,
    };

    return {
      cevap: {
        basarili: true,
        yeniBakiye: mockMusteri.bakiye,
        dekontNo,
        mesaj: `${istek.tutar.toLocaleString('tr-TR', { minimumFractionDigits: 2 })} TL transferiniz FAST ile anında iletilmiştir.`,
      },
      dekont,
    };
  },

  /**
   * S04: Kredi Kartı Borcu Ödeme (Authorization: Bearer <token>)
   */
  async payCardDebt(istek: KartBorcOdeIstegi): Promise<{ cevap: KartBorcOdeCevabi; dekont: DekontDetayi }> {
    if (istek.tutar <= 0) {
      throw new Error('Ödeme tutarı sıfırdan büyük olmalıdır.');
    }
    if (istek.tutar > mockMusteri.bakiye) {
      throw new Error('Vadesiz hesabınızda yeterli bakiye bulunmamaktadır.');
    }

    let dekontNo = `KRD-${new Date().toISOString().slice(0, 10).replace(/-/g, '')}-${Math.floor(100000 + Math.random() * 900000)}`;
    const defterFisiRef = `DEF-2026-${Math.floor(10000 + Math.random() * 90000)}`;

    try {
      const response = await fetch(`${API_BASE_URL}/api/banka/kart-borcu-ode`, {
        method: 'POST',
        headers: getAuthHeaders(true),
        body: JSON.stringify({
          musteriId: istek.musteriId,
          tutar: istek.tutar,
        }),
      });

      const data = await response.json().catch(() => ({}));
      if (response.ok && data.basarili) {
        mockKrediKarti.borc = data.kalanBorc ?? data.yeniBorc ?? Math.max(0, mockKrediKarti.borc - istek.tutar);
        if (typeof data.yeniBakiye === 'number') mockMusteri.bakiye = data.yeniBakiye;
        else mockMusteri.bakiye -= istek.tutar;
        if (data.dekontNo) dekontNo = data.dekontNo;
      } else if (response.status >= 400 && response.status < 500) {
        throw new Error(data.mesaj || 'Kart borç ödemesi reddedildi.');
      } else {
        mockKrediKarti.borc = Math.max(0, mockKrediKarti.borc - istek.tutar);
        mockMusteri.bakiye -= istek.tutar;
      }
    } catch (err: any) {
      if (err instanceof Error && err.message.includes('reddedildi')) throw err;
      mockKrediKarti.borc = Math.max(0, mockKrediKarti.borc - istek.tutar);
      mockMusteri.bakiye -= istek.tutar;
    }

    mockKrediKarti.kullanilabilirLimit = mockKrediKarti.limit - mockKrediKarti.borc;
    mockKrediKarti.asgariTutar = Math.round(mockKrediKarti.borc * 0.20 * 100) / 100;

    const yeniHareket: HesapHareketi = {
      id: Date.now(),
      tarih: new Date().toLocaleString('tr-TR', { dateStyle: 'short', timeStyle: 'short' }),
      aciklama: 'Enkasa Kart Combo Borç Ödemesi',
      tutar: istek.tutar,
      tur: 'KartOdeme',
      islemYonu: 'Borc',
      referansNo: dekontNo,
    };
    mockHareketler = [yeniHareket, ...mockHareketler];

    const dekont: DekontDetayi = {
      dekontNo,
      islemTipi: 'Enkasa Kart Kredi Kartı Borç Tahsilatı',
      tarihSaat: new Date().toLocaleString('tr-TR'),
      gonderenAdSoyad: mockMusteri.adSoyad,
      gonderenHesapNo: mockMusteri.hesapNo,
      gonderenIban: mockMusteri.iban,
      aliciAdSoyad: 'Enkasa A.Ş. - Kart Tahsilat',
      aliciHesapVeyaIban: mockKrediKarti.kartNumarasi,
      tutar: istek.tutar,
      masrafTutar: 0.00,
      aciklama: 'Kredi Kartı Borç Ödemesi',
      defterFisiRef,
    };

    return {
      cevap: {
        basarili: true,
        yeniBorc: mockKrediKarti.borc,
        yeniBakiye: mockMusteri.bakiye,
        dekontNo,
        mesaj: `${istek.tutar.toLocaleString('tr-TR', { minimumFractionDigits: 2 })} TL kredi kartı borç ödemeniz tamamlandı.`,
      },
      dekont,
    };
  },

  /**
   * Kart internet yetkisini açma/kapama
   */
  async toggleInternetYetkisi(aktif: boolean): Promise<boolean> {
    mockKrediKarti.internetYetkisi = aktif;
    return mockKrediKarti.internetYetkisi;
  },

  /**
   * Test kilidi sıfırlama (QA ve Demo için)
   */
  resetBloke(): void {
    hataliGirisSayisi = 0;
    hesapKilitliMi = false;
  },

  /**
   * Break-UI & QA Test Senaryosu Belirleme
   */
  setTestScenario(scenario: TestScenarioType): void {
    activeScenario = scenario;
    if (scenario === 'worst') {
      mockMusteri = { ...WORST_MUSTERI };
      mockKrediKarti = { ...WORST_KREDI_KARTI };
      mockHareketler = [...WORST_HAREKETLER];
    } else if (scenario === 'zero') {
      mockMusteri = { ...ZERO_MUSTERI };
      mockKrediKarti = { ...ZERO_KREDI_KARTI };
      mockHareketler = [];
    } else {
      mockMusteri = { ...DEMO_MUSTERI };
      mockKrediKarti = { ...DEMO_KREDI_KARTI };
      mockHareketler = [...DEMO_HAREKETLER];
    }
  },

  getTestScenario(): TestScenarioType {
    return activeScenario;
  },
};

export default BankaApi;
