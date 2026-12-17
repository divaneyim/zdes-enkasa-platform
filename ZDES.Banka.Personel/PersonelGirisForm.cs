using System;
using System.Drawing;
using System.Windows.Forms;
using ZDES.Core.Servisler;

namespace ZDES.Banka.Personel
{
    public class PersonelGirisForm : Form
    {
        private readonly IPersonelServisi _personelServisi = new PersonelServisi();

        private TextBox txtKimlik = null!;
        private TextBox txtPin = null!;
        private Label lblHata = null!;

        private static readonly Color EnkasaIndigo = Color.FromArgb(55, 48, 163);
        private static readonly Color EnkasaSlate = Color.FromArgb(15, 23, 42);

        public PersonelGirisForm()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = "Enkasa — Şube Portalı ve Gişe Terminali";
            this.Size = new Size(820, 580);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.BackColor = Color.FromArgb(245, 246, 250);
            this.Font = new Font("Segoe UI", 10.5F);

            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 90,
                BackColor = EnkasaIndigo
            };

            var lblLogo = new Label
            {
                Text = "ENKASA ŞUBE",
                Font = new Font("Segoe UI", 22F, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(32, 16)
            };

            var lblSub = new Label
            {
                Text = "Enkasa Şube Portalı — Gişe İşlemleri & Dört Göz Onay Terminali",
                Font = new Font("Segoe UI", 10F),
                ForeColor = Color.FromArgb(224, 231, 255),
                AutoSize = true,
                Location = new Point(34, 55)
            };

            header.Controls.Add(lblLogo);
            header.Controls.Add(lblSub);
            this.Controls.Add(header);

            var card = new Panel
            {
                Size = new Size(480, 410),
                Location = new Point(170, 115),
                BackColor = Color.White,
                Padding = new Padding(30)
            };

            var lblTitle = new Label
            {
                Text = "Personel Kimlik Doğrulama",
                Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                ForeColor = EnkasaSlate,
                Location = new Point(30, 25),
                AutoSize = true
            };

            var lblKimlik = new Label
            {
                Text = "SİCİL NUMARASI VEYA PERSONEL T.C. NO",
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(89, 89, 94),
                Location = new Point(30, 80),
                AutoSize = true
            };

            txtKimlik = new TextBox
            {
                Location = new Point(30, 105),
                Size = new Size(420, 32),
                MaxLength = 11,
                Font = new Font("Segoe UI", 12F)
            };

            var lblPin = new Label
            {
                Text = "PERSONEL ŞİFRESİ (6 HANELİ PIN)",
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(89, 89, 94),
                Location = new Point(30, 155),
                AutoSize = true
            };

            txtPin = new TextBox
            {
                Location = new Point(30, 180),
                Size = new Size(420, 32),
                PasswordChar = '●',
                MaxLength = 6,
                Font = new Font("Segoe UI", 12F)
            };

            lblHata = new Label
            {
                Location = new Point(30, 222),
                Size = new Size(420, 42),
                ForeColor = Color.FromArgb(185, 28, 28),
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Visible = false
            };

            var btnGiris = new Button
            {
                Text = "SİSTEME GİRİŞ YAP  ➔",
                Location = new Point(30, 270),
                Size = new Size(420, 50),
                BackColor = EnkasaIndigo,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11.5F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnGiris.FlatAppearance.BorderSize = 0;
            btnGiris.Click += BtnGiris_Click;
            this.AcceptButton = btnGiris;

            var lblRbacBilgi = new Label
            {
                Text = "Yetkileriniz kurumsal rolünüze göre (Gişe Yetkilisi veya Şube Müdürü) otomatik tanımlanır.",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Italic),
                ForeColor = Color.FromArgb(89, 89, 94),
                Location = new Point(30, 335),
                Size = new Size(420, 45),
                TextAlign = ContentAlignment.MiddleCenter
            };

            card.Controls.Add(lblTitle);
            card.Controls.Add(lblKimlik);
            card.Controls.Add(txtKimlik);
            card.Controls.Add(lblPin);
            card.Controls.Add(txtPin);
            card.Controls.Add(lblHata);
            card.Controls.Add(btnGiris);
            card.Controls.Add(lblRbacBilgi);

            this.Controls.Add(card);
        }

        private void BtnGiris_Click(object? sender, EventArgs e)
        {
            lblHata.Visible = false;
            string kimlik = txtKimlik.Text.Trim();
            string pin = txtPin.Text.Trim();

            if (string.IsNullOrEmpty(kimlik) || string.IsNullOrEmpty(pin))
            {
                lblHata.Text = "Lütfen Sicil/T.C. numaranızı ve 6 haneli şifrenizi giriniz.";
                lblHata.Visible = true;
                return;
            }

            try
            {
                var sonuc = _personelServisi.GirisYap(kimlik, pin);
                if (!sonuc.Basarili)
                {
                    lblHata.Text = sonuc.HataMesaji ?? "Giriş başarısız.";
                    lblHata.Visible = true;
                    txtPin.Clear();
                    return;
                }

                this.Hide();
                using (var anaForm = new PersonelAnaForm(
                    sonuc.KullaniciId,
                    sonuc.SicilNo ?? "1001",
                    sonuc.AdSoyad ?? "Banka Personeli",
                    sonuc.Unvan ?? "Personel",
                    sonuc.Rol ?? "GISE_PERSONELI",
                    sonuc.SubeKodu ?? "0100"))
                {
                    anaForm.ShowDialog();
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
