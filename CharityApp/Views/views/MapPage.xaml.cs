using CharityApp.Models;
using CharityApp.Services;
using Microsoft.Web.WebView2.Core;
using Newtonsoft.Json;
using System;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;

namespace CharityApp.Views
{
    public partial class MapPage : Page
    {
        private readonly DatabaseService _dbService = new DatabaseService();
        private readonly string _yandexKey = "a319b40d-0278-4f9b-9ddd-443fd2127c63"; // Замените на ваш ключ

        public MapPage()
        {
            InitializeComponent();
            MapWebView.NavigationCompleted += MapWebView_NavigationCompleted;
            LoadMap();
        }

        private void LoadMap()
        {
            try
            {
                if (MapWebView.CoreWebView2 == null)
                {
                    System.Diagnostics.Debug.WriteLine("WebView2 не инициализирован");
                    MessageBox.Show("Ошибка: WebView2 не инициализирован");
                    return;
                }

                var orgs = _dbService.GetOrganizationsForMap();
                string pinsJs = "";
                foreach (var org in orgs)
                {
                    var coords = GeocodeAddress($"{org.City}, {org.Address}");
                    if (coords.HasValue)
                    {
                        var (lat, lon) = coords.Value;
                        pinsJs += $"myMap.geoObjects.add(new ymaps.Placemark([{lat}, {lon}], {{ balloonContent: '<b>{org.Name?.Replace("'", "\\'") ?? "Без названия"}</b><br>Адрес: {org.Address?.Replace("'", "\\'") ?? ""}<br>Город: {org.City?.Replace("'", "\\'") ?? ""}<br>Рейтинг: {org.Rating:F1}' }}));";
                    }
                    else
                    {
                        System.Diagnostics.Debug.WriteLine($"Не удалось геокодировать адрес: {org.City}, {org.Address}");
                        pinsJs += $"myMap.geoObjects.add(new ymaps.Placemark([55.7558, 37.6173], {{ balloonContent: '<b>{org.Name?.Replace("'", "\\'") ?? "Без названия"}</b><br>Адрес не найден' }}));";
                    }
                }

                string html = $@"
                    <!DOCTYPE html>
                    <html>
                    <head>
                        <meta http-equiv='Content-Type' content='text/html; charset=utf-8' />
                        <title>Yandex Maps</title>
                        <script src='https://api-maps.yandex.ru/2.1/?apikey={_yandexKey}&lang=ru_RU' type='text/javascript'></script>
                        <script type='text/javascript'>
                            ymaps.ready(function () {{
                                var myMap = new ymaps.Map('myMap', {{ center: [55.7558, 37.6173], zoom: 10 }});
                                {pinsJs}
                            }});
                        </script>
                        <style type='text/css'>
                            body, html {{ margin: 0; padding: 0; height: 100%; }}
                            #myMap {{ height: 100%; width: 100%; }}
                        </style>
                    </head>
                    <body>
                        <div id='myMap'></div>
                    </body>
                    </html>";

                MapWebView.NavigateToString(html);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка загрузки карты: {ex.Message}");
                MessageBox.Show($"Ошибка загрузки карты: {ex.Message}");
            }
        }

        private (double lat, double lon)? GeocodeAddress(string address)
        {
            if (string.IsNullOrWhiteSpace(address))
            {
                System.Diagnostics.Debug.WriteLine("Адрес пустой или null");
                return null;
            }

            try
            {
                using (var client = new HttpClient())
                {
                    string url = $"https://geocode-maps.yandex.ru/1.x/?apikey={_yandexKey}&geocode={Uri.EscapeDataString(address)}&format=json";
                    var response = client.GetAsync(url).Result; // Синхронный вызов через .Result
                    response.EnsureSuccessStatusCode();
                    string json = response.Content.ReadAsStringAsync().Result; // Синхронный вызов
                    dynamic data = JsonConvert.DeserializeObject(json);

                    string pos = data?.response?.GeoObjectCollection?.featureMember?[0]?.GeoObject?.Point?.pos?.ToString();
                    if (string.IsNullOrEmpty(pos))
                    {
                        System.Diagnostics.Debug.WriteLine($"Не удалось получить координаты для адреса: {address}");
                        return null;
                    }

                    var coords = pos.Split(' ');
                    if (coords.Length != 2 || !double.TryParse(coords[1], out double lat) || !double.TryParse(coords[0], out double lon))
                    {
                        System.Diagnostics.Debug.WriteLine($"Неверный формат координат для адреса: {address}");
                        return null;
                    }

                    return (lat, lon);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка геокодирования адреса {address}: {ex.Message}");
                return null;
            }
        }

        private void MapWebView_NavigationCompleted(object sender, CoreWebView2NavigationCompletedEventArgs e)
        {
            try
            {
                if (!e.IsSuccess)
                {
                    System.Diagnostics.Debug.WriteLine($"Ошибка навигации WebView2: {e.WebErrorStatus}");
                    MessageBox.Show($"Ошибка загрузки карты: {e.WebErrorStatus}");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка в NavigationCompleted: {ex.Message}");
                MessageBox.Show($"Ошибка загрузки карты: {ex.Message}");
            }
        }
    }
}