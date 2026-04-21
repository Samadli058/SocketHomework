using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace Network1
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            Console.Title = "Server";

            var ipAddress = IPAddress.Parse("127.0.0.1");
            var port = 27001;

            Dictionary<string, string> clients = new Dictionary<string, string>();

            Directory.CreateDirectory("Images");
            Directory.CreateDirectory("Audios");

            using (var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp))
            {
                var ep = new IPEndPoint(ipAddress, port);
                socket.Bind(ep);
                socket.Listen(10);

                Console.WriteLine($"Listen over : {socket.LocalEndPoint}");

                while (true)
                {
                    _ = Task.Run(async () =>
                    {
                        Socket? client = null;

                        try
                        {
                            client = await socket.AcceptAsync();

                            var name = await ReceiveStringAsync(client);

                            Console.WriteLine($"Client {name} Connected");

                            var key = client.RemoteEndPoint?.ToString() ?? Guid.NewGuid().ToString();
                            lock (clients)
                            {
                                clients[key] = name;
                            }

                            do
                            {
                                var type = await ReceiveStringAsync(client);

                                if (string.IsNullOrWhiteSpace(type))
                                {
                                    break;
                                }

                                if (type == "text")
                                {
                                    var message = await ReceiveStringAsync(client);

                                    Console.WriteLine($"CLIENT : {name} MSG : {message}");

                                    if (message.ToLower() == "exit")
                                    {
                                        Console.WriteLine($"Client {name} disconnected");
                                        break;
                                    }
                                }
                                else if (type == "image")
                                {
                                    var fileName = await ReceiveStringAsync(client);
                                    var fileBytes = await ReceiveBytesAsync(client);

                                    var safeFileName = CreateSafeFileName(fileName);
                                    var filePath = Path.Combine("Images", safeFileName);

                                    await File.WriteAllBytesAsync(filePath, fileBytes);

                                    Console.WriteLine($"CLIENT : {name} IMAGE SENT : {safeFileName}");
                                }
                                else if (type == "audio")
                                {
                                    var fileName = await ReceiveStringAsync(client);
                                    var fileBytes = await ReceiveBytesAsync(client);

                                    var safeFileName = CreateSafeFileName(fileName);
                                    var filePath = Path.Combine("Audios", safeFileName);

                                    await File.WriteAllBytesAsync(filePath, fileBytes);

                                    Console.WriteLine($"CLIENT : {name} AUDIO SENT : {safeFileName}");
                                }
                                else if (type == "exit")
                                {
                                    Console.WriteLine($"Client {name} disconnected");
                                    break;
                                }
                                else
                                {
                                    Console.WriteLine($"Unknown type : {type}");
                                    break;
                                }

                            } while (true);

                            lock (clients)
                            {
                                if (clients.ContainsKey(key))
                                {
                                    clients.Remove(key);
                                }
                            }

                            if (client.Connected)
                            {
                                client.Shutdown(SocketShutdown.Both);
                            }

                            client.Dispose();
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"Server error : {ex.Message}");

                            try
                            {
                                if (client != null && client.Connected)
                                {
                                    client.Shutdown(SocketShutdown.Both);
                                    client.Dispose();
                                }
                            }
                            catch
                            {
                            }
                        }
                    });
                }
            }
        }

        static async Task SendIntAsync(Socket socket, int value)
        {
            var bytes = BitConverter.GetBytes(value);
            await SendFullData(socket, bytes);
        }

        static async Task<int> ReceiveIntAsync(Socket socket)
        {
            var bytes = new byte[4];
            await ReceiveFullData(socket, bytes, 4);
            return BitConverter.ToInt32(bytes, 0);
        }

        static async Task SendStringAsync(Socket socket, string text)
        {
            text ??= string.Empty;
            var bytes = Encoding.UTF8.GetBytes(text);
            await SendIntAsync(socket, bytes.Length);
            await SendFullData(socket, bytes);
        }

        static async Task<string> ReceiveStringAsync(Socket socket)
        {
            var length = await ReceiveIntAsync(socket);

            if (length < 0)
            {
                throw new Exception("Invalid text length");
            }

            if (length == 0)
            {
                return string.Empty;
            }

            var bytes = new byte[length];
            await ReceiveFullData(socket, bytes, length);
            return Encoding.UTF8.GetString(bytes);
        }

        static async Task SendBytesAsync(Socket socket, byte[] data)
        {
            data ??= Array.Empty<byte>();
            await SendIntAsync(socket, data.Length);
            await SendFullData(socket, data);
        }

        static async Task<byte[]> ReceiveBytesAsync(Socket socket)
        {
            var length = await ReceiveIntAsync(socket);

            if (length < 0)
            {
                throw new Exception("Invalid file length");
            }

            if (length == 0)
            {
                return Array.Empty<byte>();
            }

            var bytes = new byte[length];
            await ReceiveFullData(socket, bytes, length);
            return bytes;
        }A

        static async Task SendFullData(Socket socket, byte[] data)
        {
            var totalSent = 0;

            while (totalSent < data.Length)
            {
                var result = await socket.SendAsync(
                    new ArraySegment<byte>(data, totalSent, data.Length - totalSent),
                    SocketFlags.None);

                if (result == 0)
                {
                    throw new Exception("Connection closed while sending");
                }

                totalSent += result;
            }
        }

        static async Task ReceiveFullData(Socket socket, byte[] buffer, int size)
        {
            var received = 0;

            while (received < size)
            {
                var result = await socket.ReceiveAsync(
                    new ArraySegment<byte>(buffer, received, size - received),
                    SocketFlags.None);

                if (result == 0)
                {
                    throw new Exception("Client disconnected");
                }

                received += result;
            }
        }

        static string CreateSafeFileName(string fileName)
        {
            var onlyName = Path.GetFileName(fileName);

            if (string.IsNullOrWhiteSpace(onlyName))
            {
                onlyName = "file.bin";
            }

            foreach (var c in Path.GetInvalidFileNameChars())
            {
                onlyName = onlyName.Replace(c, '_');
            }

            var newName = $"{DateTime.Now:yyyyMMdd_HHmmss}_{onlyName}";
            return newName;
        }
    }
}
