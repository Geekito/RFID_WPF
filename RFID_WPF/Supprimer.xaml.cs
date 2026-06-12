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

namespace RFID_WPF
{
    public partial class Supprimer : Window
    {
        // Création d'une instance du lecteur RFID
        public static readonly CRRU4 Reader = new CRRU4();

        // Événement utilisé pour synchroniser l’attente des résultats du lecteur
        public static readonly AutoResetEvent ResultHandlerEvent = new AutoResetEvent(false);

        // Drapeau indiquant le résultat de la dernière opération du lecteur
        public static tResultFlag _readerResultFlag;

        // Liste des EPC (identifiants RFID) détectés
        public static List<string> EPCList = new List<string>();

        public Supprimer()
        {
            InitializeComponent();

            // Définition des fonctions de rappel pour le traitement des résultats
            Reader.SetResultHandlerSyncGetEPCs(ResultHandlerSyncGetEPCs);
            Reader.SetResultHandlerSetExtendedResultFlag(ResultHandlerSetExtendedResultFlag);
        }

        // Lance une lecture synchrone des EPCs (identifiants RFID)
        private static void CallSyncGetEPCs()
        {
            if (CallSetExtendedResultFlag(tExtendedResultFlagMask.ERFM_A | tExtendedResultFlagMask.ERFM_R))
            {
                ResultHandlerEvent.Reset();
                var readerErrorCode = Reader.SyncGetEPCs();

                if (readerErrorCode == tReaderErrorCode.REC_NoError)
                {
                    if (ResultHandlerEvent.WaitOne(TimeSpan.FromSeconds(10)))
                    {
                        if (_readerResultFlag != tResultFlag.RF_NoError)
                        {
                            MessageBox.Show("La commande \"SyncGetEPCs\" renvoie l'erreur :" + _readerResultFlag, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                    else
                    {
                        MessageBox.Show("La commande \"SyncGetEPCs\" a expiré.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
                else
                {
                    MessageBox.Show("L'envoi de la commande \"SyncGetEPCs\" a échoué. Erreur :" + readerErrorCode, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        // Définit les drapeaux de résultat étendus du lecteur RFID
        private static bool CallSetExtendedResultFlag(tExtendedResultFlagMask extendedResultFlagMask)
        {
            var result = false;
            ResultHandlerEvent.Reset();

            var readerErrorCode = Reader.SetExtendedResultFlag(extendedResultFlagMask);

            if (readerErrorCode == tReaderErrorCode.REC_NoError)
            {
                if (ResultHandlerEvent.WaitOne(TimeSpan.FromSeconds(10)))
                {
                    if (_readerResultFlag == tResultFlag.RF_NoError)
                    {
                        result = true;
                    }
                    else
                    {
                        MessageBox.Show("La commande \"SetExtendedResultFlag\" renvoie l'erreur :" + _readerResultFlag, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
                else
                {
                    MessageBox.Show("La commande \"SetExtendedResultFlag\" a expiré.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            else
            {
                MessageBox.Show("L'envoi de la commande \"SetExtendedResultFlag\" a échoué. Erreur :" + readerErrorCode, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            return result;
        }

        // Gestionnaire de résultat pour les drapeaux étendus
        private static void ResultHandlerSetExtendedResultFlag(object sender, tResultFlag resultFlag)
        {
            if (Reader == sender)
            {
                _readerResultFlag = resultFlag;
                ResultHandlerEvent.Set();
            }
        }

        // Gestionnaire de résultat pour la lecture des EPCs
        public void ResultHandlerSyncGetEPCs(object sender, tResultFlag resultFlag, tExtendedResultFlagMask extendedResultFlagMask, tEPCListEntry[] epcList)
        {
            if (Reader == sender)
            {
                EPCList.Clear();
                _readerResultFlag = resultFlag;

                // Ajout de chaque tag EPC lu à la liste si reçu sur l'antenne 1
                foreach (var resultListEntry in epcList)
                {
                    if (resultListEntry.ubPort == 1)
                    {
                        EPCList.Add(resultListEntry.pEPC.ToString());
                    }
                }
                ResultHandlerEvent.Set();
            }
        }

        image Recup = new image();//objet me permettant d'accéder au méthode d'obtention de l'id image ou du nom de l'image

        private void scan_Click(object sender, RoutedEventArgs e)
        {
            var comConfigData = new tCommunicationConfigData();

            // Configuration de la communication Ethernet avec le lecteur RFID
            comConfigData.enCommunicationType = tCommunicationType.CT_Ethernet;
            comConfigData.stEthernet.bIsIPAddress = false;
            comConfigData.stEthernet.enIPAddressType = tIPAddressType.IPAT_IPv4;
            comConfigData.stEthernet.sNetworkName = "192.168.1.117";
            comConfigData.stEthernet.udwKeepAliveTime = 1000;
            comConfigData.stEthernet.sSSHAuth = null;
            comConfigData.stEthernet.sSSHUser = null;

            // Connexion au lecteur RFID
            if (Reader.ConnectReader(comConfigData) == tReaderErrorCode.REC_NoError)
            {
                CallSyncGetEPCs();
                if (EPCList.Count > 0)
                {
                    TextBoxTag.Text = EPCList[0];
                    string tag = EPCList[0];
                    string[] lignes = File.ReadAllLines("@sql.txt");

                    string connectionString = lignes[0];
                    string query = lignes[2]; // Requête SELECT pour récupérer les infos du matériel
                    string recup = lignes[5];//requête pour réupérer le nom de l'image
                    try
                    {
                        using (MySqlConnection connection = new MySqlConnection(connectionString))
                        {
                            connection.Open();
                            using (MySqlCommand command = new MySqlCommand(query, connection))
                            {
                                command.Parameters.AddWithValue("@tag", tag);

                                using (MySqlDataReader reader = command.ExecuteReader())
                                {
                                    if (reader.Read())
                                    {
                                        // Affichage des infos dans les champs de l'interface

                                        TextBoxNom.Text = reader.GetString("NOM_MATERIEL");
                                        TextBoxDescription.Text = reader.GetString("DESCRIPTION_MATERIEL");
                                        TextBoxEtat.Text = reader.GetString("ETAT_MATERIEL");
                                        int image = reader.GetInt32("IMAGE");
                                        Recup.SetID(image);
                                    }
                                    else
                                    {
                                        MessageBox.Show("Aucun enregistrement trouvé pour ce tag.");
                                    }
                                }
                                using (MySqlCommand selection = new MySqlCommand(recup, connection))// on récup l'id de l'image
                                {
                                    selection.Parameters.AddWithValue("@id", Recup.GetID());
                                    using (MySqlDataReader reader = selection.ExecuteReader())
                                    {
                                        if (reader.Read())
                                        {
                                            // Affichage des infos dans les champs de l'interface

                                            string nom_image = reader.GetString("NOM_IMAGE");
                                            Recup.SetPhoto(nom_image);
                                            TextBoxLien.Text = Recup.GetPhoto();//on met le nom récupérer dans le texte via la méthode
                                        }
                                    }
                                }
                            }
                        }
                    }
                    catch (MySqlException ex)
                    {
                        MessageBox.Show("Erreur lors de la récupération : " + ex.Message);
                    }
                }
            }
            }
            

        private void retour_Click(object sender, RoutedEventArgs e)
        {
            // Fermer la fenêtre
            Close();
        }

        private void enregistrer_Click(object sender, RoutedEventArgs e)
        {
            /*string nom = TextBoxNom.Text;
            string description = TextBoxDescription.Text;
            string etat = TextBoxEtat.Text;*/
            string[] lignes = File.ReadAllLines("@sql.txt");
            string connectionString = lignes[0];
            string query = lignes[8];//la requête où on met le possibilité prêt à 0 et la tracabilité à 0
            string decrement = lignes[16];//cet requête décrémente les quantité dispo et totale dans quantité
            try
            {
                using (MySqlConnection connection = new MySqlConnection(connectionString))
                {
                    connection.Open();
                    int i = 0;
                    int rowsAffected = 0;
                    int update = 0;

                    while (EPCList.Count > i)
                    {
                        using (MySqlCommand command = new MySqlCommand(query, connection))
                        {
                            command.Parameters.AddWithValue("@tag", EPCList[i]);

                            rowsAffected += command.ExecuteNonQuery();
                            i++;
                        }
                        using (MySqlCommand MiseAJour = new MySqlCommand(decrement, connection))//on essaye dedérémenter quantité_dispo
                        {

                            MiseAJour.Parameters.AddWithValue("@id", Recup.GetID());
                            update += MiseAJour.ExecuteNonQuery();

                        }

                        if (rowsAffected > 0 && update > 0)
                        {
                            MessageBox.Show("Les données ont été supprimé avec succès " + rowsAffected + " fois !");
                            //on nettoie les zones de textes
                            TextBoxNom.Text = "";
                            TextBoxDescription.Text = "";
                            TextBoxEtat.Text = "";
                            TextBoxTag.Text = "";
                        }
                        else
                        {
                            MessageBox.Show("Aucune donnée n'a été supprimée.");
                        }
                    }
                }
            }
            catch (MySqlException ex)
            {
                MessageBox.Show("Erreur lors de la suppression de donnée : " + ex.Message);
            }
        }
    }
}
