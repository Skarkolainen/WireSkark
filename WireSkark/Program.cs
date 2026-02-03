using System.Net;
using System.Net.Sockets;
using System.Text;
using PacketDotNet;
using SharpPcap;
using SharpPcap.LibPcap;

// Open the pcapng file
var file = new CaptureFileReaderDevice(@"C:\Users\sskarkerud\dev\submarine_cms_pcapng\singleSystemtracks.pcapng");
file.Open();

// Create a normal UDP socket
using var udpClient = new UdpClient();
var endpoint = new IPEndPoint(IPAddress.Parse("10.84.45.118"), 2050);
int packetCount = 0;

file.OnPacketArrival += (s, e) =>
{
    packetCount++;
    var pkt = Packet.ParsePacket(e.GetPacket().LinkLayerType, e.GetPacket().Data);

    if (pkt is EthernetPacket eth)
    {
        var ip = eth.Extract<IPPacket>();
        var udp = ip?.Extract<UdpPacket>();

        if (udp?.PayloadData != null)
        {
            // Extract just the UDP payload and send it via normal socket

            File.WriteAllBytes(@"C:\TFS\NORCCIS\src\N2.Own3\N2.Own3.Tests\SubmarineCms\TestFiles\SystemTracks.bin", udp.PayloadData);

            udpClient.Send(udp.PayloadData, udp.PayloadData.Length, endpoint);
            Console.WriteLine($"Sent packet {packetCount}: {udp.PayloadData.Length} bytes to {endpoint}");
        }
    }
};

file.Capture();
file.Close();

Console.WriteLine($"Total packets sent: {packetCount}");
Console.WriteLine("Done. Press any key to exit...");
Thread.Sleep(1000);
//Console.ReadKey();

//using System.Net;
//using PacketDotNet;
//using SharpPcap;
//using SharpPcap.LibPcap;

//// Open the pcapng file
//var file = new CaptureFileReaderDevice(@"C:\Users\sskarkerud\dev\submarine_cms_pcapng\singleSystemtracks.pcapng");
//file.Open();

//// Get a network device to send the packet
//var devices = CaptureDeviceList.Instance;
//if (devices.Count == 0)
//{
//    Console.WriteLine("No capture devices found!");
//    return;
//}

//// List available devices to choose the right one
//Console.WriteLine("Available devices:");
//for (int i = 0; i < devices.Count; i++)
//{
//    Console.WriteLine($"{i}: {devices[i].Description}");
//}

//// Use the first available device (or choose a specific one)
//var device = devices[4];
//Console.WriteLine($"Using device: {device.Description}");
//device.Open();

//int packetCount = 0;

//file.OnPacketArrival += (s, e) =>
//{
//    packetCount++;
//    Console.WriteLine($"Processing packet {packetCount}...");

//    var pkt = Packet.ParsePacket(e.GetPacket().LinkLayerType, e.GetPacket().Data);
//    if (pkt is EthernetPacket eth)
//    {
//        var ip = eth.Extract<IPPacket>();
//        if (ip != null)
//        {
//            Console.WriteLine($"Original: {ip.SourceAddress} -> {ip.DestinationAddress}");

//            ip.DestinationAddress = IPAddress.Parse("239.255.1.100");  // YOUR multicast

//            var udp = ip.Extract<UdpPacket>();
//            if (udp != null)
//            {
//                Console.WriteLine($"Original port: {udp.DestinationPort}");
//                udp.DestinationPort = 7000;  // YOUR port

//                // Update checksums after modification
//                udp.UpdateCalculatedValues();
//                ip.UpdateCalculatedValues();

//                Console.WriteLine($"Modified: {ip.SourceAddress} -> {ip.DestinationAddress}:{udp.DestinationPort}");
//                Console.WriteLine($"Payload size: {udp.PayloadData?.Length ?? 0} bytes");
//            }

//            try
//            {
//                device.SendPacket(eth.Bytes);  // Send modified packet
//                Console.WriteLine($"✓ Packet sent successfully");
//            }
//            catch (Exception ex)
//            {
//                Console.WriteLine($"✗ Error sending packet: {ex.Message}");
//            }
//        }
//    }
//    else
//    {
//        Console.WriteLine($"Packet is not Ethernet: {pkt?.GetType().Name}");
//    }
//};

//// Start capturing from the file
//Console.WriteLine("Starting capture...");
//file.Capture();

//Console.WriteLine($"Total packets processed: {packetCount}");

//// Cleanup
//file.Close();
//device.Close();

//Console.WriteLine("Done. Press any key to exit...");
//Console.ReadKey();
