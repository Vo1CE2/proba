using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Neljuti_se_covece.Klase;

namespace Server
{
    public class Program
    {

        public static void PosaljiPorukuKorisniku(Socket s, string text) // Funkcija za slanje poruke korisniku
        {
            if (s == null || string.IsNullOrEmpty(text)) 
            {
                return;
            }
            s.Send(Encoding.UTF8.GetBytes(text));
        }

        public static string PrimiPorukuKorisnika(Socket s) // Funkcija za primanje poruke od korisnika
        {
            byte[] buf = new byte[1024];
            int b = s.Receive(buf);
            if (b <= 0)
            {
                return string.Empty;
            }
            return Encoding.UTF8.GetString(buf, 0, b).Trim();
        }

        public static void PosaljiSvima(Dictionary<Socket, Korisnik> klijents, string msg) // Funkcija za slanje poruke svim korisnicima
        {
            foreach (var s in klijents.Keys)
            {
                PosaljiPorukuKorisniku(s, msg); 
            }
                
        }

        static void PosaljiIzvestaj(Socket s, List<string> lista)
        {
            string joined = string.Join("\n", lista);
            byte[] data = Encoding.UTF8.GetBytes(joined);
            s.Send(data);
        }

        static void IspisiIzvestajNaServer(List<string> lista)
        {
            string joined = string.Join("\n", lista);
            Console.WriteLine(joined);
        }
        public static void Main(string[] args)
        {
            // Inicijalizacija igre, izvestaja i random generatora
            Igra igra = new Igra();
            Izvestaj izvestaj = new Izvestaj(igra);
            Random random = new Random();

            // Postavljanje TCP i UDP soketa
            Socket listenSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            listenSocket.Bind(new IPEndPoint(IPAddress.Any, 51000));
            listenSocket.Listen(10);
            listenSocket.Blocking = false; // stavljamo in na neblokirajuci mod

            Socket udpSocket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            udpSocket.Bind(new IPEndPoint(IPAddress.Any, 27015));
            udpSocket.Blocking = false;// stavljamo in na neblokirajuci mod

            Console.WriteLine("Cekam UDP prijave...");

            Stopwatch sw = Stopwatch.StartNew();
            byte[] recvBuf = new byte[1024];

            while (sw.Elapsed.TotalSeconds < 15) // Korstimo stopwatch za pracenje vremena prijava korisnika
            {
                if (udpSocket.Poll(1_000_000, SelectMode.SelectRead)) // svaki sekund proveravamo da li je stigla nova UDP poruka
                {
                    EndPoint sender = new IPEndPoint(IPAddress.Any, 0); // kreiramo EndPoint za primanje adrese pošiljaoca, moze da se primi sa bilo koje adrese i porta
                    int bytes = udpSocket.ReceiveFrom(recvBuf, ref sender); // primamo poruku i adresu pošiljaoca

                    string ime = Encoding.UTF8.GetString(recvBuf, 0, bytes).Trim();
                    if (string.IsNullOrEmpty(ime)) // Proveramo da li je ime uneto 
                    { 
                        continue; 
                    }

                    if (!igra.pozicijeFigura.Any(x => x.ime == ime)) // Proveramo da li postoje 2 ista imena(nije dozvoljeno, dolazice do zabune ko je na potezu)
                    {
                        igra.pozicijeFigura.Add(new Korisnik(ime)); // Dodajemo novog korisnika u igru
                        Console.WriteLine($"UDP prijava: {ime}");
                    }

                    udpSocket.SendTo(Encoding.UTF8.GetBytes(51000.ToString()), sender); // saljemo nazad TCP port na koji se korisnici trebaju povezati
                }
            }

            udpSocket.Close(); // zatvaramo UDP soket jer je isteklo vreme prijava korisnika

            if (igra.pozicijeFigura.Count == 0) // Provravamo da li ima prijavljenih korisnika. Nema poente porekuti program u koliko nema igraca
            {
                Console.WriteLine("Nema igraca.");
                return;
            }

            Console.WriteLine("Prihvatam TCP konekcije...");

            Dictionary<Socket, Korisnik> klijents = new Dictionary<Socket, Korisnik>(); //pravimo recnik da bi smo mogli lako pristupiti korisniku preko soketa i obrnuto

            while (klijents.Count < igra.pozicijeFigura.Count)
            {
                List<Socket> citajIz = new List<Socket> { listenSocket }; // pravimo listu soketa koje zelimo da pratimo, u ovom slucaju samo listenSocket jer ocekujemo da se korisnici povezu preko TCP-a
                Socket.Select(citajIz, null, null, 1_000_000);// cekamo da se desi dogadjaj na listenSocket-u, odnosno da se neko pokusa povezati

                if (citajIz.Count == 0)
                { 
                    continue; 
                }

                Socket klijent = listenSocket.Accept();// prihvatamo konekciju od klijenta
                klijent.Blocking = true; // treba da komuniciramo sa klijentom, pa moramo da blokiramo da ne bi doslo do problema sa konkurentnoscu

                string ime = PrimiPorukuKorisnika(klijent);
                Korisnik k = igra.pozicijeFigura.FirstOrDefault(x => x.ime == ime); // trazimo korisnika sa tim imenom u igri, da bismo mogli da ga povezemo sa soketom


                klijents.Add(klijent, k); // dodajemo soket i korisnika u recnik
                PosaljiPorukuKorisniku(klijent, $"Povezan kao {k.ime}\n");

                Console.WriteLine($"TCP povezan: {k.ime}");
            }

            listenSocket.Close(); // prestajemo da slusamo nove konekcije

            while (igra.zavrsetakIgre == 0) // pocetak igre
            {
                List<Socket> soketiZaCitanje = new List<Socket>(klijents.Keys); // pravimo listu soketa koje zelimo da pratimo, u ovom slucaju sve sokete klijenata jer ocekujemo da nam oni salju svoje poteze
                Socket.Select(soketiZaCitanje, null, null, 1_000_000); //cekamo da se desi dogadjaj na nekom od soketa, odnosno da klijent posalje potez

                int turnIndex = igra.trenutniIgracNaPotezu - 1;
                if (turnIndex < 0) 
                {
                    turnIndex = 0; 
                }

                Socket turnSocket = klijents.Keys.ElementAt(turnIndex);
                Korisnik trenutni = klijents[turnSocket];

                foreach (Socket s in soketiZaCitanje)
                {
                    if (s != turnSocket)
                    {
                        PosaljiPorukuKorisniku(s, "Nije tvoj red.\n");
                    }
                        
                }
                List<string> izvestajLista = izvestaj.KreirajIzvestaj();

                foreach (var client in klijents.Keys)
                {
                    PosaljiIzvestaj(client, izvestajLista);
                }
                //PosaljiSvima(klijents, izvestaj.PrikaziIzvestaj());
                PosaljiSvima(klijents, $"Na potezu je {trenutni.ime}\n");
                IspisiIzvestajNaServer(izvestaj.KreirajIzvestaj());
                int dice = random.Next(1, 7);

                bool imaAktivnu = trenutni.trenutnaPozicijaFigura.Any(f => f.status == "aktivna");
                if (!imaAktivnu && dice != 6)
                {
                    PosaljiPorukuKorisniku(turnSocket, "Preskaces potez.\n");
                    igra.trenutniIgracNaPotezu = (igra.trenutniIgracNaPotezu % igra.pozicijeFigura.Count) + 1;
                    continue;
                }

                foreach (var pair in klijents) 
                {
                    if (pair.Key == turnSocket) // Ako je trenutni igrac, saljemo poruku da je on bacio kockicu
                    {
                        PosaljiPorukuKorisniku(pair.Key, $"Bacio si {dice}\n");
                    }
                    else //Ako nije trenutni igrac, saljemo poruku da je trenutni igrac bacio kockicu
                    {
                        PosaljiPorukuKorisniku(pair.Key, $"{trenutni.ime} je bacio {dice}\n");
                    }
                }

                Potez potez = new Potez
                {
                    igra = igra,
                    igrac = trenutni,
                    brojBaceneKockice = dice
                };

                potez.IzvrsiPotez(trenutni, turnSocket, igra.pozicijeFigura.Count); //Izvršavamo potez koji je poslao trenutni igrač

                if (dice != 6) // Ako je baceni broj 6 onda igrac dobija jos jedan potez
                {
                    igra.trenutniIgracNaPotezu = (igra.trenutniIgracNaPotezu % igra.pozicijeFigura.Count) + 1;
                }    
                    
            }

            PosaljiSvima(klijents, "Kraj igre!\n");

            foreach (Socket s in klijents.Keys) // zatvaramo sve sokete klijenata
            {
                s.Close();
            }
                
            // Pokrecemo novu igru i pozivamo main da bi se ponovilo sve 
            igra = new Igra();
            izvestaj = new Izvestaj(igra);
            Main(args);
        }
    }
}
