using System;
using System.Drawing;
using System.Windows.Forms;
using ZDES.Core.Hatalar;
using ZDES.Core.Servisler;

namespace ZDES.Banka.Musteri
{
    public class AtmHavaleForm : Form
    {
        private readonly IMusteriServisi _musteriServisi = new MusteriServisi();
        private readonly long _musteriId;
        private readonly string _gonderenHesapNo;
        private decimal _guncelBakiye;

        private Label lblBakiye = null!;
        private TextBox txtAliciHesap = null!;
        private TextBox txtTutar = null!;
        private TextBox txtAciklama = null!;
        private Label lblHata = null!;

        private static readonly Color EnkasaIndigo = Color.FromArgb(55, 48, 163);

        public decimal SonBakiye => _guncelBakiye;

        public AtmHavaleForm(long musteriId, string gonderenHesapNo, decimal mevcutBakiye)
        {
            _musteriId = musteriId;
            _gonderenHesapNo = gonderenHesapNo;
            _guncelBakiye = mevcutBakiye;
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = "Enkasa — Havale / FAST Transferi";
            this.Size = new Size(580, 560);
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
                Text = "ENKASA — HESAPLAR ARASI PARA TRANSFERİ",
                Font = new Font("Segoe UI", 14.5F, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(24, 20)
            };
            header.Controls.Add(lblHeader);
            this.Controls.Add(header);

            var cardBakiye = new Panel
            {
                Location = new Point(30, 85),
                Size = new Size(504, 55),
                BackColor = Color.White
            };
            var lblBakiyeBaslik = new Label
            {
                Text = $"Gönderen Hesap ({_gonderenHesapNo}) Bakiye:",
                Location = new Point(16, 17),
                AutoSize = true,
                Font = new Font("Segoe UI", 10F),
                ForeColor = Color.FromArgb(89, 89, 94)
            };
            lblBakiye = new Label
            {
                Text = $"{_guncelBakiye:N2} TL",
                Location = new Point(310, 14),
                AutoSize = true,
                Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42)
            };
            cardBakiye.Controls.Add(lblBakiyeBaslik);
            cardBakiye.Controls.Add(lblBakiye);
            this.Controls.Add(cardBakiye);

            var lblAlici = new Label
            {
                Text = "Alıcı Hesap Numarası (6 Hane):",
                Location = new Point(30, 155),
                AutoSize = true,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(71, 85, 105)
            };
            this.Controls.Add(lblAlici);

            txtAliciHesap = new TextBox
            {
                Location = new Point(30, 180),
                Size = new Size(504, 31),
                Font = new Font("Segoe UI", 12F),
                MaxLength = 10
            };
            this.Controls.Add(txtAliciHesap);

            var lblTutar = new Label
            {
                Text = "Gönderilecek Tutar (TL):",
                Location = new Point(30, 225),
                AutoSize = true,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(71, 85, 105)
            };
            this.Controls.Add(lblTutar);

            txtTutar = new TextBox
            {
                Location = new Point(30, 250),
                Size = new Size(504, 31),
                Font = new Font("Segoe UI", 12F),
                TextAlign = HorizontalAlignment.Right
            };
            this.Controls.Add(txtTutar);

            var lblAciklama = new Label
            {
                Text = "Transfer Açıklaması (Opsiyonel):",
                Location = new Point(30, 295),
                AutoSize = true,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(71, 85, 105)
            };
            this.Controls.Add(lblAciklama);

            txtAciklama = new TextBox
            {
                Location = new Point(30, 320),
                Size = new Size(504, 31),
                Font = new Font("Segoe UI", 11F),
                MaxLength = 80,
                Text = "Enkasa ATM Havale Transferi"
            };
            this.Controls.Add(txtAciklama);

            lblHata = new Label
            {
                Location = new Point(30, 365),
                Size = new Size(504, 40),
                ForeColor = Color.FromArgb(185, 28, 28),
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Visible = false
            };
            this.Controls.Add(lblHata);

            var btnGonder = new Button
            {
                Text = "HAVALEYİ ONAYLA  ➔",
                Location = new Point(284, 430),
                Size = new Size(250, 48),
                BackColor = EnkasaIndigo,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnGonder.FlatAppearance.BorderSize = 0;
            btnGonder.Click += BtnGonder_Click;
            this.AcceptButton = btnGonder;

            var btnIptal = new Button
            {
                Text = "Vazgeç",
                Location = new Point(30, 430),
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

            this.Controls.Add(btnGonder);
            this.Controls.Add(btnIptal);
        }

        private void BtnGonder_Click(object? sender, EventArgs e)
        {
            lblHata.Visible = false;
            string alici = txtAliciHesap.Text.Trim();
            string aciklama = txtAciklama.Text.Trim();

            if (string.IsNullOrEmpty(alici))
            {
                lblHata.Text = "Lütfen alıcı hesap numarasını giriniz.";
                lblHata.Visible = true;
                return;
            }

            if (!decimal.TryParse(txtTutar.Text.Trim(), out decimal tutar) || tutar <= 0)
            {
                lblHata.Text = "Lütfen geçerli bir transfer tutarı giriniz.";
                lblHata.Visible = true;
                return;
            }

            var onay = MessageBox.Show(
                $"Alıcı Hesap: {alici}\nTutar: {tutar:N2} TL\nAçıklama: {aciklama}\n\nHavaleyi onaylıyor musunuz?",
                "Enkasa — Havale Onayı",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (onay != DialogResult.Yes) return;

            try
            {
                _guncelBakiye = _musteriServisi.HavaleYap(_musteriId, alici, tutar, aciklama);
                MessageBox.Show(
                    $"Havale başarıyla tamamlandı!\n\nAlıcı Hesap: {alici}\nGönderilen Tutar: {tutar:N2} TL\nYeni Bakiye: {_guncelBakiye:N2} TL",
                    "Enkasa — Havale Başarılı",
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
