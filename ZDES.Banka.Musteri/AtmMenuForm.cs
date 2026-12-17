using System;
using System.Drawing;
using System.Windows.Forms;
using ZDES.Core.Guvenlik;
using ZDES.Core.Modeller;
using ZDES.Core.Servisler;

namespace ZDES.Banka.Musteri
{
    public class AtmMenuForm : Form
    {
        private readonly IMusteriServisi _musteriServisi = new MusteriServisi();
        private readonly long _musteriId;
        private readonly string _adSoyad;
        private readonly string _hesapNo;
        private decimal _bakiye;
        private KrediKarti? _krediKarti;
        private BankaKarti? _bankaKarti;

        private Label lblBakiyeTutar = null!;
        private Label lblKkDetay = null!;
        private Label lblBkDetay = null!;

        private static readonly Color EnkasaIndigo = Color.FromArgb(55, 48, 163);
        private static readonly Color EnkasaIndigoDark = Color.FromArgb(40, 35, 128);
        private static readonly Color EnkasaEmerald = Color.FromArgb(6, 95, 70);

        public AtmMenuForm(long musteriId, string adSoyad, string hesapNo)
        {
            _musteriId = musteriId;
            _adSoyad = adSoyad;
            _hesapNo = hesapNo;
            InitializeComponent();
            VerileriGuncelle();
        }

        private void InitializeComponent()
        {
            this.Text = "Enkasa — ATM Kiosk Ana Menü";
            this.Size = new Size(880, 680);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.BackColor = Color.FromArgb(245, 246, 250);
            this.Font = new Font("Segoe UI", 10.5F);

            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 85,
                BackColor = EnkasaIndigo
            };

