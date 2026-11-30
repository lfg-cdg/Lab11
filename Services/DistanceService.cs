using BlazorApp.Models;

namespace BlazorApp.Services;

public class DistanceService
{
    private readonly List<DistanceRecord> _items = new();
    private readonly object _lock = new();
    private int _nextId = 1;

    // Срабатывает после любого изменения — открытые страницы перерисовываются сразу
    public event Action? Changed;

    // Описание изменения для уведомлений в реальном времени («Добавлен маршрут …»)
    public event Action<string>? Activity;

    public DistanceService()
    {
        // Начальные данные, чтобы таблица на странице не была пустой
        Create(new DistanceRecord { Title = "Москва — Санкт-Петербург", Lat1 = 55.7558, Lon1 = 37.6173, Lat2 = 59.9343, Lon2 = 30.3351 });
        Create(new DistanceRecord { Title = "Лондон — Париж", Lat1 = 51.5074, Lon1 = -0.1278, Lat2 = 48.8566, Lon2 = 2.3522 });
    }

    public List<DistanceRecord> GetAll()
    {
        lock (_lock) return _items.ToList();
    }

    public DistanceRecord? GetById(int id)
    {
        lock (_lock) return _items.FirstOrDefault(x => x.Id == id);
    }

    public DistanceRecord Create(DistanceRecord record)
    {
        lock (_lock)
        {
            record.Id = _nextId++;
            record.DistanceKm = Calc(record);
            _items.Add(record);
        }
        Changed?.Invoke();
        Activity?.Invoke($"Добавлен маршрут «{record.Title}»: {record.DistanceKm:F2} км");
        return record;
    }

    public bool Update(int id, DistanceRecord updated)
    {
        DistanceRecord? record;
        lock (_lock)
        {
            record = _items.FirstOrDefault(x => x.Id == id);
            if (record is null) return false;

            record.Title = updated.Title;
            record.Lat1 = updated.Lat1;
            record.Lon1 = updated.Lon1;
            record.Lat2 = updated.Lat2;
            record.Lon2 = updated.Lon2;
            record.DistanceKm = Calc(record);
        }
        Changed?.Invoke();
        Activity?.Invoke($"Маршрут «{record.Title}» изменён: {record.DistanceKm:F2} км");
        return true;
    }

    public bool Delete(int id)
    {
        DistanceRecord? record;
        lock (_lock)
        {
            record = _items.FirstOrDefault(x => x.Id == id);
            if (record is null || !_items.Remove(record)) return false;
        }
        Changed?.Invoke();
        Activity?.Invoke($"Маршрут «{record.Title}» удалён");
        return true;
    }

    public static double Calc(DistanceRecord r) =>
        Math.Round(Geo.Distance(r.Lat1, r.Lon1, r.Lat2, r.Lon2), 2);

    // Проверка координат
    public static List<string> Validate(DistanceRecord r)
    {
        var errors = new List<string>();

        void Check(double v, string name, double min, double max)
        {
            if (double.IsNaN(v) || double.IsInfinity(v) || v < min || v > max)
                errors.Add($"Поле {name} должно быть в диапазоне от {min} до {max}.");
        }

        Check(r.Lat1, "lat1", -90, 90);
        Check(r.Lon1, "lon1", -180, 180);
        Check(r.Lat2, "lat2", -90, 90);
        Check(r.Lon2, "lon2", -180, 180);
        return errors;
    }
}

// Формула гаверсинуса (из прошлых работ)
public static class Geo
{
    private const double R = 6371.0; // радиус Земли в км

    public static double Distance(double lat1, double lon1, double lat2, double lon2)
    {
        static double Rad(double deg) => deg * Math.PI / 180.0;

        double dLat = Rad(lat2 - lat1);
        double dLon = Rad(lon2 - lon1);

        double a = Math.Pow(Math.Sin(dLat / 2), 2) +
                   Math.Cos(Rad(lat1)) * Math.Cos(Rad(lat2)) * Math.Pow(Math.Sin(dLon / 2), 2);

        return R * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }
}
