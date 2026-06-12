using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RFID_WPF
{
    internal class image
    {
        private static string photo;
        private static int id;
        public void SetPhoto(string valeur)//on met à jour la valeur de l'image
        {
            photo = valeur;
        }
        public string GetPhoto()//on la retourne
        {
            return photo;
        }
        public void SetID(int valeur)//idem pour l'id
        {
            id = valeur;
        }
        public int GetID()
        {
            return id;
        }
    }
}
