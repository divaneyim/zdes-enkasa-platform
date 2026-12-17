using System;
using System.Collections.Generic;

namespace ZDES.Core.Modeller
{
    public class HesapPlani
    {
        public string HesapKodu { get; set; } = string.Empty;
        public string HesapAdi { get; set; } = string.Empty;
        public string HesapTuru { get; set; } = string.Empty; // AKTIF, PASIF, GELIR, GIDER
        public string ParaBirimi { get; set; } = "TRY";
    }

    public class MuhasebeFisi
    {
        public int Id { get; set; }
        public string FisNo { get; set; } = string.Empty;
        public string ReferansTuru { get; set; } = string.Empty; // PARA_CEKME, PARA_YATIRMA, HAVALE, SANAL_POS_TAHSILAT, IADE
        public string? ReferansId { get; set; }
        public decimal ToplamBorc { get; set; }
        public decimal ToplamAlacak { get; set; }
        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
        public List<MuhasebeSatiri> Satirlar { get; set; } = new List<MuhasebeSatiri>();
    }

    public class MuhasebeSatiri
    {
        public int Id { get; set; }
        public int FisId { get; set; }
        public string HesapKodu { get; set; } = string.Empty;
        public decimal Borc { get; set; }
        public decimal Alacak { get; set; }
        public string? Aciklama { get; set; }
    }

    public class OnayTalebi
    {
        public int Id { get; set; }
        public string TalepTuru { get; set; } = string.Empty; // BLOKAJ_KALDIRMA, MUSTERI_SIL, YUKSEK_LIMIT
        public string ReferansId { get; set; } = string.Empty;
        public string? TalepDetayi { get; set; }
        public long MakerPersonelId { get; set; }
        public string? MakerPersonelAd { get; set; }
        public long? CheckerPersonelId { get; set; }
        public string? CheckerPersonelAd { get; set; }
        public string Durum { get; set; } = "BEKLEMEDE"; // BEKLEMEDE, ONAYLANDI, REDDEDILDI
        public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
        public DateTime? OnayTarihi { get; set; }
        public string? RedNedeni { get; set; }
    }
}
