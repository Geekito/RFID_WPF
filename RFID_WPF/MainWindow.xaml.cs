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
using System.Windows.Navigation;
using System.Diagnostics;
using System.Windows.Shapes;
using System.IO;
using System.Threading;

namespace RFID_WPF
{

	public partial class MainWindow : Window
	{
		public MainWindow()
		{
			InitializeComponent();
		}
		private void OuvrirFenetre(Window nouvelleFenetre)
		{
			nouvelleFenetre.Show();
		}
		private void Ajouter_Click(object sender, RoutedEventArgs e)
		{
			OuvrirFenetre(new Ajouter());
		}
		private void Supprimer_Click(object sender, RoutedEventArgs e)
		{
			OuvrirFenetre(new Supprimer());
		}
		private void Dupliquer_Click(object sender, RoutedEventArgs e)
		{
			OuvrirFenetre(new Dupliquer());
		}
		private void Modifier_Click(object sender, RoutedEventArgs e)
		{
			OuvrirFenetre(new Modifier());
		}
		private void Préparer_Click(object sender, RoutedEventArgs e)
		{
			OuvrirFenetre(new Préparer());
		}
		private void Retourner_Click(object sender, RoutedEventArgs e)
		{
			OuvrirFenetre(new Retourner());
		}
        private void Notice_Click(object sender, RoutedEventArgs e)
        {
			// Nom de votre fichier PDF (s'il est à la racine du projet)
			string nomFichier = "Notice.pdf";

			// Récupère le chemin absolu du fichier dans le dossier de l'application
			string cheminComplet = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Ressources", nomFichier);

			// On vérifie d'abord si le fichier existe pour éviter un crash
			if (File.Exists(cheminComplet))
			{
				try
				{
					// Configuration pour lancer le fichier avec l'application par défaut
					ProcessStartInfo psi = new ProcessStartInfo
					{
						FileName = cheminComplet,
						UseShellExecute = true // Indispensable pour l'ouverture de fichiers sous .NET Core / .NET 5+
					};

					Process.Start(psi);
				}
				catch (Exception ex)
				{
					MessageBox.Show($"Impossible d'ouvrir le fichier : {ex.Message}", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
				}
			}
			else
			{
				MessageBox.Show("Le fichier PDF est introuvable dans le dossier de l'application.", "Fichier manquant", MessageBoxButton.OK, MessageBoxImage.Warning);
			}
		}
    }
}
