/**
 * Enkasa Mobil Finansal & API Tip Tanımları
 */

export interface MusteriProfili {
  id: number;
  tcNo: string;
  adSoyad: string;
  hesapNo: string;
  bakiye: number;
  iban: string;
}

export interface KrediKartiBilgisi {
  id: number;
  kartNumarasi: string;
  limit: number;
  borc: number;
  kullanilabilirLimit: number;
  sonKullanma: string;
  internetYetkisi: boolean;
  asgariTutar: number;
  cvv?: string;
}

export interface BankaKartiBilgisi {
  id: number;
  kartNumarasi: string;
  bagliHesapNo: string;
  sonKullanma: string;
  internetYetkisi: boolean;
  cvv?: string;
}

export interface HesapHareketi {
  id: number;
  tarih: string;
  aciklama: string;
  tutar: number;
  tur: 'GelenHavale' | 'GidenHavale' | 'PosHarcama' | 'KartOdeme' | 'FastTransfer';
  islemYonu: 'Alacak' | 'Borc'; // Alacak: +, Borc: -
  karsiHesap?: string;
  referansNo?: string;
}

export interface HesapOzetiResponse {
  id: number;
  tcNo: string;
  adSoyad: string;
  hesapNo: string;
  bakiye: number;
  iban: string;
  krediKarti: KrediKartiBilgisi | null;
  bankaKarti: BankaKartiBilgisi | null;
  sonIslemler: HesapHareketi[];
}

export interface GirisIstegi {
  tcNo: string;
  parola: string;
}

export interface GirisCevabi {
  basarili: boolean;
  musteriId?: number;
  adSoyad?: string;
  hesapNo?: string;
  bakiye?: number;
  mesaj?: string;
  bloke?: boolean;
}

export interface FastTransferIstegi {
  musteriId: number;
  aliciIbanVeyaHesap: string;
  aliciAdSoyad: string;
  tutar: number;
  aciklama: string;
  kaynakHesapNo: string;
}

export interface FastTransferCevabi {
  basarili: boolean;
  yeniBakiye: number;
  dekontNo: string;
  mesaj: string;
}

export interface KartBorcOdeIstegi {
  musteriId: number;
  kartId: number;
  tutar: number;
  kaynakHesapNo: string;
}

export interface KartBorcOdeCevabi {
  basarili: boolean;
  yeniBorc: number;
  yeniBakiye: number;
  dekontNo: string;
  mesaj: string;
}

export interface DekontDetayi {
  dekontNo: string;
  islemTipi: string;
  tarihSaat: string;
  gonderenAdSoyad: string;
  gonderenHesapNo: string;
  gonderenIban: string;
  aliciAdSoyad: string;
  aliciHesapVeyaIban: string;
  tutar: number;
  masrafTutar: number; // 0.00 TL Enkasa FAST
  aciklama: string;
  defterFisiRef: string;
}

