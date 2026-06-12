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
    public partial class Ajouter : Window
    {
        // Objet pour communiquer avec le lecteur RFID
        public static readonly CRRU4 Reader = new CRRU4();  // la classe est la bibliothèque de liaison pour les lecteur RFID

        // Synchronisation des événements de résultat du lecteur
        public static readonly AutoResetEvent ResultHandlerEvent = new AutoResetEvent(false);   //permet de bloquer le code le temps que le lecteur lit le tag (la lecture n'est pas instantanée et le code continue de s'exécuter

        // Variable pour stocker le code de résultat du lecteur
        public static tResultFlag _readerResultFlag;    //savoir si la lecture à réussi ou échouer

        // Liste des EPC (identifiants RFID) détectés
        public static List<string> EPCList = new List<string>();

        //liste stockant les tags scannés
        public static List<string> TagListe = new List<string>();


        private static int NbTag = 0;//une variable qui permettra d'afficher le nombre de tag dans la listbox

        
        public Ajouter()
        {
            
            InitializeComponent();

            // Définir les gestionnaires de résultats pour les lectures RFID
            Reader.SetResultHandlerSyncGetEPCs(ResultHandlerSyncGetEPCs);
            Reader.SetResultHandlerSetExtendedResultFlag(ResultHandlerSetExtendedResultFlag);
        }

        public static void Increment()//permet d'incrémenter le nombre de tag afficher
        { 
            NbTag++;
        }
        public static void Reset()//rénitialise le nombre quand la fenêtre est fermé ou si il y'a entrée dans la bdd
        {
            NbTag = 0;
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

        image Recup = new image();
        // Bouton "Retour" pour fermer la fenêtre
        private void retour_Click(object sender, RoutedEventArgs e)
        {
            Close();
            TagListe.Clear();//quand l'utilisateur quitte la page, on nettoie la liste pour avoir une neuve
            Reset();
        }

        // Vérifie si un tag existe déjà dans la base de données
        private bool TagExisteDeja(string tag)
        {
            string[] lignes = File.ReadAllLines("@sql.txt");
            string connectionString = lignes[0];//connexion à la bdd
            string query = lignes[1];

            try
            {
                using (MySqlConnection connection = new MySqlConnection(connectionString))
                {
                    connection.Open();

                    using (MySqlCommand command = new MySqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@tag", tag);
                        int count = Convert.ToInt32(command.ExecuteScalar());
                        return count > 0;
                    }
                }
            }
            catch (MySqlException ex)
            {
                MessageBox.Show("Erreur lors de la vérification du tag : " + ex.Message, "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        // Bouton "Scan" pour lire les tags RFID
        private void scan_click(object sender, RoutedEventArgs e)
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
                int i = 0;
                int j;
                bool alrscan = false;
                if (EPCList.Count > 0)
                {
                    while (i < EPCList.Count)
                    {
                        string scannedTag = EPCList[i];

                        // Vérifie si le tag est déjà enregistré
                        if (TagExisteDeja(scannedTag))
                        {
                            MessageBox.Show("Ce tag RFID existe déjà dans la base de données.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                            return;
                        }
                        else TagListe.Add(scannedTag);// on ajoute dans une liste


                        /*Faire une boucle qui permet de comparer le tag scanné actuel aux tags déjà scanné
                         si il à déjà été scanné on affiche un message d'erreur*/
                        for (j = 0; j < TagListe.Count - 1; j++)
                        {
                            if (scannedTag == TagListe[j])//on compare le tag scanné à tout les tags présente dans la liste sauf la dernière
                            {                             //car la dernière case contient le tag qu'on vient de scanner

                                alrscan = true;         //si le tag à déjà été scanné alors le booleen alrscan (already scan) est vrai
                            }
                        }
                        if (alrscan == false)
                        {
                            ListBoxTag.Items.Add(scannedTag);//on ajoute le tag scanné à la liste que si le booleen est en false
                            Increment();
                        }
                        else MessageBox.Show("Le tag " + scannedTag + " à déjà été scanné ! ");    //si il est en true, c'est que le tag à déjà été scanné donc le booleen en true
                        i++;
                    }
                    TextBoxNbTag.Text = Convert.ToString(NbTag);
                }
                else
                {
                    MessageBox.Show("Aucun tag RFID détecté.", "Erreur", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
        private void BoutonPhoto_click(object sender, RoutedEventArgs e)
        {
            Joindre fen = new Joindre();
            if (fen.ShowDialog() == true)//on vérifie si la personne à bien ajouter une image
            {
                string Image_Choisit = fen.ListBoxImage.SelectedItem.ToString();// on récupère l'image sélectionner directement via la fenêtre
                TextBoxLien.Text = Image_Choisit;
            }
        }

        // Bouton "Enregistrer" pour insérer les tags lus dans la base de données
        private void enregistrer_click(object sender, RoutedEventArgs e)
        {
            if (TextBoxLien.Text == "")
            {
                MessageBox.Show("Vous n'avez pas joint de photo !!!");
            }
            else
            {
                string nom = TextBoxNom.Text;
                string description = TextBoxDescription.Text;
                string etat = TextBoxEtat.Text;
                string photo = TextBoxLien.Text;
                string[] lignes = File.ReadAllLines("@sql.txt");
                string connectionString = lignes[0];
                string query = lignes[6];//on insère dans inventaire
                string quantite = lignes[7];//cette ligne ajoute l'image dans la bdd quantite
                string maj = lignes[13];//requête qui met à jour la table quantité
                string select_id = lignes[4];//la requête qui permet de sélectionner l'id de l'image
                string tracabilite = lignes[9];//cette requête remet possiblitite pret et tracabilite à 1

                try
                { 


                    using (MySqlConnection connection = new MySqlConnection(connectionString))
                    {
                        connection.Open();
                        int i = 0;
                        int rowsAffected = 0;
                        int entree = 0;
                        int update = 0;
                        int back = 0;
                        bool done = false;//le booleen est utilisé pour vérifié si la requête de quantité se fait bien
                        bool retour = false; //ce booléen me permet de voir si un objet scanner était déjà présent

                        using (MySqlCommand selection = new MySqlCommand(select_id, connection))// on récup l'id de l'image
                        {
                            selection.Parameters.AddWithValue("@image", photo);
                            using (MySqlDataReader reader = selection.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    // on récupère l'id de l'image et on met à jour la valeur private de la classe

                                    int id_image = reader.GetInt32("ID_IMAGE");
                                    Recup.SetID(id_image);
                                }
                            }
                            while (EPCList.Count > i)
                            {
                                /*Comme l'option supprimer de l'application n'enlève pas l'objet de la bdd mais met la tracabilité
                                 à 0, la prochaine section me permettra d'essayer de mettre la tracabilité à 1
                                Car si jamais ils réparent un objet et veulent le remettre à disposition, comme il est déjà dans la base de donnée
                                il faut faire ça*/
                                using (MySqlCommand isback = new MySqlCommand(tracabilite, connection))
                                {
                                    isback.Parameters.AddWithValue("@nom", nom);
                                    isback.Parameters.AddWithValue("@description", description);
                                    isback.Parameters.AddWithValue("@etat", etat);
                                    isback.Parameters.AddWithValue("@tag", EPCList[i]);
                                    isback.Parameters.AddWithValue("@id", Recup.GetID());
                                    back = isback.ExecuteNonQuery();
                                    if (back > 0) retour = true;//si la requête s'est bien faite alors l'objet est bien de retour

                                }

                                if (retour == false)// si la requête retour ne s'est pas faite, ça signifie que l'objet n'était pas dans la base de donnée, donc on l'insère
                                {
                                    using (MySqlCommand command = new MySqlCommand(query, connection))//on insère dans la base de donnée
                                    {
                                        command.Parameters.AddWithValue("@nom", nom);
                                        command.Parameters.AddWithValue("@description", description);
                                        command.Parameters.AddWithValue("@etat", etat);
                                        command.Parameters.AddWithValue("@tag", EPCList[i]);
                                        command.Parameters.AddWithValue("@id", Recup.GetID());
                                        rowsAffected += command.ExecuteNonQuery();
                                    }
                                }
                                using (MySqlCommand MiseAJour = new MySqlCommand(maj, connection))//on essaye de mettre à jour la bdd
                                {
                                    MiseAJour.Parameters.AddWithValue("@id", Recup.GetID());
                                    update += MiseAJour.ExecuteNonQuery();
                                    if (update > 0)
                                    {
                                        done = true;//on vérifie si la requête s'est bien faite
                                        i++;//il faut incrémenter sinon problème de duplicata
                                    }

                                }
                                if (done == false)//si la mise à jour ne s'est pas faite alors l'objet n'existe pas, donc on va l'insérer
                                {
                                    using (MySqlCommand insertion = new MySqlCommand(quantite, connection))
                                    {
                                        insertion.Parameters.AddWithValue("@id", Recup.GetID());
                                        entree += insertion.ExecuteNonQuery();
                                        i++;
                                    }
                                }
                            }


                            if (back > 0 || rowsAffected > 0 && update > 0 || entree > 0)
                            {
                                int insertion = rowsAffected + back; //on fait la somme d'insertion dans la bdd et de réinsertion 
                                MessageBox.Show("Les données ont été insérées avec succès " + insertion + " fois !");
                                //on nettoie les zones de textes
                                TextBoxNom.Text = "";
                                TextBoxDescription.Text = "";
                                TextBoxEtat.Text = "";
                                TextBoxNbTag.Text = "";
                                TextBoxLien.Text = "";
                                ListBoxTag.Items.Clear();
                                Reset(); //on clear pour pas falsifier le nombre de tag scanné
                            }
                            else
                            {
                                MessageBox.Show("Aucune donnée n'a été insérée.");
                            }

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
}
