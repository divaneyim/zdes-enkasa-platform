-- ============================================================================
-- ENKASA & ZDES - IDEMPOTENT DEMO VERİ TOHUMLAMA BETİĞİ (02)
-- Önkoşul: Önce docs/01_schema_create.sql çalıştırılmış olmalıdır.
-- Not: Tüm PIN ve CVV değerleri 100.000 iterasyonlu PBKDF2-SHA256 hashidir.
--      Birden fazla kez çalıştırıldığında mükerrer kayıt üretmez.
-- ============================================================================

USE zdes_bank;
GO

-- 1. Tekdüzen Muhasebe Hesap Planı
IF NOT EXISTS (SELECT 1 FROM dbo.muhasebe_hesap_plani WHERE hesapKodu = '100')
    INSERT INTO dbo.muhasebe_hesap_plani (hesapKodu, hesapAdi, hesapTuru, paraBirimi) VALUES ('100', N'Fiziksel Kasa Hesabı', 'AKTIF', 'TRY');

IF NOT EXISTS (SELECT 1 FROM dbo.muhasebe_hesap_plani WHERE hesapKodu = '102')
    INSERT INTO dbo.muhasebe_hesap_plani (hesapKodu, hesapAdi, hesapTuru, paraBirimi) VALUES ('102', N'Banka Kredi ve Likidite Hesabı', 'AKTIF', 'TRY');

IF NOT EXISTS (SELECT 1 FROM dbo.muhasebe_hesap_plani WHERE hesapKodu = '108')
    INSERT INTO dbo.muhasebe_hesap_plani (hesapKodu, hesapAdi, hesapTuru, paraBirimi) VALUES ('108', N'POS Takas ve Transit Hesabı', 'AKTIF', 'TRY');

IF NOT EXISTS (SELECT 1 FROM dbo.muhasebe_hesap_plani WHERE hesapKodu = '300')
    INSERT INTO dbo.muhasebe_hesap_plani (hesapKodu, hesapAdi, hesapTuru, paraBirimi) VALUES ('300', N'Müşteri Vadesiz Mevduat Yükümlülüğü', 'PASIF', 'TRY');

IF NOT EXISTS (SELECT 1 FROM dbo.muhasebe_hesap_plani WHERE hesapKodu = '301')
    INSERT INTO dbo.muhasebe_hesap_plani (hesapKodu, hesapAdi, hesapTuru, paraBirimi) VALUES ('301', N'ZDES Sanal POS Alacakları', 'PASIF', 'TRY');
ELSE
    UPDATE dbo.muhasebe_hesap_plani SET hesapAdi = N'ZDES Sanal POS Alacakları' WHERE hesapKodu = '301' AND hesapAdi <> N'ZDES Sanal POS Alacakları';

IF NOT EXISTS (SELECT 1 FROM dbo.muhasebe_hesap_plani WHERE hesapKodu = '600')
    INSERT INTO dbo.muhasebe_hesap_plani (hesapKodu, hesapAdi, hesapTuru, paraBirimi) VALUES ('600', N'Banka Komisyon ve İşlem Gelirleri', 'GELIR', 'TRY');
GO

-- 2. Demo Personel Kayıtları (RBAC: Gişe Yetkilisi & Şube Müdürü)
-- Gişe Personeli Kemal Arı (Sicil: 1001, TCKN: 11111111110, Demo PIN: 192837, Rol: GISE_PERSONELI)
IF NOT EXISTS (SELECT 1 FROM dbo.personeller WHERE sicilNo = '1001')
BEGIN
    INSERT INTO dbo.personeller (sicilNo, tcNo, adSoyad, telefon, parola, adres, unvan, rol, subeKodu, durum, yanlisDeneme)
    VALUES ('1001', '11111111110', N'Kemal Arı', '0532 111 00 10', '100000:MFJ3F1k2WMQViyjQ7Vm+Hw==:jdrJpkg/0kx2/KkWld5fNfT9jvsRpj2f9Tg0ZHyDcbE=', N'Kadıköy Şubesi', N'Gişe Yetkilisi', 'GISE_PERSONELI', '0100', 1, 0);
END

