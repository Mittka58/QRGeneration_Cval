using Microsoft.Data.Sqlite;
using QRCoder;
using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace QRCeneration
{
    public class Form1 : Form
    {
        private string databasePath = "qrcodes.db";
        private ListBox listBoxQRCodes;
        private PictureBox pictureBoxQR;
        private TextBox txtUrl;
        private TextBox txtDescription;
        private Button btnGenerate;
        private Button btnSave;
        private Button btnDelete;
        private Button btnExport;
        private Button btnRefresh;
        private Label lblStatus;
        private byte[] currentQRCodeBytes;
        private string currentQRUrl;

        public Form1()
        {
            InitializeComponent();
            InitializeDatabase();
            LoadQRCodes();
        }

        private void InitializeComponent()
        {
            this.Text = "QRCen - Генератор и менеджер QR-кодов";
            this.Size = new Size(1000, 700);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(240, 240, 245);

            // Создаем основные панели
            var mainPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(10),
                BackColor = Color.FromArgb(240, 240, 245)
            };
            mainPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40F));
            mainPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60F));

            // Левая панель - список QR-кодов
            var leftPanel = CreateLeftPanel();

            // Правая панель - генератор и просмотр
            var rightPanel = CreateRightPanel();

            mainPanel.Controls.Add(leftPanel, 0, 0);
            mainPanel.Controls.Add(rightPanel, 1, 0);

            this.Controls.Add(mainPanel);
        }

        private Panel CreateLeftPanel()
        {
            var panel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(5),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };

            var lblTitle = new Label
            {
                Text = "Сохраненные QR-коды",
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                Location = new Point(10, 10),
                Size = new Size(300, 30),
                ForeColor = Color.FromArgb(64, 64, 64)
            };

            listBoxQRCodes = new ListBox
            {
                Location = new Point(10, 50),
                Size = new Size(350, 450),
                Font = new Font("Consolas", 10),
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = 60,
                BackColor = Color.FromArgb(250, 250, 255),
                BorderStyle = BorderStyle.FixedSingle
            };
            listBoxQRCodes.DrawItem += ListBoxQRCodes_DrawItem;
            listBoxQRCodes.SelectedIndexChanged += ListBoxQRCodes_SelectedIndexChanged;

            btnRefresh = CreateStyledButton("🔄 Обновить список", new Point(10, 510), new Size(350, 40), Color.FromArgb(0, 120, 215));
            btnRefresh.Click += BtnRefresh_Click;

            panel.Controls.AddRange(new Control[] { lblTitle, listBoxQRCodes, btnRefresh });
            return panel;
        }

        private Panel CreateRightPanel()
        {
            var panel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(10),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };

            // Заголовок
            var lblTitle = new Label
            {
                Text = "Генерация нового QR-кода",
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                Location = new Point(10, 10),
                Size = new Size(500, 30),
                ForeColor = Color.FromArgb(64, 64, 64)
            };

            // URL ввод
            var lblUrl = new Label
            {
                Text = "URL:",
                Font = new Font("Segoe UI", 10),
                Location = new Point(10, 60),
                Size = new Size(50, 25),
                TextAlign = ContentAlignment.MiddleRight
            };

            txtUrl = new TextBox
            {
                Location = new Point(70, 60),
                Size = new Size(450, 25),
                Font = new Font("Segoe UI", 10),
                BorderStyle = BorderStyle.FixedSingle,
                Text = "https://"
            };

            // Описание
            var lblDesc = new Label
            {
                Text = "Описание:",
                Font = new Font("Segoe UI", 10),
                Location = new Point(10, 100),
                Size = new Size(50, 25),
                TextAlign = ContentAlignment.MiddleRight
            };

            txtDescription = new TextBox
            {
                Location = new Point(70, 100),
                Size = new Size(450, 25),
                Font = new Font("Segoe UI", 10),
                BorderStyle = BorderStyle.FixedSingle
            };

            // Кнопки действий
            btnGenerate = CreateStyledButton("🎲 Сгенерировать QR-код", new Point(10, 140), new Size(220, 35), Color.FromArgb(0, 150, 136));
            btnGenerate.Click += BtnGenerate_Click;

            btnSave = CreateStyledButton("💾 Сохранить в БД", new Point(240, 140), new Size(140, 35), Color.FromArgb(76, 175, 80));
            btnSave.Click += BtnSave_Click;
            btnSave.Enabled = false;

            btnExport = CreateStyledButton("📁 Экспорт в PNG", new Point(390, 140), new Size(130, 35), Color.FromArgb(255, 152, 0));
            btnExport.Click += BtnExport_Click;
            btnExport.Enabled = false;

            // PictureBox для QR-кода
            pictureBoxQR = new PictureBox
            {
                Location = new Point(10, 190),
                Size = new Size(300, 300),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                SizeMode = PictureBoxSizeMode.Zoom
            };

            // Информация о текущем QR
            var lblCurrentInfo = new Label
            {
                Text = "Текущий QR-код:",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Location = new Point(320, 190),
                Size = new Size(200, 20)
            };

            var lblCurrentUrl = new Label
            {
                Text = "URL: не выбран",
                Font = new Font("Segoe UI", 9),
                Location = new Point(320, 220),
                Size = new Size(250, 40),
                AutoSize = false
            };

            // Кнопки управления для выбранного из списка
            btnDelete = CreateStyledButton("🗑️ Удалить из БД", new Point(320, 300), new Size(120, 35), Color.FromArgb(244, 67, 54));
            btnDelete.Click += BtnDelete_Click;
            btnDelete.Enabled = false;

            btnExport = CreateStyledButton("📥 Экспорт выбранного", new Point(450, 300), new Size(120, 35), Color.FromArgb(33, 150, 243));
            btnExport.Click += BtnExportSelected_Click;
            btnExport.Enabled = false;

            // Статус бар
            lblStatus = new Label
            {
                Text = "Готов к работе",
                Font = new Font("Segoe UI", 9),
                Location = new Point(10, 500),
                Size = new Size(550, 30),
                ForeColor = Color.FromArgb(100, 100, 100),
                TextAlign = ContentAlignment.MiddleLeft
            };

            panel.Controls.AddRange(new Control[] {
                lblTitle, lblUrl, txtUrl, lblDesc, txtDescription,
                btnGenerate, btnSave, pictureBoxQR, lblCurrentInfo, lblCurrentUrl,
                btnDelete, btnExport, lblStatus
            });

            return panel;
        }

        private Button CreateStyledButton(string text, Point location, Size size, Color backColor)
        {
            return new Button
            {
                Text = text,
                Location = location,
                Size = size,
                BackColor = backColor,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                FlatAppearance = { BorderSize = 0 },
                Cursor = Cursors.Hand
            };
        }

        private void ListBoxQRCodes_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0) return;

            e.DrawBackground();

            var item = listBoxQRCodes.Items[e.Index] as QRCodeDisplayItem;
            if (item != null)
            {
                // Рисуем фон
                using (var backBrush = new SolidBrush(e.BackColor))
                {
                    e.Graphics.FillRectangle(backBrush, e.Bounds);
                }

                // Рисуем ID и дату
                using (var font = new Font("Segoe UI", 9, FontStyle.Bold))
                using (var brush = new SolidBrush(Color.FromArgb(64, 64, 64)))
                {
                    e.Graphics.DrawString($"ID: {item.Id} | {item.CreatedAt:dd.MM.yyyy HH:mm}",
                        font, brush, e.Bounds.X + 5, e.Bounds.Y + 5);
                }

                // Рисуем URL (обрезаем если длинный)
                using (var font = new Font("Segoe UI", 8))
                using (var brush = new SolidBrush(Color.FromArgb(0, 120, 215)))
                {
                    string displayUrl = item.Url.Length > 50 ? item.Url.Substring(0, 47) + "..." : item.Url;
                    e.Graphics.DrawString(displayUrl, font, brush, e.Bounds.X + 5, e.Bounds.Y + 25);
                }

                // Рисуем описание если есть
                if (!string.IsNullOrEmpty(item.Description))
                {
                    using (var font = new Font("Segoe UI", 8, FontStyle.Italic))
                    using (var brush = new SolidBrush(Color.FromArgb(100, 100, 100)))
                    {
                        string displayDesc = item.Description.Length > 40 ?
                            item.Description.Substring(0, 37) + "..." : item.Description;
                        e.Graphics.DrawString($"📝 {displayDesc}", font, brush, e.Bounds.X + 5, e.Bounds.Y + 40);
                    }
                }
            }

            e.DrawFocusRectangle();
        }

        private void ListBoxQRCodes_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (listBoxQRCodes.SelectedItem is QRCodeDisplayItem selected)
            {
                LoadQRCodeFromDB(selected.Id);
                btnDelete.Enabled = true;
                btnExport.Enabled = true;
            }
            else
            {
                btnDelete.Enabled = false;
                btnExport.Enabled = false;
            }
        }

        private void InitializeDatabase()
        {
            try
            {
                using (var connection = new SQLiteConnection($"Data Source={databasePath};Version=3;"))
                {
                    connection.Open();

                    string createTableQuery = @"
                        CREATE TABLE IF NOT EXISTS QRCodes (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            Url TEXT NOT NULL,
                            QRCodeImage BLOB NOT NULL,
                            CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
                            Description TEXT
                        )";

                    using (var command = new SQLiteCommand(createTableQuery, connection))
                    {
                        command.ExecuteNonQuery();
                    }
                }
                UpdateStatus("База данных инициализирована", StatusType.Success);
            }
            catch (Exception ex)
            {
                UpdateStatus($"Ошибка БД: {ex.Message}", StatusType.Error);
            }
        }

        private void LoadQRCodes()
        {
            try
            {
                listBoxQRCodes.Items.Clear();

                using (var connection = new SQLiteConnection($"Data Source={databasePath};Version=3;"))
                {
                    connection.Open();

                    string selectQuery = "SELECT Id, Url, CreatedAt, Description FROM QRCodes ORDER BY CreatedAt DESC";

                    using (var command = new SQLiteCommand(selectQuery, connection))
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            listBoxQRCodes.Items.Add(new QRCodeDisplayItem
                            {
                                Id = reader.GetInt32(0),
                                Url = reader.GetString(1),
                                CreatedAt = reader.GetDateTime(2),
                                Description = reader.IsDBNull(3) ? "" : reader.GetString(3)
                            });
                        }
                    }
                }

                UpdateStatus($"Загружено {listBoxQRCodes.Items.Count} QR-кодов", StatusType.Info);
            }
            catch (Exception ex)
            {
                UpdateStatus($"Ошибка загрузки: {ex.Message}", StatusType.Error);
            }
        }

        private void LoadQRCodeFromDB(int id)
        {
            try
            {
                using (var connection = new SQLiteConnection($"Data Source={databasePath};Version=3;"))
                {
                    connection.Open();

                    string selectQuery = "SELECT Url, QRCodeImage FROM QRCodes WHERE Id = @id";

                    using (var command = new SQLiteCommand(selectQuery, connection))
                    {
                        command.Parameters.AddWithValue("@id", id);

                        using (var reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                currentQRUrl = reader.GetString(0);
                                byte[] imageData = (byte[])reader["QRCodeImage"];

                                using (var ms = new MemoryStream(imageData))
                                {
                                    pictureBoxQR.Image = Image.FromStream(ms);
                                }

                                UpdateStatus($"Загружен QR-код: {currentQRUrl}", StatusType.Success);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                UpdateStatus($"Ошибка загрузки: {ex.Message}", StatusType.Error);
            }
        }

        private void BtnGenerate_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtUrl.Text) || txtUrl.Text == "https://")
            {
                MessageBox.Show("Введите корректный URL!", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (QRCodeGenerator qrGenerator = new QRCodeGenerator())
                {
                    QRCodeData qrCodeData = qrGenerator.CreateQrCode(txtUrl.Text, QRCodeGenerator.ECCLevel.Q);

                    using (PngByteQRCode qrCode = new PngByteQRCode(qrCodeData))
                    {
                        currentQRCodeBytes = qrCode.GetGraphic(20);

                        using (var ms = new MemoryStream(currentQRCodeBytes))
                        {
                            pictureBoxQR.Image = Image.FromStream(ms);
                        }

                        currentQRUrl = txtUrl.Text;
                        btnSave.Enabled = true;

                        UpdateStatus("QR-код сгенерирован", StatusType.Success);
                    }
                }
            }
            catch (Exception ex)
            {
                UpdateStatus($"Ошибка генерации: {ex.Message}", StatusType.Error);
            }
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (currentQRCodeBytes == null || string.IsNullOrEmpty(currentQRUrl))
            {
                MessageBox.Show("Сначала сгенерируйте QR-код!", "Ошибка",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (var connection = new SQLiteConnection($"Data Source={databasePath};Version=3;"))
                {
                    connection.Open();

                    string insertQuery = @"
                        INSERT INTO QRCodes (Url, QRCodeImage, Description)
                        VALUES (@url, @qrCodeImage, @description)";

                    using (var command = new SQLiteCommand(insertQuery, connection))
                    {
                        command.Parameters.AddWithValue("@url", currentQRUrl);
                        command.Parameters.AddWithValue("@qrCodeImage", currentQRCodeBytes);
                        command.Parameters.AddWithValue("@description", txtDescription.Text ?? "");

                        command.ExecuteNonQuery();
                    }
                }

                txtDescription.Clear();
                btnSave.Enabled = false;
                LoadQRCodes();

                UpdateStatus("QR-код сохранен в базу данных", StatusType.Success);
            }
            catch (Exception ex)
            {
                UpdateStatus($"Ошибка сохранения: {ex.Message}", StatusType.Error);
            }
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            if (listBoxQRCodes.SelectedItem is QRCodeDisplayItem selected)
            {
                var result = MessageBox.Show($"Удалить QR-код ID {selected.Id}?\nURL: {selected.Url}",
                    "Подтверждение удаления", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

                if (result == DialogResult.Yes)
                {
                    try
                    {
                        using (var connection = new SQLiteConnection($"Data Source={databasePath};Version=3;"))
                        {
                            connection.Open();

                            string deleteQuery = "DELETE FROM QRCodes WHERE Id = @id";

                            using (var command = new SQLiteCommand(deleteQuery, connection))
                            {
                                command.Parameters.AddWithValue("@id", selected.Id);
                                command.ExecuteNonQuery();
                            }
                        }

                        pictureBoxQR.Image = null;
                        LoadQRCodes();
                        UpdateStatus("QR-код удален", StatusType.Success);
                    }
                    catch (Exception ex)
                    {
                        UpdateStatus($"Ошибка удаления: {ex.Message}", StatusType.Error);
                    }
                }
            }
        }

        private void BtnExportSelected_Click(object sender, EventArgs e)
        {
            if (listBoxQRCodes.SelectedItem is QRCodeDisplayItem selected)
            {
                ExportQRCode(selected.Id, selected.Url, selected.Description);
            }
        }

        private void BtnExport_Click(object sender, EventArgs e)
        {
            if (currentQRCodeBytes != null && !string.IsNullOrEmpty(currentQRUrl))
            {
                ExportQRCode(0, currentQRUrl, txtDescription.Text, currentQRCodeBytes);
            }
        }

        private void ExportQRCode(int id, string url, string description, byte[]? imageBytes = null)
        {
            try
            {
                byte[] bytesToExport = imageBytes;

                if (bytesToExport == null && id > 0)
                {
                    using (var connection = new SQLiteConnection($"Data Source={databasePath};Version=3;"))
                    {
                        connection.Open();

                        string selectQuery = "SELECT QRCodeImage FROM QRCodes WHERE Id = @id";

                        using (var command = new SQLiteCommand(selectQuery, connection))
                        {
                            command.Parameters.AddWithValue("@id", id);
                            bytesToExport = (byte[])command.ExecuteScalar();
                        }
                    }
                }

                if (bytesToExport != null)
                {
                    using (SaveFileDialog sfd = new SaveFileDialog())
                    {
                        sfd.Filter = "PNG Image|*.png";
                        sfd.FileName = $"QRCen_{DateTime.Now:yyyyMMdd_HHmmss}.png";
                        sfd.Title = "Сохранить QR-код как PNG";

                        if (sfd.ShowDialog() == DialogResult.OK)
                        {
                            File.WriteAllBytes(sfd.FileName, bytesToExport);
                            UpdateStatus($"QR-код экспортирован: {sfd.FileName}", StatusType.Success);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                UpdateStatus($"Ошибка экспорта: {ex.Message}", StatusType.Error);
            }
        }

        private void BtnRefresh_Click(object sender, EventArgs e)
        {
            LoadQRCodes();
        }

        private void UpdateStatus(string message, StatusType type)
        {
            lblStatus.Text = $"📌 {DateTime.Now:HH:mm:ss} - {message}";

            switch (type)
            {
                case StatusType.Success:
                    lblStatus.ForeColor = Color.Green;
                    break;
                case StatusType.Error:
                    lblStatus.ForeColor = Color.Red;
                    break;
                case StatusType.Info:
                    lblStatus.ForeColor = Color.FromArgb(100, 100, 100);
                    break;
            }
        }

        private enum StatusType
        {
            Success,
            Error,
            Info
        }

        private class QRCodeDisplayItem
        {
            public int Id { get; set; }
            public string Url { get; set; } = "";
            public DateTime CreatedAt { get; set; }
            public string Description { get; set; } = "";

            public override string ToString()
            {
                return $"{Id}: {Url} ({CreatedAt:dd.MM.yyyy})";
            }
        }
    }
}