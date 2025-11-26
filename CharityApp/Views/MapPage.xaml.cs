using CharityApp.Models;
using CharityApp.Services;
using Microsoft.Web.WebView2.Core;
using Newtonsoft.Json;
using System;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace CharityApp.Views
{
    public partial class MapPage : Page
    {
        private DatabaseService _dbService = new DatabaseService();
        private string yandexKey = "443a115b-7280-4b3e-8ec4-2eb18f6c78bc";
        public MapPage()
        {
            InitializeComponent();
            MapWebView.NavigationCompleted += MapWebView_NavigationCompleted;
            MapWebView.CoreWebView2InitializationCompleted += MapWebView_CoreWebView2InitializationCompleted;
            LoadMap();
        }

        private async void LoadMap()
        {
            try
            {
                // Показываем индикатор загрузки
                LoadingOverlay.Visibility = Visibility.Visible;
                MapWebView.Visibility = Visibility.Collapsed;

                var orgs = _dbService.GetOrganizationsForMap();
                System.Diagnostics.Debug.WriteLine($"Загружено организаций: {orgs?.Count ?? 0}");

                string pinsJs = "";
                foreach (var org in orgs)
                {
                    System.Diagnostics.Debug.WriteLine($"Геокодирование: {org.City}, {org.Address}");
                    var coords = await GeocodeAddress(org.City + ", " + org.Address);
                    double lat = 55.7558; // Значение по умолчанию (Москва)
                    double lon = 37.6173; // Значение по умолчанию (Москва)
                    if (coords.HasValue)
                    {
                        (lat, lon) = coords.Value;
                        System.Diagnostics.Debug.WriteLine($"Успех! {org.Name}: [{lat}, {lon}]");
                    }
                    else
                    {
                        System.Diagnostics.Debug.WriteLine($"Ошибка геокодирования: {org.Name}");
                    }
                    pinsJs += $"myMap.geoObjects.add(new ymaps.Placemark([{lat}, {lon}], {{ balloonContent: '<b>{EscapeJs(org.Name)}</b><br>{EscapeJs(org.Address)}<br>{EscapeJs(org.City)}<br>⭐ {org.Rating:F1}' }}));";
                }

                string html = $@"
                    <!DOCTYPE html>
                    <html>
                    <head>
                        <meta charset='utf-8' />
                        <title>Yandex Maps</title>
                        <script src='https://api-maps.yandex.ru/2.1/?apikey={yandexKey}&lang=ru_RU' type='text/javascript'></script>
                        <script>
                            ymaps.ready(function () {{
                                console.log('Yandex Maps API загружен');
                                if (!ymaps.Map) {{
                                    document.getElementById('myMap').innerHTML = '<h2 style=""color:red"">Ошибка API Яндекс.Карт</h2>';
                                    window.chrome.webview.postMessage('error');
                                    return;
                                }}
                                var myMap = new ymaps.Map('myMap', {{ center: [55.7558, 37.6173], zoom: 10 }});
                                {pinsJs}
                                console.log('Карта создана успешно');
                                window.chrome.webview.postMessage('ready');
                            }});
                        </script>
                        <style>
                            html, body {{ margin: 0; padding: 0; height: 100%; }}
                            #myMap {{ height: 100%; width: 100%; }}
                        </style>
                    </head>
                    <body>
                        <div id='myMap'></div>
                    </body>
                    </html>";

                await MapWebView.EnsureCoreWebView2Async(null);

                // Подписываемся на сообщения от JavaScript
                MapWebView.CoreWebView2.WebMessageReceived += (s, args) =>
                {
                    var message = args.TryGetWebMessageAsString();
                    Dispatcher.Invoke(() =>
                    {
                        if (message == "ready")
                        {
                            // Карта загрузилась успешно
                            LoadingOverlay.Visibility = Visibility.Collapsed;
                            MapWebView.Visibility = Visibility.Visible;
                        }
                        else if (message == "error")
                        {
                            // Ошибка загрузки API
                            ShowError("Ошибка загрузки API Яндекс.Карт");
                        }
                    });
                };

                MapWebView.NavigateToString(html);
                System.Diagnostics.Debug.WriteLine("HTML отправлен в WebView2");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"КРИТИЧЕСКАЯ ОШИБКА LoadMap: {ex}");
                ShowError($"Не удалось загрузить карту: {ex.Message}");
            }
        }

        private void MapWebView_CoreWebView2InitializationCompleted(object sender, CoreWebView2InitializationCompletedEventArgs e)
        {
            if (!e.IsSuccess)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка инициализации WebView2: {e.InitializationException}");
                ShowError("Не удалось инициализировать WebView2");
            }
        }

        private void MapWebView_NavigationCompleted(object sender, CoreWebView2NavigationCompletedEventArgs e)
        {
            System.Diagnostics.Debug.WriteLine($"NavigationCompleted: IsSuccess={e.IsSuccess}, WebErrorStatus={e.WebErrorStatus}");
            if (!e.IsSuccess)
            {
                ShowError($"Ошибка загрузки карты: {e.WebErrorStatus}");
            }
        }

        private void ShowError(string message)
        {
            Dispatcher.Invoke(() =>
            {
                LoadingOverlay.Visibility = Visibility.Visible;
                MapWebView.Visibility = Visibility.Collapsed;
                LoadingPanel.Children.Clear();
                LoadingPanel.Children.Add(new TextBlock
                {
                    Text = message,
                    FontSize = 16,
                    Foreground = new SolidColorBrush(Colors.Red),
                    TextWrapping = TextWrapping.Wrap,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    TextAlignment = TextAlignment.Center
                });
            });
        }

        private async Task<(double, double)?> GeocodeAddress(string address)
        {
            if (string.IsNullOrEmpty(address))
                return null;
            try
            {
                using (var httpClient = new HttpClient())
                {
                    var encodedAddress = Uri.EscapeDataString(address);
                    var url = $"https://geocode-maps.yandex.ru/1.x/?apikey={yandexKey}&geocode={encodedAddress}&format=json&results=1";
                    System.Diagnostics.Debug.WriteLine($"Запрос геокодирования: {url}");
                    var response = await httpClient.GetAsync(url);
                    System.Diagnostics.Debug.WriteLine($"HTTP Status: {response.StatusCode}");
                    if (!response.IsSuccessStatusCode)
                    {
                        System.Diagnostics.Debug.WriteLine($"ОШИБКА API: {response.StatusCode}");
                        return null;
                    }
                    var json = await response.Content.ReadAsStringAsync();
                    System.Diagnostics.Debug.WriteLine($"Ответ API (первые 200 символов): {json.Substring(0, Math.Min(200, json.Length))}");
                    dynamic data = JsonConvert.DeserializeObject(json);
                    if (data?.response?.GeoObjectCollection?.metaDataProperty?.type != "FeatureCollection")
                    {
                        System.Diagnostics.Debug.WriteLine("Неверная структура ответа API");
                        return null;
                    }
                    var featureMember = data.response.GeoObjectCollection.featureMember;
                    if (featureMember == null || featureMember.Length == 0)
                    {
                        System.Diagnostics.Debug.WriteLine("Нет результатов геокодирования");
                        return null;
                    }
                    dynamic point = featureMember[0].GeoObject.Point.pos;
                    var coords = point.ToString().Split(' ');
                    double lat = 0.0;
                    double lon = 0.0;
                    if (coords.Length == 2 &&
                        double.TryParse(coords[1], System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out lat) &&
                        double.TryParse(coords[0], System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out lon))
                    {
                        System.Diagnostics.Debug.WriteLine($"Успешное парсинг координат: lat={lat}, lon={lon}");
                        return (lat, lon);
                    }
                    System.Diagnostics.Debug.WriteLine("Ошибка парсинга координат");
                    return null;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"ИСКЛЮЧЕНИЕ геокодирования: {ex.Message}");
                return null;
            }
        }

        private string EscapeJs(string input)
        {
            if (string.IsNullOrEmpty(input)) return "";
            return input.Replace("\\", "\\\\").Replace("'", "\\'").Replace("\"", "\\\"").Replace("\n", "\\n");
        }
    }
}