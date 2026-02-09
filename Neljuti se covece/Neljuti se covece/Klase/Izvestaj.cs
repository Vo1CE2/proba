using System;
using System.Collections.Generic;

namespace Neljuti_se_covece.Klase
{
    public class Izvestaj
    {
        public Igra igra { get; set; }

        public Izvestaj(Igra igra)
        {
            this.igra = igra;
        }

        public List<string> KreirajIzvestaj()
        {
            List<string> izvestaj = new List<string>();

            izvestaj.Add("----- IZVESTAJ O IGRI -----");

            foreach (var igrac in igra.pozicijeFigura)
            {
                izvestaj.Add($"Igrac: {igrac.ime}");

                for (int i = 0; i < igrac.trenutnaPozicijaFigura.Count; i++)
                {
                    var figura = igrac.trenutnaPozicijaFigura[i];
                    izvestaj.Add(
                        $"  Figura {i + 1}: Status={figura.status}, Pozicija={figura.pozicija}, Udaljenost={figura.udaljenostDoCilja}"
                    );
                }
            }

            izvestaj.Add("---------------------------\n");

            return izvestaj;
        }
    }
}
