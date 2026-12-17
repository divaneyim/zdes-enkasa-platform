/**
 * Enkasa Şube Operasyonları & Banka Veri Tipleri
 */

export interface PersonelProfili {
  sicilNo: string;
  adSoyad: string;
  unvan: string;
  subeKodu: string;
  subeAdi: string;
}

export interface PersonelGirisIstegi {
  sicilVeyaTc: string;
  pin: string;
  subeKodu: string;
}

export interface PersonelGirisCevabi {
  basarili: boolean;
  mesaj?: string;
  personel?: PersonelProfili;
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

export interface PersonelMusteriOzeti {
  id: number;
  tcNo: string;
  adSoyad: string;
  telefon?: string;
  adres?: string;
  hesapNo: string;
  iban: string;
  bakiye: number;
  krediKartiAdet: number;
  bankaKartiAdet: number;
  krediKarti?: KrediKartiBilgisi | null;
  bankaKarti?: BankaKartiBilgisi | null;
}

export interface YeniMusteriIstegi {
  tcNo: string;
  adSoyad: string;
  telefon: string;
  adres: string;
  ilkBakiye: number;
  sifre: string;
}

export interface YeniMusteriCevabi {
  basarili: boolean;
  mesaj: string;
  musteri?: PersonelMusteriOzeti;
}

export interface KartBasmaIstegi {
  musteriId: number;
  kartTuru: 'Kredi' | 'Banka';
  limit?: number;
}

export interface KartBasmaCevabi {
  basarili: boolean;
  mesaj: string;
  kartNumarasi?: string;
  kartTuru?: 'Kredi' | 'Banka';
  limit?: number;
  sonKullanma?: string;
  cvv?: string;
}
