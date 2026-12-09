using Common9;
using HtmlAgilityPack;
using Newtonsoft.Json;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace Parser
{
    internal class Program
    {
        public static float TimeUpdate = 60;
        public static int Month = 1;
        static string Url = "https://www.fa.ru/perm/news/";
        static List<News> News = new List<News>();

        public static string DebugFile = "debug.txt";
        static Stream StreamFile = File.Create(DebugFile);
        static TextWriterTraceListener WriterTraceListener = new TextWriterTraceListener(StreamFile);

        static System.Timers.Timer Timer;

        static void Main(string[] args)
        {
            Trace.Listeners.Add(WriterTraceListener);
            Trace.AutoFlush = true;

            Console.Write("Введите частоту обновления новостей: ");
            string timeUpdate = Console.ReadLine();
            if (string.IsNullOrEmpty(timeUpdate) == false)
                TimeUpdate = Convert.ToInt32(timeUpdate);

            Console.Write("Введите период новостей: ");
            string month = Console.ReadLine();
            if (string.IsNullOrEmpty(month) == false)
                Month = Convert.ToInt32(month);

            AsyncGetContent();

            Timer = new System.Timers.Timer(TimeUpdate * 1000);
            Timer.Elapsed += TimerTick;
            Timer.Start();

            StartServer();

            Console.Read();
            Trace.Flush();
        }

        public static void StartServer()
        {
            IPEndPoint EndPoint = new IPEndPoint(
                IPAddress.Parse("127.0.0.1"), 5000);

            Socket sListener = new Socket(
                AddressFamily.InterNetwork,
                SocketType.Stream,
                ProtocolType.Tcp);
            sListener.Bind(EndPoint);
            sListener.Listen(10);

            while (true)
            {
                Socket handler = sListener.Accept();
                byte[] buffer = new byte[10485760];
                int lBuffer = handler.Receive(buffer);
                string Message = Encoding.UTF8.GetString(buffer, 0, lBuffer);
                Command command = JsonConvert.DeserializeObject<Command>(Message);

                if (command.Message == "start")
                {
                    string Response = JsonConvert.SerializeObject(News);
                    buffer = Encoding.UTF8.GetBytes(Response);
                    handler.Send(buffer);
                }
            }
        }

        private static void TimerTick(object? sender, System.Timers.ElapsedEventArgs e) => AsyncGetContent();

        public static async void AsyncGetContent()
        {
            string content = await GetContent();
            ParseContent(content);
        }

        public static async Task<string> GetContent()
        {
            Trace.WriteLine(DateTime.Now.ToString("HH:mm:ss dd.MM.yyyy") + ": получение контента");
            try
            {
                using (HttpClient client = new HttpClient())
                {
                    string content = await client.GetStringAsync(Url);
                    Trace.WriteLine(DateTime.Now.ToString("HH:mm:ss dd.MM.yyyy") + ": контент получен");
                    return content;
                }
            }
            catch (Exception ex)
            {
                Trace.WriteLine(DateTime.Now.ToString("HH:mm:ss dd.MM.yyyy") + ": ошибка получения контента: " + ex.Message);
                return null;
            }
        }

        public static void ParseContent(string content)
        {
            try
            {
                Trace.WriteLine(DateTime.Now.ToString("HH:mm:ss dd.MM.yyyy") + ": парсинг контента");

                News.Clear();

                var html = new HtmlDocument();
                html.LoadHtml(content);

                var document = html.DocumentNode;

                HtmlNodeCollection ContentNews = document.SelectNodes("//article[@class='news-card _big app-grid__span-4'] | //article[@class='news-card']");

                foreach (var ContentNew in ContentNews)
                {
                    string Name = ContentNew.SelectSingleNode(".//h2[@class='news-card__title']")?.InnerText ?? "Нету";
                    string Description = ContentNew.SelectSingleNode(".//p[@class='news-card__text']")?.InnerText ?? "Нету";
                    string Date = ContentNew.SelectSingleNode(".//*[@class='news-card__date']")?.InnerText ?? "Нету";
                    string Src = ContentNew.SelectSingleNode(".//a[@class='news-card__link']")?.GetAttributeValue("href", "") ?? "Нету";
                    string SrcImg = ContentNew.SelectSingleNode(".//div[@class='news-card__img']/img")?.GetAttributeValue("src", "") ?? "Нету";

                    if (!string.IsNullOrEmpty(Src) && Src.StartsWith("/"))
                    {
                        Src = "https://www.fa.ru" + Src;
                    }

                    DateTime DateNew = DateTime.Parse(Date);

                    if (DateNew.Month != Month) continue;

                    News.Add(new Common9.News(
                        Name,
                        Description,
                        DateNew,
                        Src,
                        SrcImg));
                }
            }
            catch (Exception ex)
            {
                Trace.WriteLine(DateTime.Now.ToString("HH:mm:ss dd.MM.yyyy") + ": ошибка парсинга контента: " + ex.Message);
            }
        }
    }
}
