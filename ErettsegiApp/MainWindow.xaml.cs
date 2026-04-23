using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Data.Sqlite;
using Microsoft.Win32;

namespace ErettsegiApp
{
    public partial class MainWindow : Window
    {
        string dbPath = "Data Source=erettsegi_pro.db";
        List<Jutalom> jutalmak = new List<Jutalom>();

        public MainWindow()
        {
            InitializeComponent();
            AdatbazisInit();
            ListaFrissites();
        }

        private void AdatbazisInit()
        {
            using (var conn = new SqliteConnection(dbPath))
            {
                conn.Open();
                string sql = @"CREATE TABLE IF NOT EXISTS Tetelek (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Tantargy TEXT, Sorszam INTEGER, Cim TEXT, 
                    Leiras TEXT, Megtanulva INTEGER, 
                    MegtanulvaDatuma TEXT, Nehezseg TEXT, Irasbeli INTEGER)";
                new SqliteCommand(sql, conn).ExecuteNonQuery();
            }
        }

        private void ListaFrissites()
        {
            List<Tetel> lista = new List<Tetel>();
            using (var conn = new SqliteConnection(dbPath))
            {
                conn.Open();
                var cmd = new SqliteCommand("SELECT * FROM Tetelek", conn);
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        lista.Add(new Tetel
                        {
                            Id = reader.GetInt32(0),
                            Tantargy = reader.IsDBNull(1) ? "" : reader.GetString(1),
                            Sorszam = reader.IsDBNull(2) ? 0 : reader.GetInt32(2),
                            Cim = reader.IsDBNull(3) ? "" : reader.GetString(3),
                            Leiras = reader.IsDBNull(4) ? "" : reader.GetString(4),
                            Megtanulva = reader.GetInt32(5) == 1,
                            MegtanulvaDatuma = reader.IsDBNull(6) ? "" : reader.GetString(6),
                            Nehezseg = reader.IsDBNull(7) ? "Közepes" : reader.GetString(7)
                        });
                    }
                }
            }
            dgTetelek.ItemsSource = lista;

            int osszes = lista.Count;
            int kesz = lista.Count(x => x.Megtanulva);
            lblStat.Text = $"Hátralévő tételek: {osszes - kesz} db";
            lblSajatStat.Text = osszes > 0 ? $"Haladás: {Math.Round((double)kesz / osszes * 100)}% ({kesz}/{osszes})" : "Haladás: 0%";

            // Jutalom ellenőrzés
            var elért = jutalmak.FirstOrDefault(j => kesz >= j.CelErtek);
            if (elért != null)
            {
                MessageBox.Show($"GRATULÁLOK! Elérted a célt: {elért.Nev}", "Jutalom Megszerezve!");
                jutalmak.Remove(elért);
            }
        }

        private void BtnMentes_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtCim.Text)) return;

            // Ismétlés ellenőrzés
            if (CheckDuplicate(txtTantargy.Text, txtCim.Text))
            {
                MessageBox.Show("Ez a tétel már létezik!");
                return;
            }

            using (var conn = new SqliteConnection(dbPath))
            {
                conn.Open();
                var cmd = new SqliteCommand("INSERT INTO Tetelek (Tantargy, Sorszam, Cim, Leiras, Megtanulva, Nehezseg, Irasbeli) VALUES (@t, @s, @c, @l, 0, @n, @i)", conn);
                cmd.Parameters.AddWithValue("@t", txtTantargy.Text);
                cmd.Parameters.AddWithValue("@s", int.TryParse(txtSorszam.Text, out int s) ? s : 0);
                cmd.Parameters.AddWithValue("@c", txtCim.Text);
                cmd.Parameters.AddWithValue("@l", txtLeiras.Text);
                cmd.Parameters.AddWithValue("@n", (cbNehezseg.SelectedItem as ComboBoxItem).Content.ToString());
                cmd.Parameters.AddWithValue("@i", int.TryParse(txtIrasbeli.Text, out int i) ? i : 0);
                cmd.ExecuteNonQuery();
            }
            ListaFrissites();
            MessageBox.Show("Tétel mentve!");
        }

        private bool CheckDuplicate(string t, string c)
        {
            using (var conn = new SqliteConnection(dbPath))
            {
                conn.Open();
                var cmd = new SqliteCommand("SELECT COUNT(*) FROM Tetelek WHERE Tantargy=@t AND Cim=@c", conn);
                cmd.Parameters.AddWithValue("@t", t);
                cmd.Parameters.AddWithValue("@c", c);
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        private void BtnKesz_Click(object sender, RoutedEventArgs e)
        {
            if (dgTetelek.SelectedItem is Tetel kijelolt)
            {
                using (var conn = new SqliteConnection(dbPath))
                {
                    conn.Open();
                    var cmd = new SqliteCommand("UPDATE Tetelek SET Megtanulva = 1, MegtanulvaDatuma = @d WHERE Id = @id", conn);
                    cmd.Parameters.AddWithValue("@d", DateTime.Now.ToString("yyyy.MM.dd"));
                    cmd.Parameters.AddWithValue("@id", kijelolt.Id);
                    cmd.ExecuteNonQuery();
                }
                ListaFrissites();
            }
        }

        private void BtnTorles_Click(object sender, RoutedEventArgs e)
        {
            if (dgTetelek.SelectedItem is Tetel kijelolt)
            {
                using (var conn = new SqliteConnection(dbPath))
                {
                    conn.Open();
                    var cmd = new SqliteCommand("DELETE FROM Tetelek WHERE Id = @id", conn);
                    cmd.Parameters.AddWithValue("@id", kijelolt.Id);
                    cmd.ExecuteNonQuery();
                }
                ListaFrissites();
            }
        }

        private void BtnExport_Click(object sender, RoutedEventArgs e)
        {
            var lista = dgTetelek.ItemsSource as List<Tetel>;
            string json = JsonSerializer.Serialize(lista);
            File.WriteAllText("export.json", json);
            MessageBox.Show("Exportálva: export.json");
        }

        private void BtnImport_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog();
            if (ofd.ShowDialog() == true)
            {
                var import = JsonSerializer.Deserialize<List<Tetel>>(File.ReadAllText(ofd.FileName));
                foreach (var t in import)
                {
                    if (!CheckDuplicate(t.Tantargy, t.Cim))
                    {
                        using (var conn = new SqliteConnection(dbPath))
                        {
                            conn.Open();
                            var cmd = new SqliteCommand("INSERT INTO Tetelek (Tantargy, Sorszam, Cim, Leiras, Megtanulva, Nehezseg) VALUES (@t,@s,@c,@l,0,@n)", conn);
                            cmd.Parameters.AddWithValue("@t", t.Tantargy);
                            cmd.Parameters.AddWithValue("@s", t.Sorszam);
                            cmd.Parameters.AddWithValue("@c", t.Cim);
                            cmd.Parameters.AddWithValue("@l", t.Leiras);
                            cmd.Parameters.AddWithValue("@n", t.Nehezseg);
                            cmd.ExecuteNonQuery();
                        }
                    }
                }
                ListaFrissites();
            }
        }

        private void BtnOsszehasonlit_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog();
            if (ofd.ShowDialog() == true)
            {
                var masik = JsonSerializer.Deserialize<List<Tetel>>(File.ReadAllText(ofd.FileName));
                int masikKesz = masik.Count(x => x.Megtanulva);
                int sajatKesz = (dgTetelek.ItemsSource as List<Tetel>).Count(x => x.Megtanulva);
                lblOsszehasonlitas.Text = $"Összehasonlítás: Te {sajatKesz}, Másik: {masikKesz} tételt tud.";
            }
        }

        private void BtnJutalomMentes_Click(object sender, RoutedEventArgs e)
        {
            if (int.TryParse(txtJutalomCel.Text, out int c))
            {
                jutalmak.Add(new Jutalom { Nev = txtJutalomNev.Text, CelErtek = c });
                MessageBox.Show("Jutalom kitűzve!");
            }
        }
    }
}