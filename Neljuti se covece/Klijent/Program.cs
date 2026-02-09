using System;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Klijent
{
    public class Program
    {
        static void SendLine(Socket s, string text)
        {
            if (text == null) 
            {
                text = ""; 
            }
            s.Send(Encoding.UTF8.GetBytes(text + "\n"));
        }

        static void Main(string[] args)
        {
            string msg=null;
            Console.Write("Unesite ime: ");
            string ime = Console.ReadLine() ?? string.Empty;

            Socket udp = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            IPEndPoint serverUdp = new IPEndPoint(IPAddress.Parse("127.0.0.1"), 27015);

            udp.SendTo(Encoding.UTF8.GetBytes(ime), serverUdp);// Saljemo ime serveru putem UDP-a

            byte[] recvBuf = new byte[1024];
            EndPoint from = new IPEndPoint(IPAddress.Any, 0); // primamo poruku sa bilo koje adrese i porta
            int n = udp.ReceiveFrom(recvBuf, ref from);

            string tcpPortStr = Encoding.UTF8.GetString(recvBuf, 0, n).Trim();
            udp.Close(); // zatvaramo UDP soket jer nam vise nije potreban

            if (string.IsNullOrEmpty(tcpPortStr))
            {
                return;
            }

            int tcpPort = int.Parse(tcpPortStr);
            Console.WriteLine("Primljen TCP port: " + tcpPort); // ispisujemo TCP port koji je server poslao

            Socket tcp = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp); 
            tcp.Connect(new IPEndPoint(IPAddress.Parse("127.0.0.1"), tcpPort)); // povezujemo se na server putem TCP-a koristeci port koji nam je server poslao
            Console.WriteLine("Povezan na TCP.");

            tcp.Send(Encoding.UTF8.GetBytes(ime)); // Saljemo ime serveru putem TCP-a

            byte[] buf = new byte[4096];

            while (true)
            {
                int bytes = tcp.Receive(buf);
                if (bytes == 0)
                {
                    Console.WriteLine("Server je zatvorio vezu.");
                    break;
                }

                msg = Encoding.UTF8.GetString(buf, 0, bytes);
                Console.Write(msg); 

                if (msg.IndexOf("Unesite broj figure", StringComparison.OrdinalIgnoreCase) >= 0) // Proveravamo sta je server trazio od nas da unesemo moglo je i samo == ali mora da se pazi da bude ceo tekst isti
                {
                    Console.Write(">> ");
                    string resp = Console.ReadLine() ?? "";
                    SendLine(tcp, resp);
                }
                else if (msg.IndexOf("Unesite akciju", StringComparison.OrdinalIgnoreCase) >= 0) // Proveravamo sta je server trazio od nas da unesemo moglo je i samo == ali mora da se pazi da bude ceo tekst isti
                {
                    Console.Write(">> ");
                    string resp = Console.ReadLine() ?? "";
                    SendLine(tcp, resp);
                }
            }

            if (msg.IndexOf("Kraj igre", StringComparison.OrdinalIgnoreCase) >= 0) 
            {
                Console.WriteLine("ENTER za ponovnu prijavu..."); // U koliko je kraj igre dajemo mogucnost ponovne prijave
                Console.ReadLine();
                tcp.Close(); // Zatvaramo TCP soket jer je igra zavrsena
                Main(args);
                return;
            }


        }
    }
}
