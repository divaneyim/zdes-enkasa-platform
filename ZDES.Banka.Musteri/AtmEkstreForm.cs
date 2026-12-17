using System;
using System.Drawing;
using System.Windows.Forms;
using ZDES.Core.Servisler;

namespace ZDES.Banka.Musteri
{
    public class AtmEkstreForm : Form
    {
        private readonly IMusteriServisi _musteriServisi = new MusteriServisi();
        private readonly long _musteriId;
        private readonly string _hesapNo;

        private DataGridView gridHareketler = null!;

        private static readonly Color EnkasaIndigo = Color.FromArgb(55, 48, 163);
        private static readonly Color EnkasaEmerald = Color.FromArgb(6, 95, 70);

        public AtmEkstreForm(long musteriId, string hesapNo)
        {
            _musteriId = musteriId;
            _hesapNo = hesapNo;
            InitializeComponent();
            HareketleriYukle();
        }

        private void InitializeComponent()
        {
            this.Text = "Enkasa — Hesap Hareketleri ve Dekont Dökümü";
            this.Size = new Size(820, 560);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.BackColor = Color.FromArgb(245, 246, 250);
            this.Font = new Font("Segoe UI", 10F);

            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 70,
                BackColor = EnkasaIndigo
            };

            var lblHeader = new Label
            {
                Text = $"ENKASA — HESAP HAREKETLERİ ({_hesapNo})",
                Font = new Font("Segoe UI", 15F, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(24, 20)
            };
            header.Controls.Add(lblHeader);
            this.Controls.Add(header);

            gridHareketler = new DataGridView
            {
                Location = new Point(24, 90),
                Size = new Size(755, 380),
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
            gridHareketler.EnableHeadersVisualStyles = false;
            gridHareketler.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(238, 242, 255);
            gridHareketler.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(15, 23, 42);
            gridHareketler.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            gridHareketler.ColumnHeadersHeight = 36;
            gridHareketler.RowTemplate.Height = 32;

            gridHareketler.Columns.Add("Tarih", "İşlem Tarihi");
            gridHareketler.Columns.Add("Tur", "İşlem Türü");
            gridHareketler.Columns.Add("Tutar", "Tutar (TL)");
            gridHareketler.Columns.Add("KarsiHesap", "Karşı Hesap");
            gridHareketler.Columns.Add("Bakiye", "Son Bakiye (TL)");

            gridHareketler.Columns["Tutar"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            gridHareketler.Columns["Bakiye"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            this.Controls.Add(gridHareketler);

            var btnKapat = new Button
            {
                Text = "Kapat",
                Location = new Point(640, 480),
                Size = new Size(140, 36),
                BackColor = EnkasaIndigo,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnKapat.FlatAppearance.BorderSize = 0;
            btnKapat.Click += (s, e) => this.Close();
            this.CancelButton = btnKapat;
            this.Controls.Add(btnKapat);
        }

        private void HareketleriYukle()
        {
            try
            {
                gridHareketler.Rows.Clear();
                var hareketler = _musteriServisi.HesapHareketleriGetir(_musteriId, 25);

                foreach (var h in hareketler)
                {
                    int r = gridHareketler.Rows.Add(
                        h.IslemTarihi.ToString("dd.MM.yyyy HH:mm"),
                        h.IslemTuru,
                        $"{h.Tutar:N2} TL",
                        h.KarsiHesapNo ?? "-",
                        $"{h.SonBakiye:N2} TL"
                    );

                    if (h.IslemTuru.Contains("YATIRMA") || h.IslemTuru.Contains("ALICI") || h.IslemTuru.Contains("IADE") || h.IslemTuru.Contains("TAHSILAT"))
                    {
                        gridHareketler.Rows[r].Cells["Tutar"].Style.ForeColor = EnkasaEmerald;
                    }
                    else
                    {
                        gridHareketler.Rows[r].Cells["Tutar"].Style.ForeColor = Color.FromArgb(185, 28, 28);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Hesap hareketleri yüklenemedi: " + ex.Message, "Enkasa ATM", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
