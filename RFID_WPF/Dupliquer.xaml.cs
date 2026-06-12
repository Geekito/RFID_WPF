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
    public partial class Dupliquer : Window
    {
        public static readonly CRRU4 Reader = new CRRU4();
        public static readonly AutoResetEvent ResultHandlerEvent = new AutoResetEvent(false);
        public static tResultFlag _readerResultFlag;
        public static List<string> EPCList = new List<string>();
        //liste stockant les tags scannés
        public static List<string> TagListe = new List<string>();
        public Dupliquer()
        {
            
            InitializeComponent();
            Reader.SetResultHandlerSyncGetEPCs(ResultHandlerSyncGetEPCs);
            Reader.SetResultHandlerSetExtendedResultFlag(ResultHandlerSetExtendedResultFlag);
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
            
        image Recup = new image();
        private bool TagExisteDeja(string tag)
        {
            string[] lignes = File.ReadAllLines("@sql.txt");
            // Chaîne de connexion : adaptez les paramètres à votre environnement
            string connectionString = lignes[0];
            string query = lignes[1];

            try
            {
                using (MySqlConnection connection = new MySqlConnection(connectionString))
                {
                    connection.Open();

                    using (MySqlCommand command = new MySqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@tag", tag);

                        // ExecuteScalar renvoie le premier résultat de la requête
                        int count = Convert.ToInt32(command.ExecuteScalar());
                        return count > 0;
                    }
                }
            }
            catch (MySqlException ex)
            {
                MessageBox.Show("Erreur lors de la vérification du tag : " + ex.Message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                // En cas d'erreur, on peut décider de considérer que le tag existe pour éviter une insertion non désirée
                return false;
            }
        }


        private void retour_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void scan_dupli_Click(object sender, RoutedEventArgs e)
        {
            // Ici le code spécifique pour connecter l'antenne RFID
            var comConfigData = new tCommunicationConfigData();

            // Configuration de la communication Ethernet avec le lecteur RFID
            comConfigData.enCommunicationType = tCommunicationType.CT_Ethernet;
            comConfigData.stEthernet.bIsIPAddress = false;
            comConfigData.stEthernet.enIPAddressType = tIPAddressType.IPAT_IPv4;
            comConfigData.stEthernet.sNetworkName = "192.168.1.117";
            comConfigData.stEthernet.udwKeepAliveTime = 1000;
            comConfigData.stEthernet.sSSHAuth = null;
            comConfigData.stEthernet.sSSHUser = null;
            if (Reader.ConnectReader(comConfigData) == tReaderErrorCode.REC_NoError)
            {
                CallSyncGetEPCs();
                if (EPCList.Count > 0)
                {
                    TextBoxTag.Text = EPCList[0];
                    // 1. Récupérer le tag depuis la TextBox (celui scanné et affiché dans TextBoxTag).
                    string tag = TextBoxTag.Text;

                    // 2. Préparer la chaîne de connexion MySQL (adaptez-la à votre environnement).
                    string[] lignes = File.ReadAllLines("@sql.txt");
                    string connectionString = lignes[0];

                    // 3. Requête SQL pour récupérer l’enregistrement correspondant au tag RFID.
                    string query = lignes[2];
                    string recup = lignes[5];//requête pour réupérer le nom de l'image

                    try
                    {

                        using (MySqlConnection connection = new MySqlConnection(connectionString))
                        {
                            connection.Open();

                            using (MySqlCommand command = new MySqlCommand(query, connection))
                            {
                                // 4. Associer le paramètre @tag à la valeur du tag scanné.
                                command.Parameters.AddWithValue("@tag", tag);

                                // 5. Exécuter la requête et parcourir les résultats.
                                using (MySqlDataReader reader = command.ExecuteReader())
                                {
                                    if (reader.Read())
                                    {
                                        // On a trouvé un enregistrement.
                                        string nom = reader.GetString("NOM_MATERIEL");
                                        string description = reader.GetString("DESCRIPTION_MATERIEL");
                                        string etat = reader.GetString("ETAT_MATERIEL");
                                        int image = reader.GetInt32("IMAGE");
                                        Recup.SetID(image);//on récupère l'id de l'image
                                                           //On  Affiche les valeurs dans les TextBox appropriées.
                                        TextBoxNom.Text = nom;
                                        TextBoxDescription.Text = description;
                                        TextBoxEtat.Text = etat;

                                    }
                                    else
                                    {
                                        // Aucun enregistrement trouvé pour ce tag.
                                        MessageBox.Show("Aucun enregistrement trouvé pour ce tag.",
                                                        "Information",
                                                        MessageBoxButton.OK,
                                                        MessageBoxImage.Information);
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
                        // Gérer l’erreur de connexion ou d’exécution de la requête
                        MessageBox.Show("Erreur lors de la récupération des données : " + ex.Message,
                                        "Erreur",
                                        MessageBoxButton.OK,
                                        MessageBoxImage.Error);
                    }
                }
            }
            
        }

        private void scan_new_Click(object sender, RoutedEventArgs e)
        {
            // Ici le code spécifique pour connecter l'antenne RFID
            // Construisons la configuration de communication.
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

            // Connexion au lecteur RFID
            if (Reader.ConnectReader(comConfigData) == tReaderErrorCode.REC_NoError)
            {
                CallSyncGetEPCs();
                int i = 0;
                int j;
                bool alrscan = false;
                if (EPCList.Count > 0)
                {
                    while (i < EPCList.Count)
                    {
                        string scannedTag = EPCList[i];
                        TagListe.Add(scannedTag);
                        // Vérifie si le tag est déjà enregistré
                        if (TagExisteDeja(scannedTag))
                        {
                            MessageBox.Show("Ce tag RFID existe déjà dans la base de données.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                            return;
                        }



                        /*Faire une boucle qui permet de comparer le tag scanné actuel aux tags déjà scanné
                         si il à déjà été scanné on affiche un message d'erreur*/
                        for (j = 0; j < TagListe.Count - 1; j++)
                        {
                            if (scannedTag == TagListe[j])//on compare le tag scanné à tout les tags présente dans la table sauf la dernière
                            {                           //car la dernière case contient le tag qu'on vient de scanner

                                alrscan = true;         //si le tag à déjà été scanné alors le booleen alrscan (already scan) est vrai
                            }
                        }
                        if (alrscan == false) ListBoxTag.Items.Add(scannedTag);//on ajoute le tag scanné à la liste que si le booleen est en false
                        else MessageBox.Show("Le tag " + scannedTag + " à déjà été scanné ! ");    //si il est en true, c'est que le tag à déjà été scanné donc le booleen en true
                        i++;
                    }

                }
                else
                {
                    MessageBox.Show("Aucun tag RFID détecté.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        

        private void enregistrer_Click(object sender, RoutedEventArgs e)
        {
            // Récupération des valeurs depuis les zones de texte
            string nom = TextBoxNom.Text;
            string description = TextBoxDescription.Text;
            string etat = TextBoxEtat.Text;
            string photo = TextBoxLien.Text;
            string[] lignes = File.ReadAllLines("@sql.txt");
            // Chaîne de connexion : adaptez les paramètres (serveur, utilisateur, mot de passe, base de données)
            string connectionString = lignes[0];


            // Requête SQL d'insertion avec paramètres pour éviter les injections SQL
            string query = lignes[6];
            string quantite = lignes[7];//cette ligne ajoute l'image dans la bdd quantite
            string maj = lignes[13];//requête qui met à jour la table quantité

            try
            {
                using (MySqlConnection connection = new MySqlConnection(connectionString))
                {
                    connection.Open();
                    int i = 0;
                    int rowsAffected = 0;
                    int entree = 0;
                    int update = 0;
                    bool done = false;//le booleen est utilisé pour vérifié si la requête de quantité se fait bien

                    while (EPCList.Count > i)
                    {
                        if (EPCList[i] != TextBoxTag.Text)
                        {
                            using (MySqlCommand command = new MySqlCommand(query, connection))
                            {
                                // Ajout des paramètres
                                command.Parameters.AddWithValue("@tag", EPCList[i]);
                                command.Parameters.AddWithValue("@nom", nom);
                                command.Parameters.AddWithValue("@description", description);
                                command.Parameters.AddWithValue("@etat", etat);
                                command.Parameters.AddWithValue("@id", Recup.GetID());
                                // Exécution de la commande
                                rowsAffected = rowsAffected + command.ExecuteNonQuery();

                            }
                            using (MySqlCommand MiseAJour = new MySqlCommand(maj, connection))//on essaye de mettre à jour la bdd
                            {
                                //MiseAJour.Parameters.AddWithValue("@tag", EPCList[i]);
                                MiseAJour.Parameters.AddWithValue("@id", Recup.GetID());
                                update += MiseAJour.ExecuteNonQuery();
                                if (update > 0)
                                {
                                    done = true;//on vérifie si la requête s'est bien faite
                                    i++;//il faut incrémenter sinon problème de duplicata
                                }

                            }
                            if (done == false)//si la mise à jour ne s'est pas faite alors c'est que l'objet n'existe pas, donc on va l'insérer
                            {
                                using (MySqlCommand insertion = new MySqlCommand(quantite, connection))
                                {
                                    //insertion.Parameters.AddWithValue("@tag", EPCList[i]);
                                    insertion.Parameters.AddWithValue("@id", Recup.GetID());
                                    entree += insertion.ExecuteNonQuery();
                                    i++;
                                }
                            }
                        }
                        
                    }
                    if (rowsAffected > 0)
                    {
                        MessageBox.Show("Les données ont été insérées avec succès " + rowsAffected + " fois !");
                    }
                    else
                    {
                        MessageBox.Show("Aucune donnée n'a été insérée.");
                    }
                }
            }
            catch (MySqlException ex)
            {
                MessageBox.Show("Erreur lors de l'insertion des données : " + ex.Message);
            }
        }
    }
}
