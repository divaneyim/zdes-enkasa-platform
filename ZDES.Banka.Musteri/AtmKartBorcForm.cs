using System;
using System.Drawing;
using System.Windows.Forms;
using ZDES.Core.Guvenlik;
using ZDES.Core.Hatalar;
using ZDES.Core.Modeller;
using ZDES.Core.Servisler;

namespace ZDES.Banka.Musteri
{
    public class AtmKartBorcForm : Form
    {
        private readonly IMusteriServisi _musteriServisi = new MusteriServisi();
        private readonly long _musteriId;
        private readonly KrediKarti? _krediKarti;
        private decimal _guncelBakiye;

        private Label lblBorc = null!;
        private Label lblLimit = null!;
        private Label lblKalanBakiye = null!;
        private TextBox txtTutar = null!;
        private Label lblHata = null!;

        private static readonly Color EnkasaIndigo = Color.FromArgb(55, 48, 163);
        private static readonly Color EnkasaEmerald = Color.FromArgb(6, 95, 70);

        public decimal SonBakiye => _guncelBakiye;

        public AtmKartBorcForm(long musteriId, decimal mevcutBakiye, KrediKarti? krediKarti)
        {
            _musteriId = musteriId;
            _guncelBakiye = mevcutBakiye;
            _krediKarti = krediKarti;
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = "Enkasa — Enkasa Kart Combo Borç Ödeme";
            this.Size = new Size(580, 520);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.BackColor = Color.FromArgb(245, 246, 250);
            this.Font = new Font("Segoe UI", 10.5F);

            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 70,
                BackColor = EnkasaIndigo
            };

            var lblHeader = new Label
            {
                Text = "ENKASA KART COMBO BORÇ ÖDEME",
                Font = new Font("Segoe UI", 14.5F, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(24, 20)
            };
            header.Controls.Add(lblHeader);
            this.Controls.Add(header);

            if (_krediKarti == null)
            {
                var lblYok = new Label
                {
                    Text = "Adınıza tanımlı aktif bir Enkasa Kart Combo kredi kartı bulunmamaktadır.",
                    Location = new Point(30, 150),
                    Size = new Size(504, 60),
                    Font = new Font("Segoe UI", 12F),
                    ForeColor = Color.FromArgb(89, 89, 94),
                    TextAlign = ContentAlignment.MiddleCenter
                };
                var btnKapat = new Button
                {
                    Text = "Kapat",
                    Location = new Point(200, 250),
                    Size = new Size(160, 45),
                    BackColor = EnkasaIndigo,
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat
                };
                btnKapat.FlatAppearance.BorderSize = 0;
                btnKapat.Click += (s, e) => this.Close();
                this.Controls.Add(lblYok);
                this.Controls.Add(btnKapat);
                return;
            }

            var cardInfo = new Panel
            {
                Location = new Point(30, 85),
                Size = new Size(504, 115),
                BackColor = Color.White
            };

            var lblKartNo = new Label
            {
                Text = $"Kart Numarası: {KartMaskeleme.Maskele(_krediKarti.KartNumarasi)}",
                Location = new Point(16, 12),
                AutoSize = true,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42)
            };

            lblBorc = new Label
            {
                Text = $"Güncel Borç: {_krediKarti.Borc:N2} TL",
                Location = new Point(16, 42),
                AutoSize = true,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(185, 28, 28)
            };

            lblLimit = new Label
            {
                Text = $"Toplam Limit: {_krediKarti.KartLimiti:N2} TL  |  Kullanılabilir: {(_krediKarti.KartLimiti - _krediKarti.Borc):N2} TL",
                Location = new Point(16, 75),
                AutoSize = true,
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = Color.FromArgb(89, 89, 94)
            };

            cardInfo.Controls.Add(lblKartNo);
            cardInfo.Controls.Add(lblBorc);
            cardInfo.Controls.Add(lblLimit);
            this.Controls.Add(cardInfo);

            lblKalanBakiye = new Label
            {
                Text = $"Vadesiz Hesap Bakiyeniz: {_guncelBakiye:N2} TL",
                Location = new Point(30, 215),
                AutoSize = true,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = EnkasaEmerald
            };
            this.Controls.Add(lblKalanBakiye);

            var lblTutarBaslik = new Label
            {
                Text = "Ödenecek Tutar (TL):",
                Location = new Point(30, 250),
                AutoSize = true,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(71, 85, 105)
            };
            this.Controls.Add(lblTutarBaslik);

            txtTutar = new TextBox
            {
                Location = new Point(30, 275),
                Size = new Size(330, 31),
                Font = new Font("Segoe UI", 12F),
                TextAlign = HorizontalAlignment.Right,
                Text = _krediKarti.Borc > 0 ? _krediKarti.Borc.ToString("0.00") : "0"
            };
            this.Controls.Add(txtTutar);

            var btnTumBorc = new Button
            {
                Text = "Tüm Borcu Seç",
                Location = new Point(370, 274),
                Size = new Size(164, 33),
                BackColor = Color.FromArgb(226, 232, 240),
                ForeColor = Color.FromArgb(15, 23, 42),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat
            };
            btnTumBorc.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            btnTumBorc.Click += (s, e) => { txtTutar.Text = _krediKarti.Borc.ToString("0.00"); };
            this.Controls.Add(btnTumBorc);

            lblHata = new Label
            {
                Location = new Point(30, 325),
                Size = new Size(504, 35),
                ForeColor = Color.FromArgb(185, 28, 28),
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Visible = false
            };
            this.Controls.Add(lblHata);

            var btnOde = new Button
            {
                Text = "BORCU ÖDE  ➔",
                Location = new Point(284, 395),
                Size = new Size(250, 48),
                BackColor = EnkasaIndigo,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnOde.FlatAppearance.BorderSize = 0;
            btnOde.Click += BtnOde_Click;
            this.AcceptButton = btnOde;

            var btnIptal = new Button
            {
                Text = "Vazgeç",
                Location = new Point(30, 395),
                Size = new Size(240, 48),
                BackColor = Color.FromArgb(226, 232, 240),
                ForeColor = Color.FromArgb(30, 41, 59),
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnIptal.FlatAppearance.BorderSize = 0;
            btnIptal.Click += (s, e) => { this.DialogResult = DialogResult.Cancel; this.Close(); };
            this.CancelButton = btnIptal;

            this.Controls.Add(btnOde);
            this.Controls.Add(btnIptal);
        }

        private void BtnOde_Click(object? sender, EventArgs e)
        {
            lblHata.Visible = false;

            if (!decimal.TryParse(txtTutar.Text.Trim(), out decimal tutar) || tutar <= 0)
            {
                lblHata.Text = "Lütfen geçerli ve pozitif bir tutar giriniz.";
                lblHata.Visible = true;
                return;
            }

            try
            {
                _guncelBakiye = _musteriServisi.KrediKartiBorcuOde(_musteriId, tutar);
                MessageBox.Show(
                    $"Enkasa Kart Combo borcunuz başarıyla ödendi!\n\nÖdenen Tutar: {tutar:N2} TL\nYeni Vadesiz Hesap Bakiyesi: {_guncelBakiye:N2} TL",
                    "Enkasa — Ödeme Başarılı",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (BankaIslemException bex)
            {
                lblHata.Text = bex.Message;
                lblHata.Visible = true;
            }
            catch (Exception ex)
            {
                lblHata.Text = "Hata oluştu: " + ex.Message;
                lblHata.Visible = true;
            }
        }
    }
}
