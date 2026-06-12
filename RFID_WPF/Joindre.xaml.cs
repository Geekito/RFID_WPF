using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using RRU4DotNet;
using System.Threading;
using MySql.Data.MySqlClient;
using System.IO;
using IOPath = System.IO.Path;

namespace RFID_WPF
{
    public partial class Joindre : Window
    {
        public Joindre()
        {
            InitializeComponent();
            
        }

        private void Initialisation(object sender, RoutedEventArgs e)//ce qui suit s'effectue à l'ouverture de la fenêtre
        {
            //je mets les requête dans le constructeur
            string[] lignes = File.ReadAllLines("@sql.txt");
            string connectionString = lignes[0];//connexion à la bdd
            string select_image = lignes[3];//requête pour sélectionner les images
            using (MySqlConnection connection = new MySqlConnection(connectionString))
            {
                connection.Open();

                using (MySqlCommand command = new MySqlCommand(select_image, connection))
                {
                    using (MySqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read() != false)
                        {
                            // Affichage des infos dans les champs de l'interface

                            ListBoxImage.Items.Add(reader.GetString("NOM_IMAGE"));
                        }
                    }
                }
            }
        }

        private void Choix_Photo(object sender, SelectionChangedEventArgs e)
        {
            string image = ListBoxImage.SelectedItem.ToString();
            if(!string.IsNullOrWhiteSpace(image))//on vérifie le nom du fichier
            {
                if(!IOPath.IsPathRooted(image))//on récupère le chemin
                {
                    image = IOPath.Combine(AppDomain.CurrentDomain.BaseDirectory, image);
                }
                if (File.Exists(image))//on vérifie l'existence de la photo
                {   
                    try
                    {
                        Uri objet = new Uri(image, UriKind.Absolute);
                        BitmapImage bitmap1 = new BitmapImage(objet);
                        PictureBox.Source = bitmap1;
                        PictureBox.Visibility = Visibility.Visible;
                    }
                    catch(Exception ex)
                    {
                        MessageBox.Show("Erreur lors de l'affichage de l'image " + ex.Message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                        PictureBox.Visibility = Visibility.Hidden;
                        PictureBox.Source = null;
                    }
                }
            }
        }

        private void retour_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void enregistrer_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;// utile pour transferer la valeur
            Close();
        }
    }
}
