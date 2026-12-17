using System;
using System.Drawing;
using System.Windows.Forms;
using ZDES.Core.Dogrulama;
using ZDES.Core.Hatalar;
using ZDES.Core.Modeller;
using ZDES.Core.Servisler;

namespace ZDES.Banka.Personel
{
    public class PersonelAnaForm : Form
    {
        private readonly IPersonelServisi _personelServisi = new PersonelServisi();
        private readonly IMakerCheckerServisi _makerCheckerServisi = new MakerCheckerServisi();

        private readonly long _personelId;
        private readonly string _sicilNo;
        private readonly string _adSoyad;
        private readonly string _unvan;
        private readonly string _rol; // GISE_PERSONELI, SUBE_MUDURU
        private readonly string _subeKodu;

        private static readonly Color EnkasaIndigo = Color.FromArgb(55, 48, 163);
        private static readonly Color EnkasaIndigoDark = Color.FromArgb(40, 35, 128);
        private static readonly Color EnkasaEmerald = Color.FromArgb(6, 95, 70);
        private static readonly Color EnkasaSlate = Color.FromArgb(15, 23, 42);
        private static readonly Color EnkasaDanger = Color.FromArgb(185, 28, 28);

        // Sekme 1 Kontrolleri
        private TextBox txtAraTc = null!;
        private Panel pnlMusteriDetay = null!;
        private Label lblDetayTc = null!;
        private Label lblDetayAd = null!;
        private Label lblDetayHesap = null!;
        private Label lblDetayBakiye = null!;
        private Label lblDetayDurum = null!;
        private Button btnBlokeTalep = null!;
        private Button btnSilTalep = null!;
        private Musteri? _seciliMusteri;

        // Sekme 2 Kontrolleri
        private TextBox txtYeniTc = null!;
        private TextBox txtYeniAd = null!;
        private TextBox txtYeniTel = null!;
        private TextBox txtYeniAdres = null!;
        private TextBox txtYeniPin = null!;
        private Label lblYeniBilgi = null!;

        // Sekme 3 Kontrolleri
        private Label lblKartMusteriBilgi = null!;
        private NumericUpDown numKartLimit = null!;
        private Panel pnlKartOnizleme = null!;
        private Label lblKartOnizlemeNo = null!;
        private Label lblKartOnizlemeTur = null!;
        private Label lblKartOnizlemeSkt = null!;

        // Sekme 4 Kontrolleri
        private DataGridView gridOnaylar = null!;
        private Button btnOnayla = null!;
        private Button btnReddet = null!;
        private Panel pnlYetkiUyari = null!;

        public PersonelAnaForm(long personelId, string sicilNo, string adSoyad, string unvan, string rol, string subeKodu)
        {
            _personelId = personelId;
            _sicilNo = sicilNo;
            _adSoyad = adSoyad;
            _unvan = unvan;
            _rol = rol;
            _subeKodu = subeKodu;
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = $"Enkasa Şube Portalı — {_unvan} (Sicil: {_sicilNo})";
            this.Size = new Size(1020, 740);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(245, 246, 250);
            this.Font = new Font("Segoe UI", 10F);

            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 85,
                BackColor = EnkasaIndigo
            };

