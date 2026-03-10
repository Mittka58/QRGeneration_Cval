using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Data.Sqlite;

namespace QRCeneration
{
    public class QRCodeRecord
    {
        public int Id { get; set; }
        public string Url { get; set; }
        public byte[] QRCodeImage { get; set; }
        public DateTime CreatedAt { get; set; }
        public string Description { get; set; }
    }

    public class QRCodeDatabaseService
    {
        private readonly string _databasePath;

        public QRCodeDatabaseService(string databasePath)
        {
            _databasePath = databasePath;
        }

        public List<QRCodeRecord> GetAllQRCodes()
        {
            var qrCodes = new List<QRCodeRecord>();

            using (var connection = new SqliteConnection($"Data Source={_databasePath}"))
            {
                connection.Open();

                var selectCmd = connection.CreateCommand();
                selectCmd.CommandText = "SELECT Id, Url, QRCodeImage, CreatedAt, Description FROM QRCodes ORDER BY CreatedAt DESC";

                using (var reader = selectCmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        qrCodes.Add(new QRCodeRecord
                        {
                            Id = reader.GetInt32(0),
                            Url = reader.GetString(1),
                            QRCodeImage = (byte[])reader["QRCodeImage"],
                            CreatedAt = reader.GetDateTime(3),
                            Description = reader.IsDBNull(4) ? null : reader.GetString(4)
                        });
                    }
                }
            }

            return qrCodes;
        }

        public QRCodeRecord GetQRCodeById(int id)
        {
            using (var connection = new SqliteConnection($"Data Source={_databasePath}"))
            {
                connection.Open();

                var selectCmd = connection.CreateCommand();
                selectCmd.CommandText = "SELECT Id, Url, QRCodeImage, CreatedAt, Description FROM QRCodes WHERE Id = $id";
                selectCmd.Parameters.AddWithValue("$id", id);

                using (var reader = selectCmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return new QRCodeRecord
                        {
                            Id = reader.GetInt32(0),
                            Url = reader.GetString(1),
                            QRCodeImage = (byte[])reader["QRCodeImage"],
                            CreatedAt = reader.GetDateTime(3),
                            Description = reader.IsDBNull(4) ? null : reader.GetString(4)
                        };
                    }
                }
            }

            return null;
        }

        public void ExportQRCodeToFile(int id, string outputPath)
        {
            var qrCode = GetQRCodeById(id);
            if (qrCode != null)
            {
                File.WriteAllBytes(outputPath, qrCode.QRCodeImage);
                Console.WriteLine($"✅ QRCen: QR-код экспортирован в файл: {outputPath}");
                Console.WriteLine($"🔗 URL: {qrCode.Url}");
            }
            else
            {
                Console.WriteLine($"❌ QRCen: QR-код с ID {id} не найден.");
            }
        }

        public bool DeleteQRCode(int id)
        {
            using (var connection = new SqliteConnection($"Data Source={_databasePath}"))
            {
                connection.Open();

                var deleteCmd = connection.CreateCommand();
                deleteCmd.CommandText = "DELETE FROM QRCodes WHERE Id = $id";
                deleteCmd.Parameters.AddWithValue("$id", id);

                int rowsAffected = deleteCmd.ExecuteNonQuery();
                return rowsAffected > 0;
            }
        }

        public int GetQRCodesCount()
        {
            using (var connection = new SqliteConnection($"Data Source={_databasePath}"))
            {
                connection.Open();

                var countCmd = connection.CreateCommand();
                countCmd.CommandText = "SELECT COUNT(*) FROM QRCodes";

                return Convert.ToInt32(countCmd.ExecuteScalar());
            }
        }
    }
}