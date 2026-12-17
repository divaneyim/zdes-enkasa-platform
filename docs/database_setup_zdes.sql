-- ============================================================================
-- ENKASA & ZDES - BİRLEŞİK VERİTABANI KURULUM BETİĞİ
-- scripts/setup_zdes_db.ps1 uyumluluğu için korunmuştur.
-- Ayrı şema ve tohum dosyaları için: docs/01_schema_create.sql & docs/02_seed_demo.sql
-- ============================================================================

IF DB_ID('zdes_bank') IS NULL
BEGIN
    CREATE DATABASE zdes_bank;
    PRINT 'zdes_bank veritabani olusturuldu.';
END
GO

USE zdes_bank;
GO

IF OBJECT_ID('dbo.musteriler', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.musteriler (
        Id BIGINT IDENTITY(1,1) PRIMARY KEY,
        tcNo NVARCHAR(11) NOT NULL UNIQUE,
        adSoyad NVARCHAR(100) NOT NULL,
        adres NVARCHAR(250) NULL,
        telefon NVARCHAR(20) NULL,
        parola NVARCHAR(250) NOT NULL,
        bakiye DECIMAL(18,2) NOT NULL DEFAULT 0.00,
        durum INT NOT NULL DEFAULT 1,
        hesapNo NVARCHAR(20) NOT NULL UNIQUE,
        yanlisDeneme INT NOT NULL DEFAULT 0,
        CONSTRAINT CK_musteri_tc_uzunluk CHECK (LEN(tcNo) = 11)
    );
END
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_musteriler_hesapNo' AND object_id = OBJECT_ID('dbo.musteriler'))
    CREATE INDEX IX_musteriler_hesapNo ON dbo.musteriler(hesapNo);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_musteriler_tcNo' AND object_id = OBJECT_ID('dbo.musteriler'))
    CREATE INDEX IX_musteriler_tcNo ON dbo.musteriler(tcNo);
GO

IF OBJECT_ID('dbo.personeller', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.personeller (
        Id BIGINT IDENTITY(1,1) PRIMARY KEY,
        sicilNo VARCHAR(10) NOT NULL UNIQUE,
        tcNo NVARCHAR(11) NOT NULL UNIQUE,
        adSoyad NVARCHAR(100) NOT NULL,
        telefon NVARCHAR(20) NULL,
        parola NVARCHAR(250) NOT NULL,
        adres NVARCHAR(250) NULL,
        unvan NVARCHAR(50) NOT NULL,
        rol VARCHAR(30) NOT NULL,
        subeKodu VARCHAR(10) NOT NULL DEFAULT '0100',
        yanlisDeneme INT NOT NULL DEFAULT 0,
        durum INT NOT NULL DEFAULT 1,
        CONSTRAINT CK_personel_tc_uzunluk CHECK (LEN(tcNo) = 11)
    );
END
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_personeller_tcNo' AND object_id = OBJECT_ID('dbo.personeller'))
    CREATE INDEX IX_personeller_tcNo ON dbo.personeller(tcNo);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_personeller_sicilNo' AND object_id = OBJECT_ID('dbo.personeller'))
    CREATE INDEX IX_personeller_sicilNo ON dbo.personeller(sicilNo);
GO

IF OBJECT_ID('dbo.islemler', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.islemler (
        Id BIGINT IDENTITY(1,1) PRIMARY KEY,
        musteriId BIGINT NOT NULL REFERENCES dbo.musteriler(Id),
        islemTuru NVARCHAR(50) NOT NULL,
        tutar DECIMAL(18,2) NOT NULL,
        karsiHesapNo NVARCHAR(50) NULL,
        islemTarihi DATETIME NOT NULL DEFAULT GETDATE(),
        sonBakiye DECIMAL(18,2) NOT NULL
    );
END
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_islemler_musteriId' AND object_id = OBJECT_ID('dbo.islemler'))
    CREATE INDEX IX_islemler_musteriId ON dbo.islemler(musteriId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_islemler_TekilIade' AND object_id = OBJECT_ID('dbo.islemler'))
    CREATE UNIQUE INDEX UX_islemler_TekilIade ON dbo.islemler(karsiHesapNo) WHERE islemTuru = 'SANAL_POS_IADE' AND karsiHesapNo IS NOT NULL;
GO

IF OBJECT_ID('dbo.krediKartlari', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.krediKartlari (
        Id BIGINT IDENTITY(1,1) PRIMARY KEY,
        musteriId BIGINT NOT NULL REFERENCES dbo.musteriler(Id),
        kartNumarasi NVARCHAR(16) NOT NULL UNIQUE,
        sonKullanmaAy INT NOT NULL,
        sonKullanmaYil INT NOT NULL,
        cvvHash NVARCHAR(250) NOT NULL,
        kartLimiti DECIMAL(18,2) NOT NULL DEFAULT 0.00,
        borc DECIMAL(18,2) NOT NULL DEFAULT 0.00,
        sonOdemeTarihi DATETIME NULL,
        durum INT NOT NULL DEFAULT 1,
        olusturmaTarihi DATETIME NOT NULL DEFAULT GETDATE(),
        CONSTRAINT CK_kk_kartNo_uzunluk CHECK (LEN(kartNumarasi) = 16),
        CONSTRAINT CK_kk_ay CHECK (sonKullanmaAy BETWEEN 1 AND 12)
    );
END
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_krediKartlari_kartNumarasi' AND object_id = OBJECT_ID('dbo.krediKartlari'))
    CREATE INDEX IX_krediKartlari_kartNumarasi ON dbo.krediKartlari(kartNumarasi);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_krediKartlari_AktifMusteri' AND object_id = OBJECT_ID('dbo.krediKartlari'))
    CREATE UNIQUE INDEX UX_krediKartlari_AktifMusteri ON dbo.krediKartlari(musteriId) WHERE durum = 1;
GO

IF OBJECT_ID('dbo.bankaKartlari', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.bankaKartlari (
        Id BIGINT IDENTITY(1,1) PRIMARY KEY,
        musteriId BIGINT NOT NULL REFERENCES dbo.musteriler(Id),
        kartNumarasi NVARCHAR(16) NOT NULL UNIQUE,
        sonKullanmaAy INT NOT NULL,
        sonKullanmaYil INT NOT NULL,
        cvvHash NVARCHAR(250) NOT NULL,
        durum INT NOT NULL DEFAULT 1,
        olusturmaTarihi DATETIME NOT NULL DEFAULT GETDATE(),
        CONSTRAINT CK_bk_kartNo_uzunluk CHECK (LEN(kartNumarasi) = 16),
        CONSTRAINT CK_bk_ay CHECK (sonKullanmaAy BETWEEN 1 AND 12)
    );
END
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_bankaKartlari_kartNumarasi' AND object_id = OBJECT_ID('dbo.bankaKartlari'))
    CREATE INDEX IX_bankaKartlari_kartNumarasi ON dbo.bankaKartlari(kartNumarasi);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_bankaKartlari_AktifMusteri' AND object_id = OBJECT_ID('dbo.bankaKartlari'))
    CREATE UNIQUE INDEX UX_bankaKartlari_AktifMusteri ON dbo.bankaKartlari(musteriId) WHERE durum = 1;
GO

IF OBJECT_ID('dbo.muhasebe_hesap_plani', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.muhasebe_hesap_plani (
        hesapKodu VARCHAR(20) PRIMARY KEY,
        hesapAdi NVARCHAR(100) NOT NULL,
        hesapTuru VARCHAR(20) NOT NULL,
        paraBirimi VARCHAR(3) NOT NULL DEFAULT 'TRY'
    );
END
GO

IF OBJECT_ID('dbo.muhasebe_fisleri', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.muhasebe_fisleri (
        id INT IDENTITY(1,1) PRIMARY KEY,
        fisNo VARCHAR(64) UNIQUE NOT NULL,
        referansTuru VARCHAR(30) NOT NULL,
        referansId VARCHAR(64) NULL,
        toplamBorc DECIMAL(18,2) NOT NULL,
        toplamAlacak DECIMAL(18,2) NOT NULL,
        olusturmaTarihi DATETIME NOT NULL DEFAULT GETDATE(),
        CONSTRAINT CK_muhasebe_fisleri_denge CHECK (toplamBorc = toplamAlacak)
    );
END
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_muhasebe_fisleri_fisNo' AND object_id = OBJECT_ID('dbo.muhasebe_fisleri'))
    CREATE INDEX IX_muhasebe_fisleri_fisNo ON dbo.muhasebe_fisleri(fisNo);
GO

IF OBJECT_ID('dbo.muhasebe_satirlari', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.muhasebe_satirlari (
        id INT IDENTITY(1,1) PRIMARY KEY,
        fisId INT NOT NULL FOREIGN KEY REFERENCES dbo.muhasebe_fisleri(id),
        hesapKodu VARCHAR(20) NOT NULL FOREIGN KEY REFERENCES dbo.muhasebe_hesap_plani(hesapKodu),
        borc DECIMAL(18,2) NOT NULL DEFAULT 0,
        alacak DECIMAL(18,2) NOT NULL DEFAULT 0,
        aciklama NVARCHAR(250) NULL,
        CONSTRAINT CK_satir_pozitif CHECK (borc >= 0 AND alacak >= 0 AND (borc > 0 OR alacak > 0)),
        CONSTRAINT CK_satir_tek_taraf CHECK ((borc > 0 AND alacak = 0) OR (alacak > 0 AND borc = 0))
    );
END
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_muhasebe_satirlari_fisId' AND object_id = OBJECT_ID('dbo.muhasebe_satirlari'))
    CREATE INDEX IX_muhasebe_satirlari_fisId ON dbo.muhasebe_satirlari(fisId);
GO

IF OBJECT_ID('dbo.onay_talepleri', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.onay_talepleri (
        id INT IDENTITY(1,1) PRIMARY KEY,
        talepTuru VARCHAR(50) NOT NULL,
        referansId VARCHAR(50) NOT NULL,
        talepDetayi NVARCHAR(MAX) NULL,
        makerPersonelId BIGINT NOT NULL REFERENCES dbo.personeller(Id),
        checkerPersonelId BIGINT NULL REFERENCES dbo.personeller(Id),
        durum VARCHAR(20) NOT NULL DEFAULT 'BEKLEMEDE',
        olusturmaTarihi DATETIME NOT NULL DEFAULT GETDATE(),
        onayTarihi DATETIME NULL,
        redNedeni NVARCHAR(250) NULL,
        CONSTRAINT CK_maker_checker_farkli CHECK (checkerPersonelId IS NULL OR makerPersonelId <> checkerPersonelId)
    );
END
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_onay_talepleri_durum' AND object_id = OBJECT_ID('dbo.onay_talepleri'))
    CREATE INDEX IX_onay_talepleri_durum ON dbo.onay_talepleri(durum);
GO

-- Seed Data (Idempotent)
IF NOT EXISTS (SELECT 1 FROM dbo.muhasebe_hesap_plani WHERE hesapKodu = '100')
    INSERT INTO dbo.muhasebe_hesap_plani VALUES ('100', N'Fiziksel Kasa Hesabı', 'AKTIF', 'TRY');
IF NOT EXISTS (SELECT 1 FROM dbo.muhasebe_hesap_plani WHERE hesapKodu = '102')
    INSERT INTO dbo.muhasebe_hesap_plani VALUES ('102', N'Banka Kredi ve Likidite Hesabı', 'AKTIF', 'TRY');
IF NOT EXISTS (SELECT 1 FROM dbo.muhasebe_hesap_plani WHERE hesapKodu = '108')
    INSERT INTO dbo.muhasebe_hesap_plani VALUES ('108', N'POS Takas ve Transit Hesabı', 'AKTIF', 'TRY');
IF NOT EXISTS (SELECT 1 FROM dbo.muhasebe_hesap_plani WHERE hesapKodu = '300')
    INSERT INTO dbo.muhasebe_hesap_plani VALUES ('300', N'Müşteri Vadesiz Mevduat Yükümlülüğü', 'PASIF', 'TRY');
IF NOT EXISTS (SELECT 1 FROM dbo.muhasebe_hesap_plani WHERE hesapKodu = '301')
    INSERT INTO dbo.muhasebe_hesap_plani VALUES ('301', N'ZDES Sanal POS Alacakları', 'PASIF', 'TRY');
ELSE
    UPDATE dbo.muhasebe_hesap_plani SET hesapAdi = N'ZDES Sanal POS Alacakları' WHERE hesapKodu = '301' AND hesapAdi <> N'ZDES Sanal POS Alacakları';
IF NOT EXISTS (SELECT 1 FROM dbo.muhasebe_hesap_plani WHERE hesapKodu = '600')
    INSERT INTO dbo.muhasebe_hesap_plani VALUES ('600', N'Banka Komisyon ve İşlem Gelirleri', 'GELIR', 'TRY');

IF NOT EXISTS (SELECT 1 FROM dbo.personeller WHERE sicilNo = '1001')
    INSERT INTO dbo.personeller (sicilNo, tcNo, adSoyad, telefon, parola, adres, unvan, rol, subeKodu, durum, yanlisDeneme)
    VALUES ('1001', '11111111110', N'Kemal Arı', '0532 111 00 10', '100000:MFJ3F1k2WMQViyjQ7Vm+Hw==:jdrJpkg/0kx2/KkWld5fNfT9jvsRpj2f9Tg0ZHyDcbE=', N'Kadıköy Şubesi', N'Gişe Yetkilisi', 'GISE_PERSONELI', '0100', 1, 0);

IF NOT EXISTS (SELECT 1 FROM dbo.personeller WHERE sicilNo = '1002')
    INSERT INTO dbo.personeller (sicilNo, tcNo, adSoyad, telefon, parola, adres, unvan, rol, subeKodu, durum, yanlisDeneme)
    VALUES ('1002', '22222222220', N'Zeynep Kaya', '0532 222 00 20', '100000:zQCFjf66UonACFfoEc6uFw==:P9iRxNyTHuCLhcYCAUYBTuzoo682eIzR6HNHba9Ncfk=', N'Kadıköy Şubesi', N'Şube Müdürü', 'SUBE_MUDURU', '0100', 1, 0);

IF NOT EXISTS (SELECT 1 FROM dbo.musteriler WHERE hesapNo = '900001')
    INSERT INTO dbo.musteriler (tcNo, adSoyad, adres, telefon, parola, bakiye, durum, hesapNo, yanlisDeneme)
    VALUES ('10000000146', N'ZDES Teknoloji A.Ş.', N'Levent Finans Merkezi No:1, Beşiktaş / İstanbul', '0850 333 00 00', '100000:YGzDY8IaRrJ3DMGTM9Da4Q==:Zix2OxRkf9HAvZ6Sij3fmEYa88rEPJfgti9IwHOMV+M=', 250000.00, 1, '900001', 0);
ELSE
    UPDATE dbo.musteriler SET adSoyad = N'ZDES Teknoloji A.Ş.' WHERE hesapNo = '900001' AND adSoyad <> N'ZDES Teknoloji A.Ş.';

IF NOT EXISTS (SELECT 1 FROM dbo.musteriler WHERE hesapNo = '100001')
    INSERT INTO dbo.musteriler (tcNo, adSoyad, adres, telefon, parola, bakiye, durum, hesapNo, yanlisDeneme)
    VALUES ('12345678901', N'Can Demir', N'Moda Caddesi No:42, Kadıköy / İstanbul', '0532 999 88 77', '100000:hgndAzZpPhi/EHnIAMeUcg==:DAb1FuBCF7lUctkdOeLF6cfG3f/0ikyLW+Qq0BFscG0=', 45000.00, 1, '100001', 0);

DECLARE @canId BIGINT = (SELECT Id FROM dbo.musteriler WHERE hesapNo = '100001');
IF @canId IS NOT NULL
BEGIN
    IF NOT EXISTS (SELECT 1 FROM dbo.krediKartlari WHERE kartNumarasi = '9999000000000004')
       AND NOT EXISTS (SELECT 1 FROM dbo.krediKartlari WHERE musteriId = @canId AND durum = 1)
        INSERT INTO dbo.krediKartlari (musteriId, kartNumarasi, sonKullanmaAy, sonKullanmaYil, cvvHash, kartLimiti, borc, sonOdemeTarihi, durum)
        VALUES (@canId, '9999000000000004', 12, 2030, '100000:zgTXQHy3vSCqN/kLAUIKyg==:YuXCbWZejhOfeOgi39xn6upHYHie3yIR7UD//88rcd0=', 50000.00, 0.00, DATEADD(month, 1, GETDATE()), 1);

    IF NOT EXISTS (SELECT 1 FROM dbo.bankaKartlari WHERE kartNumarasi = '9998000000000005')
       AND NOT EXISTS (SELECT 1 FROM dbo.bankaKartlari WHERE musteriId = @canId AND durum = 1)
        INSERT INTO dbo.bankaKartlari (musteriId, kartNumarasi, sonKullanmaAy, sonKullanmaYil, cvvHash, durum)
        VALUES (@canId, '9998000000000005', 12, 2030, '100000:zgTXQHy3vSCqN/kLAUIKyg==:YuXCbWZejhOfeOgi39xn6upHYHie3yIR7UD//88rcd0=', 1);
END
GO
