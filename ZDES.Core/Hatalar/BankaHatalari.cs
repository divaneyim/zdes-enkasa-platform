using System;

namespace ZDES.Core.Hatalar
{
    public class LedgerImbalanceException : Exception
    {
        public decimal ToplamBorc { get; }
        public decimal ToplamAlacak { get; }
        public decimal Fark { get; }

        public LedgerImbalanceException(decimal toplamBorc, decimal toplamAlacak)
            : base($"Cift tarafli muhasebe defterinde denge bozuldu! Toplam Borc: {toplamBorc:N2} TL, Toplam Alacak: {toplamAlacak:N2} TL. Fark: {Math.Abs(toplamBorc - toplamAlacak):N2} TL.")
        {
            ToplamBorc = toplamBorc;
            ToplamAlacak = toplamAlacak;
            Fark = Math.Abs(toplamBorc - toplamAlacak);
        }
    }

    public class YetkisizOnayException : Exception
    {
        public long MakerPersonelId { get; }
        public long CheckerPersonelId { get; }

        public YetkisizOnayException(long makerPersonelId, long checkerPersonelId, string mesaj)
            : base(mesaj)
        {
            MakerPersonelId = makerPersonelId;
            CheckerPersonelId = checkerPersonelId;
        }
    }

    public class BankaIslemException : Exception
    {
        public BankaIslemException(string mesaj) : base(mesaj) { }
        public BankaIslemException(string mesaj, Exception inner) : base(mesaj, inner) { }
    }
}
