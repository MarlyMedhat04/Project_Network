using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Server
{
    internal class Program
    {
        private const int Port = 6000;
        static void Main(string[] args)
        {
            TcpListener listener = new TcpListener(IPAddress.Any, Port);
            listener.Start();
            Console.WriteLine($"Server started on port {Port}. Waiting for clients...");

            try
            {
                while (true)
                {
                    TcpClient client = listener.AcceptTcpClient();
                    Console.WriteLine($"Client connected: {((IPEndPoint)client.Client.RemoteEndPoint).Address}");
                    Thread clientThread = new Thread(HandleClient);
                    clientThread.Start(client);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Server error: {ex.Message}");
            }
            finally
            {
                listener.Stop();
            }
        }
        static void HandleClient(object obj)
        {
            TcpClient client = (TcpClient)obj;
            using (client)
            using (NetworkStream stream = client.GetStream())
            {
                try
                {
                    byte[] sizeBuffer = ReadExactly(stream, 8);
                    long originalFileSize = BitConverter.ToInt64(sizeBuffer, 0);
                    Console.WriteLine($"Receiving file of size: {originalFileSize} bytes...");

                    using (MemoryStream originalData = new MemoryStream())
                    {
                        byte[] buffer = new byte[8192];
                        long remaining = originalFileSize;
                        while (remaining > 0)
                        {
                            int toRead = (int)Math.Min(buffer.Length, remaining);
                            int read = stream.Read(buffer, 0, toRead);
                            if (read == 0) break;
                            originalData.Write(buffer, 0, read);
                            remaining -= read;
                        }
                        using (MemoryStream compressedData = new MemoryStream())
                        {
                            using (GZipStream gzip = new GZipStream(compressedData, CompressionMode.Compress, true))
                            {
                                originalData.Position = 0;
                                originalData.CopyTo(gzip);
                            }

                            byte[] compressedBytes = compressedData.ToArray();
                            long compressedSize = compressedBytes.Length;

                            Console.WriteLine($"File compressed. New size: {compressedSize} bytes. Sending back...");
                            byte[] compressedSizeBuffer = BitConverter.GetBytes(compressedSize);
                            stream.Write(compressedSizeBuffer, 0, 8);

                            stream.Write(compressedBytes, 0, compressedBytes.Length);
                        }
                    }
                    Console.WriteLine("Client request completed successfully.");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Client handling error: {ex.Message}");
                }
            }
        }
        static byte[] ReadExactly(NetworkStream stream, int count)
        {
            byte[] buffer = new byte[count];
            int offset = 0;
            while (offset < count)
            {
                int read = stream.Read(buffer, offset, count - offset);
                if (read == 0) throw new EndOfStreamException();
                offset += read;
            }
            return buffer;
        }
    }
}
