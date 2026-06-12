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
    public partial class Modifier : Window
    {
        // Objet pour communiquer avec le lecteur RFID
        public static readonly CRRU4 Reader = new CRRU4();

        // Synchronisation des événements de résultat du lecteur
        public static readonly AutoResetEvent ResultHandlerEvent = new AutoResetEvent(false);

        // Variable pour stocker le code de résultat du lecteur
        public static tResultFlag _readerResultFlag;

        // Liste des EPC (identifiants RFID) détectés
        public static List<string> EPCList = new List<string>();

        
        public Modifier()
        {
            InitializeComponent();
            Reader.SetResultHandlerSyncGetEPCs(ResultHandlerSyncGetEPCs);
            Reader.SetResultHandlerSetExtendedResultFlag(ResultHandlerSetExtendedResultFlag);

        }
        private static void ResultHandlerSetExtendedResultFlag(object sender, tResultFlag resultFlag)
        {
            if (Reader == sender)
            {
                // Stockons le drapeau de résultat dans une variable globale pour y accéder de partout.
                _readerResultFlag = resultFlag;

                // Déclenchons l'événement pour que le processus appelant sache que la commande a été traitée
                // par le lecteur et que le résultat est prêt à être traité.
                ResultHandlerEvent.Set();
            }
        }
        public void ResultHandlerSyncGetEPCs(object sender, tResultFlag resultFlag,
                                           tExtendedResultFlagMask extendedResultFlagMask, tEPCListEntry[] epcList)
        {
            if (Reader == sender)
            {
                EPCList.Clear();
                // Stockons le drapeau de résultat dans une variable globale pour y accéder de partout.
                _readerResultFlag = resultFlag;

                // Afficher tous les EPCs disponibles dans le champ de l'antenne.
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
        private static bool CallSetExtendedResultFlag(tExtendedResultFlagMask extendedResultFlagMask)
        {
            var result = false;

            ResultHandlerEvent.Reset();
            var readerErrorCode = Reader.SetExtendedResultFlag(extendedResultFlagMask);
            if (readerErrorCode == tReaderErrorCode.REC_NoError)
            {
                // Aucune erreur ne s'est produite lors de l'envoi de la commande au lecteur.
                // Attendons que le gestionnaire de résultat soit appelé.
                if (ResultHandlerEvent.WaitOne(TimeSpan.FromSeconds(10)))
                {
                    // Le travail du lecteur est terminé et le gestionnaire de résultat a été appelé.
                    // Vérifions le drapeau de résultat pour s'assurer que tout est en ordre.
                    if (_readerResultFlag == tResultFlag.RF_NoError)
                    {
                        // La commande a été traitée avec succès par le lecteur.
                        result = true;
                    }
                    else
                    {
                        // La commande ne peut pas être traitée par le lecteur. Pour connaître la raison, vérifiez le drapeau de résultat.
                        MessageBox.Show("La commande \"SetExtendedResultFlag\" renvoie l'erreur :" + _readerResultFlag,
                                        "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
                else
                {
                    // Nous n'obtenons aucune réponse du lecteur dans un délai de 10 secondes.
                    MessageBox.Show("La commande \"SetExtendedResultFlag\" a expiré.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            else
            {
                // L'envoi de la commande au lecteur a échoué. Pour connaître la raison, vérifiez le code d'erreur.
                MessageBox.Show("L'envoi de la commande \"SetExtendedResultFlag\" a échoué. Erreur :" + readerErrorCode,
                                "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            return result;
        }
        private static void CallSyncGetEPCs()
        {
            // Définissons le masque de drapeau de résultat étendu sur "ERFM_A" et "ERFM_R".
            // Cela signifie que nous recevrons les valeurs de l'antenne et du RSSI.
            if (CallSetExtendedResultFlag(tExtendedResultFlagMask.ERFM_A | tExtendedResultFlagMask.ERFM_R))
            {
                // La commande a été traitée avec succès par le lecteur.

                // Démarrons la lecture synchronisée des EPCs.
                // Cela signifie que le lecteur liste tous les EPCs ensemble dans le champ de l'antenne après l'inventaire complété.
                ResultHandlerEvent.Reset();
                var readerErrorCode = Reader.SyncGetEPCs();
                if (readerErrorCode == tReaderErrorCode.REC_NoError)
                {
                    // Aucune erreur ne s'est produite lors de l'envoi de la commande au lecteur.
                    // Attendons que le gestionnaire de résultat soit appelé.
                    if (ResultHandlerEvent.WaitOne(TimeSpan.FromSeconds(10)))
                    {
                        // Le travail du lecteur est terminé et le gestionnaire de résultat a été appelé.
                        // Vérifions le drapeau de résultat pour s'assurer que tout est en ordre.
                        if (_readerResultFlag == tResultFlag.RF_NoError)
                        {
                            // La commande a été traitée avec succès par le lecteur.
                            // Nous afficherons le résultat dans le gestionnaire de résultat.
                        }
                        else
                        {
                            // La commande ne peut pas être traitée par le lecteur. Pour connaître la raison, vérifiez le drapeau de résultat.
                            MessageBox.Show("La commande \"SyncGetEPCs\" renvoie l'erreur :" + _readerResultFlag,
                                            "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                    else
                    {
                        // Nous n'obtenons aucune réponse du lecteur dans un délai de 10 secondes.
                        MessageBox.Show("La commande \"SyncGetEPCs\" a expiré.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
                else
                {
                    // L'envoi de la commande au lecteur a échoué. Pour connaître la raison, vérifiez le code d'erreur.
                    MessageBox.Show("L'envoi de la commande \"SyncGetEPCs\" a échoué. Erreur :" + readerErrorCode,
                                    "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }



        image Recup = new image();//objet me permettant d'accéder au méthode d'obtention de l'id image ou du nom de l'image
        private void scan_Click(object sender, RoutedEventArgs e)
        {
            // Préparer la configuration pour une connexion Ethernet au lecteur RFID
            var comConfigData = new tCommunicationConfigData();
            // Connexion via Ethernet
            comConfigData.enCommunicationType = tCommunicationType.CT_Ethernet; // définir le type de communication sur Ethernet
            comConfigData.stEthernet.bIsIPAddress = false; // false : nom du réseau ; true : adresse IP
            comConfigData.stEthernet.enIPAddressType = tIPAddressType.IPAT_IPv4; // IPv6 non supporté pour l'instant
            comConfigData.stEthernet.sNetworkName = "192.168.1.117"; // nom du réseau, bIsIPAddress doit être défini sur false
            comConfigData.stEthernet.udwKeepAliveTime = 1000; // temps de maintien (keep-alive)
            comConfigData.stEthernet.sSSHAuth = null; // null : ne pas utiliser la connexion SSH, != null : mot de passe ou chemin vers le fichier de clé
            comConfigData.stEthernet.sSSHUser = null; // null : le nom d'utilisateur pour la connexion SSH est "root",
                                                      // != null : nom d'utilisateur pour la connexion SSH

            // Connexion au lecteur et lecture du tag RFID
            if (Reader.ConnectReader(comConfigData) == tReaderErrorCode.REC_NoError)
            {
                CallSyncGetEPCs();
                if (EPCList.Count > 0)
                {
                    TextBoxTag.Text = EPCList[0];
                    string tag = TextBoxTag.Text;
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
                                        TextBoxTag.Text = "";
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


            

        private void enregistrer_Click(object sender, RoutedEventArgs e)
        {
            // Récupération des valeurs depuis les zones de texte
            string nom = TextBoxNom.Text;
            string description = TextBoxDescription.Text;
            string etat = TextBoxEtat.Text;
            string tag = TextBoxTag.Text;
            string[] lignes = File.ReadAllLines("@sql.txt");
            // Chaîne de connexion : adaptez les paramètres (serveur, utilisateur, mot de passe, base de données)
            string connectionString = lignes[0];
            //requête pour mettre à jour la Base de donnée
            string query = lignes[12];
            try
            {
                using (MySqlConnection connection = new MySqlConnection(connectionString))
                {
                    connection.Open();
                    using (MySqlCommand command = new MySqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@nom", nom);
                        command.Parameters.AddWithValue("@description", description);
                        command.Parameters.AddWithValue("@etat", etat);
                        command.Parameters.AddWithValue("@tag", tag);
                        int confirmation = command.ExecuteNonQuery();
                        if (confirmation > 0)
                        {
                            MessageBox.Show("Les données ont bien été modifiées !");
                        }
                        else
                        {
                            MessageBox.Show("Aucune donnée n'a été modifié !");
                        }
                    }

                }

            }
            catch (MySqlException ex)
            {
                MessageBox.Show("Erreur lors de la modification : " + ex.Message);
            }

        }

        private void retour_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
