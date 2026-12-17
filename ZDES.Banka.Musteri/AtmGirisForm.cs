using System;
using System.Drawing;
using System.Windows.Forms;
using ZDES.Core.Dogrulama;
using ZDES.Core.Servisler;

namespace ZDES.Banka.Musteri
{
    public class AtmGirisForm : Form
    {
        private readonly IMusteriServisi _musteriServisi = new MusteriServisi();

        private TextBox txtTc = null!;
        private TextBox txtPin = null!;
        private Label lblHata = null!;
        private TextBox _aktifKutu = null!;

        private static readonly Color EnkasaIndigo = Color.FromArgb(55, 48, 163);   // #3730A3
        private static readonly Color EnkasaEmerald = Color.FromArgb(6, 95, 70);    // #065F46
        private static readonly Color EnkasaSlate = Color.FromArgb(15, 23, 42);     // #0F172A

        public AtmGirisForm()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = "Enkasa — ATM Kiosk Terminali";
            this.Size = new Size(880, 640);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.BackColor = Color.FromArgb(245, 246, 250);
            this.Font = new Font("Segoe UI", 11F, FontStyle.Regular);

            // Üst Header Paneli (Enkasa Indigo)
            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 90,
                BackColor = EnkasaIndigo
            };

            var lblLogo = new Label
            {
                Text = "ENKASA",
                Font = new Font("Segoe UI", 22F, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(32, 16)
            };

            var lblSub = new Label
            {
                Text = "Enkasa ATM Kiosk Terminali — Güvenli Dokunmatik Bankacılık Noktası",
                Font = new Font("Segoe UI", 10F, FontStyle.Regular),
                ForeColor = Color.FromArgb(224, 231, 255),
                AutoSize = true,
                Location = new Point(34, 55)
            };

            header.Controls.Add(lblLogo);
            header.Controls.Add(lblSub);
            this.Controls.Add(header);

            // Sol Panel: Giriş Alanları
            var pnlSol = new Panel
            {
                Location = new Point(40, 115),
                Size = new Size(460, 440),
                BackColor = Color.White,
                Padding = new Padding(30)
            };

            var lblTitle = new Label
            {
                Text = "Kartsız / Şifreli Giriş",
                Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                ForeColor = EnkasaSlate,
                Location = new Point(25, 20),
                AutoSize = true
            };

            var lblTc = new Label
            {
                Text = "T.C. KİMLİK NUMARASI",
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(89, 89, 94),
                Location = new Point(25, 70),
                AutoSize = true
            };

            txtTc = new TextBox
            {
                Location = new Point(25, 95),
                Size = new Size(405, 34),
                MaxLength = 11,
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                TextAlign = HorizontalAlignment.Left
            };
            txtTc.Enter += (s, e) => _aktifKutu = txtTc;
            _aktifKutu = txtTc;

            var lblPin = new Label
            {
                Text = "ENKASA KART / ATM ŞİFRESİ (6 HANELİ RAKAM)",
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(89, 89, 94),
                Location = new Point(25, 150),
                AutoSize = true
            };

            txtPin = new TextBox
            {
                Location = new Point(25, 175),
                Size = new Size(405, 34),
                PasswordChar = '●',
                MaxLength = 6,
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                TextAlign = HorizontalAlignment.Left
            };
            txtPin.Enter += (s, e) => _aktifKutu = txtPin;

            lblHata = new Label
            {
                Location = new Point(25, 222),
                Size = new Size(405, 44),
                ForeColor = Color.FromArgb(185, 28, 28),
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Visible = false
            };

            var btnGiris = new Button
            {
                Text = "GİRİŞ YAP  ➔",
                Location = new Point(25, 275),
                Size = new Size(405, 52),
                BackColor = EnkasaIndigo,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnGiris.FlatAppearance.BorderSize = 0;
            btnGiris.Click += BtnGiris_Click;
            this.AcceptButton = btnGiris;

            var lblGuvenlik = new Label
            {
                Text = "🔒 Güvenliğiniz için şifrenizi kimseyle paylaşmayınız.\n3 hatalı denemede hesabınız bloke edilecektir.",
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = Color.FromArgb(89, 89, 94),
                Location = new Point(25, 350),
                Size = new Size(405, 45),
                TextAlign = ContentAlignment.MiddleCenter
            };

            pnlSol.Controls.Add(lblTitle);
            pnlSol.Controls.Add(lblTc);
            pnlSol.Controls.Add(txtTc);
            pnlSol.Controls.Add(lblPin);
            pnlSol.Controls.Add(txtPin);
            pnlSol.Controls.Add(lblHata);
            pnlSol.Controls.Add(btnGiris);
            pnlSol.Controls.Add(lblGuvenlik);
            this.Controls.Add(pnlSol);

            // Sağ Panel: Sanal Dokunmatik ATM Pinpad
            InsaPinpad(530, 115);
        }

        private void InsaPinpad(int x, int y)
        {
            var pnlPinpad = new Panel
            {
                Location = new Point(x, y),
                Size = new Size(300, 440),
                BackColor = EnkasaSlate,
                Padding = new Padding(15)
            };

            var lblPadBaslik = new Label
            {
                Text = "ATM DOKUNMATİK TUŞ TAKIMI",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(203, 213, 225),
                Location = new Point(15, 15),
                AutoSize = true
            };
            pnlPinpad.Controls.Add(lblPadBaslik);

            string[,] tuslar = {
                { "1", "2", "3" },
                { "4", "5", "6" },
                { "7", "8", "9" },
                { "C", "0", "⌫" }
            };

            int startY = 55;
            for (int r = 0; r < 4; r++)
            {
                int startX = 15;
                for (int c = 0; c < 3; c++)
                {
                    string deger = tuslar[r, c];
                    var btnTus = new Button
                    {
                        Text = deger,
                        Location = new Point(startX, startY),
                        Size = new Size(82, 70),
                        Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                        FlatStyle = FlatStyle.Flat,
                        Cursor = Cursors.Hand
                    };

                    if (deger == "C")
                    {
                        btnTus.BackColor = Color.FromArgb(185, 28, 28);
                        btnTus.ForeColor = Color.White;
                        btnTus.Click += (s, e) =>
                        {
                            if (_aktifKutu != null) _aktifKutu.Clear();
                        };
                    }
                    else if (deger == "⌫")
                    {
                        btnTus.BackColor = EnkasaEmerald;
                        btnTus.ForeColor = Color.White;
                        btnTus.Click += (s, e) =>
                        {
                            if (_aktifKutu != null && _aktifKutu.Text.Length > 0)
                            {
                                _aktifKutu.Text = _aktifKutu.Text.Substring(0, _aktifKutu.Text.Length - 1);
                                _aktifKutu.SelectionStart = _aktifKutu.Text.Length;
                            }
                        };
                    }
                    else
                    {
                        btnTus.BackColor = Color.FromArgb(30, 41, 59);
                        btnTus.ForeColor = Color.White;
                        btnTus.Click += (s, e) =>
                        {
                            if (_aktifKutu != null)
                            {
                                if (_aktifKutu == txtPin && _aktifKutu.Text.Length >= 6) return;
                                if (_aktifKutu == txtTc && _aktifKutu.Text.Length >= 11) return;
                                _aktifKutu.Text += deger;
                                _aktifKutu.SelectionStart = _aktifKutu.Text.Length;
                            }
                        };
                    }

                    btnTus.FlatAppearance.BorderSize = 0;
                    pnlPinpad.Controls.Add(btnTus);
                    startX += 92;
                }
                startY += 80;
            }

            var lblTusBilgi = new Label
            {
                Text = "C: Temizle  |  ⌫: Geri Al (Sil)",
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = Color.FromArgb(148, 163, 184),
                Location = new Point(15, 395),
                Size = new Size(270, 20),
                TextAlign = ContentAlignment.MiddleCenter
            };
            pnlPinpad.Controls.Add(lblTusBilgi);

            this.Controls.Add(pnlPinpad);
        }

        private void BtnGiris_Click(object? sender, EventArgs e)
        {
            lblHata.Visible = false;
            string tc = txtTc.Text.Trim();
            string pin = txtPin.Text.Trim();

            if (tc.Length != 11 || !long.TryParse(tc, out _))
            {
                lblHata.Text = "Lütfen geçerli 11 haneli T.C. Kimlik Numaranızı giriniz.";
                lblHata.Visible = true;
                return;
            }

            if (!PinDogrulayici.Gecerli(pin, out string pinHata))
            {
                lblHata.Text = pinHata;
                lblHata.Visible = true;
                return;
            }

            try
            {
                var sonuc = _musteriServisi.GirisYap(tc, pin);
                if (!sonuc.Basarili)
                {
                    lblHata.Text = sonuc.HataMesaji ?? "Giriş başarısız.";
                    lblHata.Visible = true;
                    txtPin.Clear();
                    return;
                }

                this.Hide();
                using (var menu = new AtmMenuForm(sonuc.KullaniciId, sonuc.AdSoyad ?? "Sayın Müşteri", sonuc.HesapNo ?? "100001"))
                {
                    menu.ShowDialog();
                }
                txtPin.Clear();
                this.Show();
            }
            catch (Exception ex)
            {
                lblHata.Text = "Veritabanına bağlanılamadı: " + ex.Message;
                lblHata.Visible = true;
            }
        }
    }
}
