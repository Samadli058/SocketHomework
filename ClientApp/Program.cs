using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace ClientApp
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            Console.Title = "Client App";

            var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);

            var ipAddress = IPAddress.Parse("127.0.0.1");
            var port = 27001;
            var ep = new IPEndPoint(ipAddress, port);

            Console.Write("Enter name : ");
            string? name = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(name))
            {
                Console.WriteLine("Name can not be empty");
                return;
            }

            try
            {
                await socket.ConnectAsync(ep);

                if (socket.Connected)
                {
                    Console.WriteLine("Connected successfully");

                    await SendStringAsync(socket, name);

                    while (true)
                    {
                        Console.WriteLine();
                        Console.WriteLine("1 - Text");
                        Console.WriteLine("2 - Image");
                        Console.WriteLine("3 - Audio");
                        Console.WriteLine("0 - Exit");
                        Console.Write("Choose : ");

                        var choice = Console.ReadLine();

                        if (choice == "1")
                        {
                            Console.Write("Enter message : ");
                            var message = Console.ReadLine() ?? string.Empty;

                            await SendStringAsync(socket, "text");
                            await SendStringAsync(socket, message);

                            Console.WriteLine("Text sent");

                            if (message.ToLower() == "exit")
                            {
                                break;
                            }
                        }
                        else if (choice == "2")
                        {
                            Console.Write("Enter image path : ");
                            var imagePath = Console.ReadLine() ?? string.Empty;

                            if (!File.Exists(imagePath))
                            {
                                Console.WriteLine("File not found");
                                continue;
                            }

                            var extension = Path.GetExtension(imagePath).ToLower();

                            if (extension != ".jpg" &&
                                extension != ".jpeg" &&
                                extension != ".png" &&
                                extension != ".bmp" &&
                                extension != ".gif" &&
                                extension != ".webp")
                            {
                                Console.WriteLine("Please enter image file");
                                continue;
                            }

                            var fileName = Path.GetFileName(imagePath);
                            var fileBytes = await File.ReadAllBytesAsync(imagePath);

                            await SendStringAsync(socket, "image");
                            await SendStringAsync(socket, fileName);
                            await SendBytesAsync(socket, fileBytes);

                            Console.WriteLine("Image sent");
                        }
                        else if (choice == "3")
                        {
                            Console.Write("Enter audio path : ");
                            var audioPath = Console.ReadLine() ?? string. Empty;

                            if (!File.Exists(audioPath))
                            {
                                Console.WriteLine("File not found");
                                continue;
                            }

                            var extension = Path.GetExtension(audioPath).ToLower();

                            if (extension != ".mp3" &&
                                extension != ".wav" &&
                                extension != ".aac" &&
                                extension != ".m4a" &&
                                extension != ".flac" &&
                                extension != ".ogg")
                            {
                                Console.WriteLine("Please enter audio file");
                                continue;
                            }

                            var fileName = Path.GetFileName(audioPath);
                            var fileBytes = await File.ReadAllBytesAsync(audioPath);

                            await SendStringAsync(socket, "audio");
                            await SendStringAsync(socket, fileName);
                            await SendBytesAsync(socket, fileBytes);

                            Console.WriteLine("Audio sent");
                        }
                        else if (choice == "0")
                        {
                            await SendStringAsync(socket, "exit");
                            Console.WriteLine("Disconnected");
                            break;
                        }
                        else
                        {
                            Console.WriteLine("Wrong choice");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }
            finally
            {
                try
                {
                    if (socket.Connected)
                    {
                        socket.Shutdown(SocketShutdown.Both);
                    }
                }
                catch
                {
                }

                socket.Dispose();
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
        }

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
                    throw new Exception("Connection closed while receiving");
                }

                received += result;
            }
        }
    }
}