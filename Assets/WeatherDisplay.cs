using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using TMPro;
using System;
using NaughtyAttributes;

[System.Serializable]
public class WeatherResponse
{
    public CurrentWeather current;
}

[System.Serializable]
public class CurrentWeather
{
    public float temperature_2m;
    public int weather_code;
    public float wind_speed_10m;
    public float precipitation;
}

public class WeatherDisplay : MonoBehaviour
{
    [SerializeField] private string url = "https://api.open-meteo.com/v1/forecast?latitude=52.52&longitude=13.41&current=temperature_2m,weather_code,wind_speed_10m,precipitation&timezone=Europe%2FMoscow&forecast_days=1&temporal_resolution=hourly_6";
    [SerializeField] private TMP_Text weatherText;
    
    private void Start()
    {
        StartCoroutine(UpdateWeather());
    }
    
    private IEnumerator UpdateWeather()
    {
        UnityWebRequest www = new(url);
        www.downloadHandler = new DownloadHandlerBuffer();
        yield return www.SendWebRequest();
        
        if (www.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError($"Weather API Error: {www.error}");
            if (weatherText != null)
                weatherText.text = "Данные о погоде недоступны";
        }
        else
        {
            try
            {
                WeatherResponse weatherData = JsonUtility.FromJson<WeatherResponse>(www.downloadHandler.text);
                
                float temperature = weatherData.current.temperature_2m;
                int weatherCode = weatherData.current.weather_code;
                float windSpeed = weatherData.current.wind_speed_10m;
                float precipitation = weatherData.current.precipitation;
                
                string weatherDescription = GetWeatherDescription(weatherCode);
                
                if (weatherText != null)
                {
                    weatherText.text = $"Температура: {temperature:F1}°C\nПогода: {weatherDescription}\nВетер: {windSpeed:F1} м/с\nОсадки: {precipitation:F1}мм";
                }
                
                Debug.Log($"Weather updated: {temperature}°C, {weatherDescription}, {windSpeed}m/s, {precipitation}mm");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to parse weather data: {e.Message}");
                if (weatherText != null)
                    weatherText.text = "Ошибка обработки данных погоды";
            }
        }
    }
    
    private string GetWeatherDescription(int weatherCode)
    {
        return weatherCode switch
        {
            0 => "Ясное небо",
            1 => "В основном ясно",
            2 => "Переменная облачность",
            3 => "Пасмурно",
            45 => "Туман",
            48 => "Туман",
            51 => "Лёгкая морось",
            53 => "Умеренная морось",
            55 => "Густая морось",
            56 => "Лёгкая ледяная морось",
            57 => "Густая ледяная морось",
            61 => "Слабый дождь",
            63 => "Умеренный дождь",
            65 => "Сильный дождь",
            66 => "Лёгкий ледяной дождь",
            67 => "Сильный ледяной дождь",
            71 => "Слабый снег",
            73 => "Умеренный снег",
            75 => "Сильный снег",
            77 => "Снежная крупа",
            80 => "Слабые ливневые дожди",
            81 => "Умеренные ливневые дожди",
            82 => "Сильные ливневые дожди",
            85 => "Слабые снежные ливни",
            86 => "Сильные снежные ливни",
            95 => "Гроза",
            96 => "Гроза с градом",
            99 => "Гроза с сильным градом",
            _ => "Неизвестная погода"
        };
    }

    [Button]
    private void RefreshWeather()
    {
        StartCoroutine(UpdateWeather());
    }
}