-- Şube Müdürü Zeynep Kaya (Sicil: 1002, TCKN: 22222222220, Demo PIN: 948201, Rol: SUBE_MUDURU)
IF NOT EXISTS (SELECT 1 FROM dbo.personeller WHERE sicilNo = '1002')
BEGIN
    INSERT INTO dbo.personeller (sicilNo, tcNo, adSoyad, telefon, parola, adres, unvan, rol, subeKodu, durum, yanlisDeneme)
    VALUES ('1002', '22222222220', N'Zeynep Kaya', '0532 222 00 20', '100000:zQCFjf66UonACFfoEc6uFw==:P9iRxNyTHuCLhcYCAUYBTuzoo682eIzR6HNHba9Ncfk=', N'Kadıköy Şubesi', N'Şube Müdürü', 'SUBE_MUDURU', '0100', 1, 0);
END
GO

-- 3. Demo Kurumsal Üye İşyeri & Bireysel Müşteri Kayıtları
-- ZDES Kurumsal Satıcı Hesabı (HesapNo: 900001, TCKN/VKN: 10000000146)
IF NOT EXISTS (SELECT 1 FROM dbo.musteriler WHERE hesapNo = '900001')
BEGIN
    INSERT INTO dbo.musteriler (tcNo, adSoyad, adres, telefon, parola, bakiye, durum, hesapNo, yanlisDeneme)
    VALUES ('10000000146', N'ZDES Teknoloji A.Ş.', N'Levent Finans Merkezi No:1, Beşiktaş / İstanbul', '0850 333 00 00', '100000:YGzDY8IaRrJ3DMGTM9Da4Q==:Zix2OxRkf9HAvZ6Sij3fmEYa88rEPJfgti9IwHOMV+M=', 250000.00, 1, '900001', 0);
END
ELSE
BEGIN
    UPDATE dbo.musteriler
    SET adSoyad = N'ZDES Teknoloji A.Ş.',
        adres = N'Levent Finans Merkezi No:1, Beşiktaş / İstanbul'
    WHERE hesapNo = '900001'
      AND (adSoyad <> N'ZDES Teknoloji A.Ş.' OR ISNULL(adres, '') <> N'Levent Finans Merkezi No:1, Beşiktaş / İstanbul');
END

-- Bireysel Müşteri Can Demir (HesapNo: 100001, TCKN: 12345678901, Demo PIN: 584920)
IF NOT EXISTS (SELECT 1 FROM dbo.musteriler WHERE hesapNo = '100001')
BEGIN
    INSERT INTO dbo.musteriler (tcNo, adSoyad, adres, telefon, parola, bakiye, durum, hesapNo, yanlisDeneme)
    VALUES ('12345678901', N'Can Demir', N'Moda Caddesi No:42, Kadıköy / İstanbul', '0532 999 88 77', '100000:hgndAzZpPhi/EHnIAMeUcg==:DAb1FuBCF7lUctkdOeLF6cfG3f/0ikyLW+Qq0BFscG0=', 45000.00, 1, '100001', 0);
END
GO

-- 4. Demo Kart Kayıtları (Can Demir: Kredi Kartı 9999...0004 & Debit Kart 9998...0005, Demo CVV: 123, SKT: 12/2030)
DECLARE @canId BIGINT = (SELECT Id FROM dbo.musteriler WHERE hesapNo = '100001');

IF @canId IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM dbo.krediKartlari WHERE kartNumarasi = '9999000000000004')
       AND NOT EXISTS (SELECT 1 FROM dbo.krediKartlari WHERE musteriId = @canId AND durum = 1)
    BEGIN
        INSERT INTO dbo.krediKartlari (musteriId, kartNumarasi, sonKullanmaAy, sonKullanmaYil, cvvHash, kartLimiti, borc, sonOdemeTarihi, durum)
        VALUES (@canId, '9999000000000004', 12, 2030, '100000:zgTXQHy3vSCqN/kLAUIKyg==:YuXCbWZejhOfeOgi39xn6upHYHie3yIR7UD//88rcd0=', 50000.00, 0.00, DATEADD(month, 1, GETDATE()), 1);
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.bankaKartlari WHERE kartNumarasi = '9998000000000005')
       AND NOT EXISTS (SELECT 1 FROM dbo.bankaKartlari WHERE musteriId = @canId AND durum = 1)
    BEGIN
        INSERT INTO dbo.bankaKartlari (musteriId, kartNumarasi, sonKullanmaAy, sonKullanmaYil, cvvHash, durum)
        VALUES (@canId, '9998000000000005', 12, 2030, '100000:zgTXQHy3vSCqN/kLAUIKyg==:YuXCbWZejhOfeOgi39xn6upHYHie3yIR7UD//88rcd0=', 1);
    END
END
GO

PRINT 'Enkasa & ZDES demo tohum verileri (idempotent) tamamlandi.';
GO