            var lblLogo = new Label
            {
                Text = "ENKASA",
                Font = new Font("Segoe UI", 20F, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(25, 14)
            };

            var lblHosgeldin = new Label
            {
                Text = $"Hoş Geldiniz, {_adSoyad}",
                Font = new Font("Segoe UI", 12F, FontStyle.Regular),
                ForeColor = Color.FromArgb(224, 231, 255),
                AutoSize = true,
                Location = new Point(28, 50)
            };

            var btnCikis = new Button
            {
                Text = "KART İADE / ÇIKIŞ",
                Location = new Point(680, 22),
                Size = new Size(165, 42),
                BackColor = EnkasaIndigoDark,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnCikis.FlatAppearance.BorderSize = 0;
            btnCikis.Click += (s, e) => this.Close();

            header.Controls.Add(lblLogo);
            header.Controls.Add(lblHosgeldin);
            header.Controls.Add(btnCikis);
            this.Controls.Add(header);

            var panelOzet = new Panel
            {
                Location = new Point(25, 100),
                Size = new Size(815, 120),
                BackColor = Color.White
            };

            var lblHesapNo = new Label
            {
                Text = $"VADESİZ TL HESABI  (No: {_hesapNo})",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(89, 89, 94),
                Location = new Point(20, 18),
                AutoSize = true
            };
            lblBakiyeTutar = new Label
            {
                Text = "0,00 TL",
                Font = new Font("Segoe UI", 22F, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                Location = new Point(18, 48),
                AutoSize = true
            };

            var divider = new Panel
            {
                Location = new Point(390, 15),
                Size = new Size(1, 90),
                BackColor = Color.FromArgb(226, 232, 240)
            };

            var lblKartBaslik = new Label
            {
                Text = "ENKASA KARTLARINIZ",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(89, 89, 94),
                Location = new Point(415, 18),
                AutoSize = true
            };
            lblBkDetay = new Label
            {
                Text = "Enkasa Kart Debit: Yükleniyor...",
                Font = new Font("Segoe UI", 10F),
                ForeColor = Color.FromArgb(50, 50, 55),
                Location = new Point(415, 48),
                AutoSize = true
            };
            lblKkDetay = new Label
            {
                Text = "Enkasa Kart Combo: Yükleniyor...",
                Font = new Font("Segoe UI", 10F),
                ForeColor = Color.FromArgb(50, 50, 55),
                Location = new Point(415, 76),
                AutoSize = true
            };

            panelOzet.Controls.Add(lblHesapNo);
            panelOzet.Controls.Add(lblBakiyeTutar);
            panelOzet.Controls.Add(divider);
            panelOzet.Controls.Add(lblKartBaslik);
            panelOzet.Controls.Add(lblBkDetay);
            panelOzet.Controls.Add(lblKkDetay);
            this.Controls.Add(panelOzet);

            var lblIslemler = new Label
            {
                Text = "LÜTFEN YAPMAK İSTEDİĞİNİZ İŞLEMİ SEÇİNİZ",
                Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(71, 85, 105),
                Location = new Point(25, 235),
                AutoSize = true
            };
            this.Controls.Add(lblIslemler);

            var btnCekme = OlusturIslemButonu("PARA ÇEKME", "Nakit banknot çekimi yapın", 25, 270, EnkasaIndigo);
            btnCekme.Click += (s, e) =>
            {
                using (var nakit = new AtmNakitForm(_musteriId, true, _bakiye))
                {
                    if (nakit.ShowDialog() == DialogResult.OK)
                        VerileriGuncelle();
                }
            };
            this.Controls.Add(btnCekme);

            var btnYatirma = OlusturIslemButonu("PARA YATIRMA", "Hesabınıza nakit yatırın", 445, 270, EnkasaEmerald);
            btnYatirma.Click += (s, e) =>
            {
                using (var nakit = new AtmNakitForm(_musteriId, false, _bakiye))
                {
                    if (nakit.ShowDialog() == DialogResult.OK)
                        VerileriGuncelle();
                }
            };
            this.Controls.Add(btnYatirma);

            var btnHavale = OlusturIslemButonu("HAVALE / FAST", "Hesaplar arası anlık para transferi", 25, 385, Color.FromArgb(29, 78, 216));
            btnHavale.Click += (s, e) =>
            {
                using (var havale = new AtmHavaleForm(_musteriId, _hesapNo, _bakiye))
                {
                    if (havale.ShowDialog() == DialogResult.OK)
                        VerileriGuncelle();
                }
            };
            this.Controls.Add(btnHavale);

            var btnKkBorc = OlusturIslemButonu("KART BORCU ÖDEME", "Enkasa Kart Combo borcunuzu ödeyin", 445, 385, Color.FromArgb(109, 40, 217));
            btnKkBorc.Click += (s, e) =>
            {
                using (var borc = new AtmKartBorcForm(_musteriId, _bakiye, _krediKarti))
                {
                    if (borc.ShowDialog() == DialogResult.OK)
                        VerileriGuncelle();
                }
            };
            this.Controls.Add(btnKkBorc);

            var btnEkstre = OlusturIslemButonu("HESAP HAREKETLERİ", "Son 25 işlemi görüntüleyin", 25, 500, Color.FromArgb(51, 65, 85));
            btnEkstre.Click += (s, e) =>
            {
                using (var ekstre = new AtmEkstreForm(_musteriId, _hesapNo))
                {
                    ekstre.ShowDialog();
                }
            };
            this.Controls.Add(btnEkstre);

            var btnCikisAlt = OlusturIslemButonu("KART İADE", "Oturumu güvenle sonlandırın", 445, 500, Color.FromArgb(100, 116, 139));
            btnCikisAlt.Click += (s, e) => this.Close();
            this.Controls.Add(btnCikisAlt);
        }

        private Button OlusturIslemButonu(string baslik, string aciklama, int x, int y, Color vurgulanRenk)
        {
            var btn = new Button
            {
                Location = new Point(x, y),
                Size = new Size(395, 95),
                BackColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                TextAlign = ContentAlignment.TopLeft,
                Padding = new Padding(15, 12, 10, 10)
            };
            btn.FlatAppearance.BorderColor = Color.FromArgb(220, 224, 230);
            btn.FlatAppearance.BorderSize = 1;

            var pnlSol = new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(8, 95),
                BackColor = vurgulanRenk
            };
            btn.Controls.Add(pnlSol);

            var lblT = new Label
            {
                Text = baslik,
                Font = new Font("Segoe UI", 12.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                Location = new Point(20, 14),
                AutoSize = true
            };
            lblT.Click += (s, e) => btn.PerformClick();

            var lblA = new Label
            {
                Text = aciklama,
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = Color.FromArgb(89, 89, 94),
                Location = new Point(22, 45),
                AutoSize = true
            };
            lblA.Click += (s, e) => btn.PerformClick();

            btn.Controls.Add(lblT);
            btn.Controls.Add(lblA);

            btn.MouseEnter += (s, e) => { btn.BackColor = Color.FromArgb(248, 250, 252); };
            btn.MouseLeave += (s, e) => { btn.BackColor = Color.White; };

            return btn;
        }

        private void VerileriGuncelle()
        {
            try
            {
                var musteri = _musteriServisi.MusteriGetir(_musteriId);
                if (musteri != null)
                {
                    _bakiye = musteri.Bakiye;
                    lblBakiyeTutar.Text = $"{_bakiye:N2} TL";
                }

                var kartlar = _musteriServisi.KartlariGetir(_musteriId);
                _krediKarti = kartlar.krediKarti;
                _bankaKarti = kartlar.bankaKarti;

                lblBkDetay.Text = _bankaKarti != null
                    ? $"Enkasa Kart Debit: {KartMaskeleme.Maskele(_bankaKarti.KartNumarasi)} (Aktif)"
                    : "Enkasa Kart Debit: Tanımlı kart yok";

                lblKkDetay.Text = _krediKarti != null
                    ? $"Enkasa Kart Combo: {KartMaskeleme.Maskele(_krediKarti.KartNumarasi)} | Borç: {_krediKarti.Borc:N2} TL"
                    : "Enkasa Kart Combo: Tanımlı kredi kartı yok";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Hesap bilgileri yüklenirken hata oluştu: " + ex.Message, "Enkasa ATM", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