            var lblLogo = new Label
            {
                Text = "ENKASA ŞUBE",
                Font = new Font("Segoe UI", 20F, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(25, 14)
            };

            var lblPersonel = new Label
            {
                Text = $"{_adSoyad}  |  Sicil: {_sicilNo}  |  Şube: {_subeKodu} Kadıköy",
                Font = new Font("Segoe UI", 10.5F),
                ForeColor = Color.FromArgb(224, 231, 255),
                AutoSize = true,
                Location = new Point(27, 48)
            };

            bool isMudur = (_rol == "SUBE_MUDURU");
            var lblRozet = new Label
            {
                Text = isMudur ? "★ ŞUBE MÜDÜRÜ (CHECKER)" : "● GİŞE YETKİLİSİ (MAKER)",
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = isMudur ? Color.FromArgb(253, 224, 71) : Color.FromArgb(224, 242, 254),
                BackColor = EnkasaIndigoDark,
                Padding = new Padding(8, 4, 8, 4),
                AutoSize = true,
                Location = new Point(620, 28)
            };

            var btnCikis = new Button
            {
                Text = "GÜVENLİ ÇIKIŞ",
                Location = new Point(850, 24),
                Size = new Size(130, 36),
                BackColor = EnkasaIndigoDark,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnCikis.FlatAppearance.BorderSize = 0;
            btnCikis.Click += (s, e) => this.Close();

            header.Controls.Add(lblLogo);
            header.Controls.Add(lblPersonel);
            header.Controls.Add(lblRozet);
            header.Controls.Add(btnCikis);
            this.Controls.Add(header);

            var tabControl = new TabControl
            {
                Dock = DockStyle.Fill,
                Padding = new Point(16, 8),
                Font = new Font("Segoe UI", 10.5F, FontStyle.Bold)
            };

            var tabArama = new TabPage("Müşteri Arama & Durum");
            tabArama.Font = new Font("Segoe UI", 10F);
            tabArama.BackColor = Color.FromArgb(245, 246, 250);
            InsaSekmeArama(tabArama);
            tabControl.TabPages.Add(tabArama);

            var tabYeni = new TabPage("Yeni Müşteri Kaydı (6 Haneli PIN)");
            tabYeni.Font = new Font("Segoe UI", 10F);
            tabYeni.BackColor = Color.FromArgb(245, 246, 250);
            InsaSekmeYeniMusteri(tabYeni);
            tabControl.TabPages.Add(tabYeni);

            var tabKart = new TabPage("Enkasa Kart Basım Masası");
            tabKart.Font = new Font("Segoe UI", 10F);
            tabKart.BackColor = Color.FromArgb(245, 246, 250);
            InsaSekmeKart(tabKart);
            tabControl.TabPages.Add(tabKart);

            var tabOnay = new TabPage(isMudur ? "Dört Göz Onay Havuzu (Müdür Yetkisi)" : "Dört Göz Onay Havuzu (İzleme)");
            tabOnay.Font = new Font("Segoe UI", 10F);
            tabOnay.BackColor = Color.FromArgb(245, 246, 250);
            InsaSekmeOnay(tabOnay);
            tabControl.TabPages.Add(tabOnay);

            this.Controls.Add(tabControl);
            tabControl.BringToFront();

            tabControl.SelectedIndexChanged += (s, e) =>
            {
                if (tabControl.SelectedIndex == 3)
                {
                    OnayHavuzunuYenile();
                }
            };
        }

        #region Sekme 1: Müşteri Arama & Durum Yönetimi
        private void InsaSekmeArama(TabPage tab)
        {
            var pnlSearch = new Panel
            {
                Location = new Point(25, 20),
                Size = new Size(950, 70),
                BackColor = Color.White
            };

            var lblAra = new Label
            {
                Text = "T.C. Kimlik No:",
                Location = new Point(20, 24),
                AutoSize = true,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold)
            };

            txtAraTc = new TextBox
            {
                Location = new Point(135, 21),
                Size = new Size(260, 29),
                MaxLength = 11,
                Font = new Font("Segoe UI", 11F)
            };

            var btnAra = new Button
            {
                Text = "MÜŞTERİYİ SORGULA",
                Location = new Point(410, 19),
                Size = new Size(190, 33),
                BackColor = EnkasaIndigo,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnAra.FlatAppearance.BorderSize = 0;
            btnAra.Click += BtnAra_Click;

            pnlSearch.Controls.Add(lblAra);
            pnlSearch.Controls.Add(txtAraTc);
            pnlSearch.Controls.Add(btnAra);
            tab.Controls.Add(pnlSearch);

            pnlMusteriDetay = new Panel
            {
                Location = new Point(25, 105),
                Size = new Size(950, 460),
                BackColor = Color.White,
                Visible = false
            };

            var lblBaslik = new Label
            {
                Text = "MÜŞTERİ BİLGİ KARTI",
                Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                ForeColor = EnkasaSlate,
                Location = new Point(25, 20),
                AutoSize = true
            };

            lblDetayTc = new Label { Location = new Point(25, 65), AutoSize = true, Font = new Font("Segoe UI", 11F) };
            lblDetayAd = new Label { Location = new Point(25, 100), AutoSize = true, Font = new Font("Segoe UI", 11F, FontStyle.Bold) };
            lblDetayHesap = new Label { Location = new Point(25, 135), AutoSize = true, Font = new Font("Segoe UI", 11F) };
            lblDetayBakiye = new Label { Location = new Point(25, 170), AutoSize = true, Font = new Font("Segoe UI", 12F, FontStyle.Bold), ForeColor = EnkasaEmerald };
            lblDetayDurum = new Label { Location = new Point(25, 210), AutoSize = true, Font = new Font("Segoe UI", 11F, FontStyle.Bold) };

            btnBlokeTalep = new Button
            {
                Text = "Bloke Kaldırma Talebi Aç (Maker)",
                Location = new Point(25, 270),
                Size = new Size(270, 44),
                BackColor = EnkasaIndigo,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnBlokeTalep.FlatAppearance.BorderSize = 0;
            btnBlokeTalep.Click += BtnBlokeTalep_Click;

            btnSilTalep = new Button
            {
                Text = "Müşteri Hesabı Kapatma Talebi Aç (Maker)",
                Location = new Point(315, 270),
                Size = new Size(300, 44),
                BackColor = EnkasaDanger,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnSilTalep.FlatAppearance.BorderSize = 0;
            btnSilTalep.Click += BtnSilTalep_Click;

            pnlMusteriDetay.Controls.Add(lblBaslik);
            pnlMusteriDetay.Controls.Add(lblDetayTc);
            pnlMusteriDetay.Controls.Add(lblDetayAd);
            pnlMusteriDetay.Controls.Add(lblDetayHesap);
            pnlMusteriDetay.Controls.Add(lblDetayBakiye);
            pnlMusteriDetay.Controls.Add(lblDetayDurum);
            pnlMusteriDetay.Controls.Add(btnBlokeTalep);
            pnlMusteriDetay.Controls.Add(btnSilTalep);

            tab.Controls.Add(pnlMusteriDetay);
        }

        private void BtnAra_Click(object? sender, EventArgs e)
        {
            string tc = txtAraTc.Text.Trim();
            if (string.IsNullOrEmpty(tc))
            {
                MessageBox.Show("Lütfen T.C. Kimlik No giriniz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                _seciliMusteri = _personelServisi.MusteriAra(tc);
                if (_seciliMusteri == null)
                {
                    pnlMusteriDetay.Visible = false;
                    MessageBox.Show("Belirtilen T.C. Kimlik No'ya ait müşteri bulunamadı.", "Kayıt Yok", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                lblDetayTc.Text = $"T.C. Kimlik No: {_seciliMusteri.TcNo}";
                lblDetayAd.Text = $"Müşteri Ad Soyad: {_seciliMusteri.AdSoyad}";
                lblDetayHesap.Text = $"Hesap Numarası: {_seciliMusteri.HesapNo}";
                lblDetayBakiye.Text = $"Vadesiz Bakiye: {_seciliMusteri.Bakiye:N2} TL";

                bool aktif = (_seciliMusteri.Durum == 1);
                lblDetayDurum.Text = aktif ? "Hesap Durumu: AKTİF (Kullanılabilir)" : $"Hesap Durumu: BLOKE / PASİF (Hatalı Deneme: {_seciliMusteri.YanlisDeneme})";
                lblDetayDurum.ForeColor = aktif ? EnkasaEmerald : EnkasaDanger;

                btnBlokeTalep.Enabled = !aktif;

                pnlMusteriDetay.Visible = true;
                lblKartMusteriBilgi.Text = $"Kart Basılacak Müşteri: {_seciliMusteri.AdSoyad} (TC: {_seciliMusteri.TcNo})";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Müşteri sorgulama hatası: " + ex.Message, "Enkasa Şube", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnBlokeTalep_Click(object? sender, EventArgs e)
        {
            if (_seciliMusteri == null) return;

            try
            {
                int talepId = _personelServisi.BlokeKaldirTalepEt(_seciliMusteri.Id, _personelId, $"{_seciliMusteri.AdSoyad} kimlik teyidi yapıldı, bloke kaldırma talep edildi.");
                MessageBox.Show(
                    $"Bloke kaldırma onay talebi oluşturuldu!\n\nTalep No: #{talepId}\n\nDört Göz İlkesi: Şube Müdürü 'Dört Göz Onay Havuzu' sekmesinden bu talebi onaylamalıdır.",
                    "Maker Talebi İletildi",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Talep oluşturulamadı: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnSilTalep_Click(object? sender, EventArgs e)
        {
            if (_seciliMusteri == null) return;

            var onay = MessageBox.Show(
                $"{_seciliMusteri.AdSoyad} isimli müşterinin hesabının kapatılması için Şube Müdürü onayına talep gönderilsin mi?",
                "Müşteri Kapatma Talebi",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (onay != DialogResult.Yes) return;

            try
            {
                int talepId = _personelServisi.MusteriSilTalepEt(_seciliMusteri.Id, _personelId, $"{_seciliMusteri.AdSoyad} hesabının kapatılması talep edildi.");
                MessageBox.Show(
                    $"Müşteri kapatma onay talebi oluşturuldu!\n\nTalep No: #{talepId}\n\nDört Göz Onay Havuzunda beklemektedir.",
                    "Maker Talebi İletildi",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Talep oluşturulamadı: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        #endregion

        #region Sekme 2: Yeni Müşteri Kaydı (6 Haneli Nümerik PIN)
        private void InsaSekmeYeniMusteri(TabPage tab)
        {
            var pnlForm = new Panel
            {
                Location = new Point(25, 20),
                Size = new Size(640, 530),
                BackColor = Color.White,
                Padding = new Padding(25)
            };

            var lblBaslik = new Label
            {
                Text = "YENİ ENKASA HESAP AÇILIŞ FORMU",
                Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                ForeColor = EnkasaSlate,
                Location = new Point(25, 18),
                AutoSize = true
            };
            pnlForm.Controls.Add(lblBaslik);

            int y = 60;

            pnlForm.Controls.Add(new Label { Text = "T.C. Kimlik Numarası (11 Hane):", Location = new Point(25, y), AutoSize = true, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) });
            txtYeniTc = new TextBox { Location = new Point(25, y + 25), Size = new Size(560, 29), MaxLength = 11, Font = new Font("Segoe UI", 11F) };
            pnlForm.Controls.Add(txtYeniTc);
            y += 65;

            pnlForm.Controls.Add(new Label { Text = "Adı Soyadı:", Location = new Point(25, y), AutoSize = true, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) });
            txtYeniAd = new TextBox { Location = new Point(25, y + 25), Size = new Size(560, 29), Font = new Font("Segoe UI", 11F) };
            pnlForm.Controls.Add(txtYeniAd);
            y += 65;

            pnlForm.Controls.Add(new Label { Text = "Telefon Numarası:", Location = new Point(25, y), AutoSize = true, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) });
            txtYeniTel = new TextBox { Location = new Point(25, y + 25), Size = new Size(560, 29), Font = new Font("Segoe UI", 11F) };
            pnlForm.Controls.Add(txtYeniTel);
            y += 65;

            pnlForm.Controls.Add(new Label { Text = "İkametgah Adresi:", Location = new Point(25, y), AutoSize = true, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) });
            txtYeniAdres = new TextBox { Location = new Point(25, y + 25), Size = new Size(560, 29), Font = new Font("Segoe UI", 11F) };
            pnlForm.Controls.Add(txtYeniAdres);
            y += 65;

            pnlForm.Controls.Add(new Label { Text = "İlk Giriş Şifresi (Tam 6 Haneli Nümerik PIN):", Location = new Point(25, y), AutoSize = true, Font = new Font("Segoe UI", 9.5F, FontStyle.Bold) });
            txtYeniPin = new TextBox { Location = new Point(25, y + 25), Size = new Size(560, 29), MaxLength = 6, PasswordChar = '●', Font = new Font("Segoe UI", 12F) };
            pnlForm.Controls.Add(txtYeniPin);
            y += 65;

            lblYeniBilgi = new Label
            {
                Location = new Point(25, y),
                Size = new Size(560, 32),
                ForeColor = EnkasaDanger,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Visible = false
            };
            pnlForm.Controls.Add(lblYeniBilgi);
            y += 35;

            var btnKaydet = new Button
            {
                Text = "MÜŞTERİ HESABINI OLUŞTUR  ➔",
                Location = new Point(25, y),
                Size = new Size(560, 48),
                BackColor = EnkasaIndigo,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnKaydet.FlatAppearance.BorderSize = 0;
            btnKaydet.Click += BtnYeniMusteriKaydet_Click;
            pnlForm.Controls.Add(btnKaydet);

            tab.Controls.Add(pnlForm);
        }

        private void BtnYeniMusteriKaydet_Click(object? sender, EventArgs e)
        {
            lblYeniBilgi.Visible = false;
            string tc = txtYeniTc.Text.Trim();
            string ad = txtYeniAd.Text.Trim();
            string tel = txtYeniTel.Text.Trim();
            string adres = txtYeniAdres.Text.Trim();
            string pin = txtYeniPin.Text.Trim();

            if (!TcKimlikDogrulayici.Gecerli(tc))
            {
                lblYeniBilgi.Text = "Geçersiz T.C. Kimlik Numarası (Algoritmik kontrol başarısız).";
                lblYeniBilgi.Visible = true;
                return;
            }

            if (string.IsNullOrWhiteSpace(ad))
            {
                lblYeniBilgi.Text = "Müşteri adı soyadı boş olamaz.";
                lblYeniBilgi.Visible = true;
                return;
            }

            if (!PinDogrulayici.Gecerli(pin, out string pinHata))
            {
                lblYeniBilgi.Text = pinHata;
                lblYeniBilgi.Visible = true;
                return;
            }

            try
            {
                long yeniId = _personelServisi.MusteriKaydet(tc, ad, tel, adres, pin);
                MessageBox.Show(
                    $"Yeni Enkasa müşteri hesabı başarıyla açıldı!\n\nMüşteri ID: #{yeniId}\nAd Soyad: {ad}\nT.C. No: {tc}\n\nEnkasa Kart Basım Masası'ndan bu müşteriye anında Enkasa Kart Debit veya Enkasa Kart Combo basabilirsiniz.",
                    "Hesap Açılışı Tamamlandı",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                txtYeniTc.Clear();
                txtYeniAd.Clear();
                txtYeniTel.Clear();
                txtYeniAdres.Clear();
                txtYeniPin.Clear();
            }
            catch (Exception ex)
            {
                lblYeniBilgi.Text = "Kayıt hatası: " + ex.Message;
                lblYeniBilgi.Visible = true;
            }
        }
        #endregion

        #region Sekme 3: Luhn Uyumlu Enkasa Kart Masası
        private void InsaSekmeKart(TabPage tab)
        {
            var pnlKart = new Panel
            {
                Location = new Point(25, 20),
                Size = new Size(950, 530),
                BackColor = Color.White,
                Padding = new Padding(25)
            };

            var lblBaslik = new Label
            {
                Text = "LUHN ALGORİTMASI İLE ANINDA ENKASA KART BASIM MASASI",
                Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                ForeColor = EnkasaSlate,
                Location = new Point(25, 18),
                AutoSize = true
            };
            pnlKart.Controls.Add(lblBaslik);

            lblKartMusteriBilgi = new Label
            {
                Text = "Lütfen önce 'Müşteri Arama' sekmesinden bir müşteri seçiniz.",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = Color.FromArgb(71, 85, 105),
                Location = new Point(25, 55),
                AutoSize = true
            };
            pnlKart.Controls.Add(lblKartMusteriBilgi);

            var btnDebitBas = new Button
            {
                Text = "Enkasa Kart Debit Bas (9998...)",
                Location = new Point(25, 100),
                Size = new Size(270, 45),
                BackColor = EnkasaEmerald,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnDebitBas.FlatAppearance.BorderSize = 0;
            btnDebitBas.Click += BtnDebitBas_Click;
            pnlKart.Controls.Add(btnDebitBas);

            var lblLimit = new Label
            {
                Text = "Kredi Kartı Limiti (TL):",
                Location = new Point(320, 80),
                AutoSize = true,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold)
            };
            pnlKart.Controls.Add(lblLimit);

            numKartLimit = new NumericUpDown
            {
                Location = new Point(320, 105),
                Size = new Size(180, 29),
                Minimum = 1000,
                Maximum = 500000,
                Value = 25000,
                Increment = 5000,
                Font = new Font("Segoe UI", 11F)
            };
            pnlKart.Controls.Add(numKartLimit);

            var btnKrediBas = new Button
            {
                Text = "Enkasa Kart Combo Kredi Kartı Bas (9999...)",
                Location = new Point(520, 100),
                Size = new Size(340, 45),
                BackColor = EnkasaIndigo,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnKrediBas.FlatAppearance.BorderSize = 0;
            btnKrediBas.Click += BtnKrediBas_Click;
            pnlKart.Controls.Add(btnKrediBas);

            pnlKartOnizleme = new Panel
            {
                Location = new Point(200, 190),
                Size = new Size(480, 260),
                BackColor = EnkasaSlate,
                Visible = false
            };

            var lblBankaLogo = new Label
            {
                Text = "ENKASA",
                Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                ForeColor = Color.White,
                Location = new Point(25, 20),
                AutoSize = true
            };

            lblKartOnizlemeTur = new Label
            {
                Text = "ENKASA KART COMBO",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = Color.FromArgb(165, 180, 252),
                Location = new Point(25, 60),
                AutoSize = true
            };

            lblKartOnizlemeNo = new Label
            {
                Text = "9999 •••• •••• ••••",
                Font = new Font("Consolas", 18F, FontStyle.Bold),
                ForeColor = Color.FromArgb(241, 245, 249),
                Location = new Point(25, 120),
                AutoSize = true
            };

            lblKartOnizlemeSkt = new Label
            {
                Text = "SKT: --/--   CVV: ---",
                Font = new Font("Segoe UI", 10.5F),
                ForeColor = Color.FromArgb(203, 213, 225),
                Location = new Point(25, 185),
                AutoSize = true
            };

            var lblChip = new Label
            {
                Text = "[ EMV CHIP ]",
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(250, 204, 21),
                Location = new Point(360, 25),
                AutoSize = true
            };

            pnlKartOnizleme.Controls.Add(lblBankaLogo);
            pnlKartOnizleme.Controls.Add(lblKartOnizlemeTur);
            pnlKartOnizleme.Controls.Add(lblKartOnizlemeNo);
            pnlKartOnizleme.Controls.Add(lblKartOnizlemeSkt);
            pnlKartOnizleme.Controls.Add(lblChip);

            pnlKart.Controls.Add(pnlKartOnizleme);
            tab.Controls.Add(pnlKart);
        }

        private void BtnDebitBas_Click(object? sender, EventArgs e)
        {
            if (_seciliMusteri == null)
            {
                MessageBox.Show("Lütfen önce 'Müşteri Arama' sekmesinden işlem yapılacak müşteriyi seçiniz.", "Müşteri Seçilmedi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                KartBasimSonucu sonuc = _personelServisi.BankaKartiBas(_seciliMusteri.Id);
                string kartNo = sonuc.KartNumarasi;

                lblKartOnizlemeTur.Text = "ENKASA KART DEBIT";
                lblKartOnizlemeTur.ForeColor = Color.FromArgb(110, 231, 183);
                lblKartOnizlemeNo.Text = $"{kartNo.Substring(0, 4)} {kartNo.Substring(4, 4)} {kartNo.Substring(8, 4)} {kartNo.Substring(12, 4)}";
                lblKartOnizlemeSkt.Text = $"SKT: {sonuc.SonKullanmaMetni}   |   Tek Seferlik CVV: {sonuc.Cvv}";
                pnlKartOnizleme.Visible = true;

                MessageBox.Show(
                    $"Enkasa Kart Debit başarıyla basıldı!\n\nKart No: {kartNo}\nSon Kullanma: {sonuc.SonKullanmaMetni}\nCVV (Tek Seferlik): {sonuc.Cvv}\n\nNot: CVV güvenlik gereği yalnızca bu ekranda gösterilir ve veritabanında PBKDF2-SHA256 hash olarak saklanır.",
                    "Kart Basımı Tamamlandı",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (BankaIslemException bex)
            {
                MessageBox.Show(bex.Message, "Kart Basılamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Kart basımı sırasında hata oluştu: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnKrediBas_Click(object? sender, EventArgs e)
        {
            if (_seciliMusteri == null)
            {
                MessageBox.Show("Lütfen önce 'Müşteri Arama' sekmesinden işlem yapılacak müşteriyi seçiniz.", "Müşteri Seçilmedi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                decimal limit = numKartLimit.Value;
                KartBasimSonucu sonuc = _personelServisi.KrediKartiBas(_seciliMusteri.Id, limit);
                string kartNo = sonuc.KartNumarasi;

                lblKartOnizlemeTur.Text = "ENKASA KART COMBO (KREDİ KARTI)";
                lblKartOnizlemeTur.ForeColor = Color.FromArgb(165, 180, 252);
                lblKartOnizlemeNo.Text = $"{kartNo.Substring(0, 4)} {kartNo.Substring(4, 4)} {kartNo.Substring(8, 4)} {kartNo.Substring(12, 4)}";
                lblKartOnizlemeSkt.Text = $"Limit: {limit:N2} TL  |  SKT: {sonuc.SonKullanmaMetni}  |  CVV: {sonuc.Cvv}";
                pnlKartOnizleme.Visible = true;

                MessageBox.Show(
                    $"Enkasa Kart Combo başarıyla basıldı!\n\nKart No: {kartNo}\nLimit: {limit:N2} TL\nSon Kullanma: {sonuc.SonKullanmaMetni}\nCVV (Tek Seferlik): {sonuc.Cvv}\n\nNot: CVV güvenlik gereği yalnızca bu ekranda gösterilir ve veritabanında PBKDF2-SHA256 hash olarak saklanır.",
                    "Kredi Kartı Basıldı",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (BankaIslemException bex)
            {
                MessageBox.Show(bex.Message, "Kart Basılamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Kart basımı sırasında hata oluştu: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        #endregion

        #region Sekme 4: Şube Müdürü Onay Havuzu (Maker-Checker Dört Göz İlkesi)
        private void InsaSekmeOnay(TabPage tab)
        {
            bool isMudur = (_rol == "SUBE_MUDURU");

            var pnlTop = new Panel
            {
                Location = new Point(25, 20),
                Size = new Size(950, 60),
                BackColor = Color.White
            };

            var lblBilgi = new Label
            {
                Text = isMudur
                    ? "DÖRT GÖZ İLKESİ (MAKER-CHECKER) MÜDÜR ONAY HAVUZU"
                    : "DÖRT GÖZ İLKESİ ONAY HAVUZU (YALNIZCA İZLEME MODU)",
                Font = new Font("Segoe UI", 11.5F, FontStyle.Bold),
                ForeColor = isMudur ? EnkasaSlate : Color.FromArgb(89, 89, 94),
                Location = new Point(20, 18),
                AutoSize = true
            };

            var btnYenile = new Button
            {
                Text = "Yenile",
                Location = new Point(810, 14),
                Size = new Size(120, 32),
                BackColor = Color.FromArgb(226, 232, 240),
                ForeColor = EnkasaSlate,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat
            };
            btnYenile.Click += (s, e) => OnayHavuzunuYenile();

            pnlTop.Controls.Add(lblBilgi);
            pnlTop.Controls.Add(btnYenile);
            tab.Controls.Add(pnlTop);

            gridOnaylar = new DataGridView
            {
                Location = new Point(25, 95),
                Size = new Size(950, isMudur ? 380 : 420),
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                RowHeadersVisible = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };
            gridOnaylar.EnableHeadersVisualStyles = false;
            gridOnaylar.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(238, 242, 255);
            gridOnaylar.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            gridOnaylar.ColumnHeadersHeight = 36;
            gridOnaylar.RowTemplate.Height = 32;

            gridOnaylar.Columns.Add("Id", "Talep ID");
            gridOnaylar.Columns.Add("Tur", "İşlem Türü");
            gridOnaylar.Columns.Add("RefId", "Referans ID");
            gridOnaylar.Columns.Add("Detay", "Talep Açıklaması");
            gridOnaylar.Columns.Add("Maker", "Talep Eden (Maker)");
            gridOnaylar.Columns.Add("Tarih", "Oluşturma Tarihi");

            gridOnaylar.Columns["Id"].Width = 70;
            gridOnaylar.Columns["Tur"].Width = 150;
            gridOnaylar.Columns["RefId"].Width = 90;

            tab.Controls.Add(gridOnaylar);

            if (isMudur)
            {
                btnOnayla = new Button
                {
                    Text = "SEÇİLİ TALEBİ ONAYLA  ✓",
                    Location = new Point(580, 490),
                    Size = new Size(220, 42),
                    BackColor = EnkasaEmerald,
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                    FlatStyle = FlatStyle.Flat,
                    Cursor = Cursors.Hand
                };
                btnOnayla.FlatAppearance.BorderSize = 0;
                btnOnayla.Click += BtnOnayla_Click;

                btnReddet = new Button
                {
                    Text = "TALEBİ REDDET  ✗",
                    Location = new Point(815, 490),
                    Size = new Size(160, 42),
                    BackColor = EnkasaDanger,
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                    FlatStyle = FlatStyle.Flat,
                    Cursor = Cursors.Hand
                };
                btnReddet.FlatAppearance.BorderSize = 0;
                btnReddet.Click += BtnReddet_Click;

                tab.Controls.Add(btnOnayla);
                tab.Controls.Add(btnReddet);
            }
            else
            {
                pnlYetkiUyari = new Panel
                {
                    Location = new Point(25, 525),
                    Size = new Size(950, 45),
                    BackColor = Color.FromArgb(254, 243, 199),
                    Padding = new Padding(15, 10, 15, 10)
                };

                var lblUyari = new Label
                {
                    Text = "ℹ BDDK & Bankacılık Mevzuatı: Gişe yetkilisi yalnızca talep oluşturabilir (Maker). Onaylama veya reddetme yetkisi yalnızca Şube Müdürü (Checker) hesabına aittir.",
                    Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(146, 64, 14),
                    AutoSize = true,
                    Location = new Point(15, 12)
                };
                pnlYetkiUyari.Controls.Add(lblUyari);
                tab.Controls.Add(pnlYetkiUyari);
            }
        }

        private void OnayHavuzunuYenile()
        {
            try
            {
                gridOnaylar.Rows.Clear();
                var talepler = _makerCheckerServisi.BekleyenTalepleriGetir();
                foreach (var t in talepler)
                {
                    gridOnaylar.Rows.Add(
                        t.Id,
                        t.TalepTuru,
                        t.ReferansId,
                        t.TalepDetayi ?? "-",
                        $"{t.MakerPersonelAd ?? "Personel"} (ID: {t.MakerPersonelId})",
                        t.OlusturmaTarihi.ToString("dd.MM.yyyy HH:mm")
                    );
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Onay havuzu yüklenemedi: " + ex.Message, "Enkasa Şube", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnOnayla_Click(object? sender, EventArgs e)
        {
            if (gridOnaylar.SelectedRows.Count == 0)
            {
                MessageBox.Show("Lütfen onaylamak için bir talep seçiniz.", "Seçim Yapılmadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int talepId = Convert.ToInt32(gridOnaylar.SelectedRows[0].Cells["Id"].Value);

            try
            {
                bool basarili = _makerCheckerServisi.Onayla(talepId, _personelId);
                if (basarili)
                {
                    MessageBox.Show($"Talep #{talepId} başarıyla ONAYLANDI ve işlem icra edildi.", "Onaylandı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    OnayHavuzunuYenile();
                }
            }
            catch (YetkisizOnayException yex)
            {
                MessageBox.Show(
                    $"{yex.Message}\n\nBankacılık kanunu ve BDDK mevzuatına göre talep oluşturan personel kendi talebini onaylayamaz (Dört Göz İlkesi)!",
                    "YETKİSİZ ONAY ENGELLENDİ",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Onaylama hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnReddet_Click(object? sender, EventArgs e)
        {
            if (gridOnaylar.SelectedRows.Count == 0)
            {
                MessageBox.Show("Lütfen reddetmek için bir talep seçiniz.", "Seçim Yapılmadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int talepId = Convert.ToInt32(gridOnaylar.SelectedRows[0].Cells["Id"].Value);
            try
            {
                bool basarili = _makerCheckerServisi.Reddet(talepId, _personelId, "Şube Müdürü tarafından uygun görülmedi.");
                if (basarili)
                {
                    MessageBox.Show($"Talep #{talepId} REDDEDİLDİ.", "İşlem Reddedildi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    OnayHavuzunuYenile();
                }
                else
                {
                    MessageBox.Show("Talep reddedilemedi (zaten işlenmiş veya kendi oluşturduğunuz talep olabilir).", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Reddetme hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        #endregion
    }
}
