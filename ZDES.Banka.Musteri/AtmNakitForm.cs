using System;
using System.Drawing;
using System.Windows.Forms;
using ZDES.Core.Hatalar;
using ZDES.Core.Servisler;

namespace ZDES.Banka.Musteri
{
    public class AtmNakitForm : Form
    {
        private readonly IMusteriServisi _musteriServisi = new MusteriServisi();
        private readonly long _musteriId;
        private readonly bool _isCekme;
        private decimal _guncelBakiye;

        private Label lblBakiye = null!;
        private TextBox txtTutar = null!;
        private Label lblBilgi = null!;

        private static readonly Color EnkasaIndigo = Color.FromArgb(55, 48, 163);
        private static readonly Color EnkasaEmerald = Color.FromArgb(6, 95, 70);

        public decimal SonBakiye => _guncelBakiye;

        public AtmNakitForm(long musteriId, bool isCekme, decimal mevcutBakiye)
        {
            _musteriId = musteriId;
            _isCekme = isCekme;
            _guncelBakiye = mevcutBakiye;
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = _isCekme ? "Enkasa — Nakit Para Çekme" : "Enkasa — Nakit Para Yatırma";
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
                BackColor = _isCekme ? EnkasaIndigo : EnkasaEmerald
            };

            var lblHeader = new Label
            {
                Text = _isCekme ? "ENKASA ATM — NAKİT ÇEKME" : "ENKASA ATM — NAKİT YATIRMA",
                Font = new Font("Segoe UI", 15F, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(24, 20)
            };
            header.Controls.Add(lblHeader);
            this.Controls.Add(header);

            var cardBakiye = new Panel
            {
                Location = new Point(30, 90),
                Size = new Size(504, 60),
                BackColor = Color.White
            };
            var lblBakiyeBaslik = new Label
            {
                Text = "Mevcut Kullanılabilir Bakiye:",
                Location = new Point(16, 20),
                AutoSize = true,
                Font = new Font("Segoe UI", 10.5F, FontStyle.Regular),
                ForeColor = Color.FromArgb(89, 89, 94)
            };
            lblBakiye = new Label
            {
                Text = $"{_guncelBakiye:N2} TL",
                Location = new Point(230, 16),
                AutoSize = true,
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42)
            };
            cardBakiye.Controls.Add(lblBakiyeBaslik);
            cardBakiye.Controls.Add(lblBakiye);
            this.Controls.Add(cardBakiye);

            var lblHizli = new Label
            {
                Text = "Hızlı Tutar Seçin:",
                Location = new Point(30, 165),
                AutoSize = true,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(71, 85, 105)
            };
            this.Controls.Add(lblHizli);

            int[] hizliTutarlar = { 50, 100, 200, 500, 1000 };
            int btnX = 30;
            foreach (var t in hizliTutarlar)
            {
                var btnChip = new Button
                {
                    Text = $"{t} TL",
                    Tag = t,
                    Location = new Point(btnX, 195),
                    Size = new Size(92, 40),
                    BackColor = Color.White,
                    ForeColor = Color.FromArgb(15, 23, 42),
                    FlatStyle = FlatStyle.Flat,
                    Cursor = Cursors.Hand,
                    Font = new Font("Segoe UI", 10F, FontStyle.Bold)
                };
                btnChip.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
                btnChip.Click += (s, e) => { txtTutar.Text = t.ToString(); };
                this.Controls.Add(btnChip);
                btnX += 103;
            }

            var lblManuel = new Label
            {
                Text = "Veya Çekmek / Yatırmak İstediğiniz Tutarı Girin (TL):",
                Location = new Point(30, 255),
                AutoSize = true,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(71, 85, 105)
            };
            this.Controls.Add(lblManuel);

            txtTutar = new TextBox
            {
                Location = new Point(30, 285),
                Size = new Size(504, 34),
                Font = new Font("Segoe UI", 15F, FontStyle.Bold),
                TextAlign = HorizontalAlignment.Right
            };
            this.Controls.Add(txtTutar);

            lblBilgi = new Label
            {
                Location = new Point(30, 335),
                Size = new Size(504, 35),
                ForeColor = Color.FromArgb(185, 28, 28),
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Visible = false
            };
            this.Controls.Add(lblBilgi);

            var btnOnay = new Button
            {
                Text = _isCekme ? "PARAYI ÇEK  ➔" : "PARAYI YATIR  ➔",
                Location = new Point(290, 390),
                Size = new Size(244, 48),
                BackColor = _isCekme ? EnkasaIndigo : EnkasaEmerald,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnOnay.FlatAppearance.BorderSize = 0;
            btnOnay.Click += BtnOnay_Click;
            this.AcceptButton = btnOnay;

            var btnIptal = new Button
            {
                Text = "İptal",
                Location = new Point(30, 390),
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

            this.Controls.Add(btnOnay);
            this.Controls.Add(btnIptal);
        }

        private void BtnOnay_Click(object? sender, EventArgs e)
        {
            lblBilgi.Visible = false;

            if (!decimal.TryParse(txtTutar.Text.Trim(), out decimal tutar) || tutar <= 0)
            {
                lblBilgi.Text = "Lütfen geçerli ve pozitif bir tutar giriniz.";
                lblBilgi.Visible = true;
                return;
            }

            try
            {
                if (_isCekme)
                {
                    _guncelBakiye = _musteriServisi.ParaCek(_musteriId, tutar);
                    MessageBox.Show(
                        $"Lütfen paranızı bölmeden alınız.\n\nÇekilen Tutar: {tutar:N2} TL\nYeni Bakiye: {_guncelBakiye:N2} TL\n\nİşlem Başarıyla Gerçekleşti.",
                        "Enkasa — Para Çekme Başarılı",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
                else
                {
                    _guncelBakiye = _musteriServisi.ParaYatir(_musteriId, tutar);
                    MessageBox.Show(
                        $"Paranız hesabınıza başarıyla aktarıldı.\n\nYatırılan Tutar: {tutar:N2} TL\nYeni Bakiye: {_guncelBakiye:N2} TL\n\nİşlem Başarıyla Gerçekleşti.",
                        "Enkasa — Para Yatırma Başarılı",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }

                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (BankaIslemException bex)
            {
                lblBilgi.Text = bex.Message;
                lblBilgi.Visible = true;
            }
            catch (Exception ex)
            {
                lblBilgi.Text = "İşlem sırasında hata oluştu: " + ex.Message;
                lblBilgi.Visible = true;
            }
        }
    }
}
