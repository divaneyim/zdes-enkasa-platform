using System.Collections.Generic;

namespace ZDES.Core.Modeller
{
    public class UrunTanimi
    {
        public string Id { get; set; } = string.Empty;
        public string Ad { get; set; } = string.Empty;
        public string Kategori { get; set; } = string.Empty; // Telefon, Bilgisayar, Tablet, Saat, Ses
        public decimal BirimFiyat { get; set; }
        public string ResimUrl { get; set; } = string.Empty;
        public string Aciklama { get; set; } = string.Empty;
        public string DetayAciklama { get; set; } = string.Empty;
        public List<string> Renkler { get; set; } = new List<string>();
        public List<string> Kapasiteler { get; set; } = new List<string>();
        public Dictionary<string, string> RenkGorselleri { get; set; } = new Dictionary<string, string>();
        public Dictionary<string, decimal> KapasiteFiyatFarki { get; set; } = new Dictionary<string, decimal>();
        public Dictionary<string, string> TeknikOzellikler { get; set; } = new Dictionary<string, string>();
        public int StokAdedi { get; set; } = 10;
    }

    public class SepetKalemi
    {
        public string UrunId { get; set; } = string.Empty;
        public string? SeciliRenk { get; set; }
        public string? SeciliKapasite { get; set; }
        public int Adet { get; set; } = 1;
    }

    public class SepetHesaplamaIstegi
    {
        public List<SepetKalemi> Kalemler { get; set; } = new List<SepetKalemi>();
    }

    public class SepetHesaplamaSonucu
    {
        public decimal AraToplam { get; set; } // KDV Hariç Matrah
        public decimal KdvTutari { get; set; } // %20 KDV Dahil tutardan ayrıştırılan KDV
        public decimal KargoUcreti { get; set; } = 0.00m; // Standart Ücretsiz Kargo
        public decimal NetToplam { get; set; } // KDV Dahil ödenecek toplam
        public List<SepetKalemiDetayi> Kalemler { get; set; } = new List<SepetKalemiDetayi>();
    }

    public class SepetKalemiDetayi
    {
        public string UrunId { get; set; } = string.Empty;
        public string UrunAdi { get; set; } = string.Empty;
        public int Adet { get; set; }
        public decimal BirimFiyat { get; set; }
        public decimal ToplamFiyat { get; set; }
        public string? SeciliRenk { get; set; }
        public string? SeciliKapasite { get; set; }
    }
}
