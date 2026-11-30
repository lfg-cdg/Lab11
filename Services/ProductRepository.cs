using BlazorApp.Models;

namespace BlazorApp.Services;

// Интерфейс: что умеет хранилище товаров
public interface IProductRepository
{
    // Срабатывает после любого изменения — открытые страницы перерисовываются сразу
    event Action? Changed;

    // Описание изменения для уведомлений в реальном времени («Добавлен товар …»)
    event Action<string>? Activity;

    IEnumerable<Product> GetAll();
    Product? GetById(int id);
    Product Add(string name, decimal price);
    bool Update(int id, string name, decimal price);
    bool Delete(int id);
}

// Реализация: список в памяти
public class ProductRepository : IProductRepository
{
    private readonly List<Product> _products = new()
    {
        new Product { Id = 1, Name = "Яблоко", Price = 1.20m },
        new Product { Id = 2, Name = "Банан", Price = 0.80m }
    };
    private readonly object _lock = new();

    public event Action? Changed;
    public event Action<string>? Activity;

    public IEnumerable<Product> GetAll()
    {
        lock (_lock) return _products.ToList();
    }

    public Product? GetById(int id)
    {
        lock (_lock) return _products.FirstOrDefault(p => p.Id == id);
    }

    public Product Add(string name, decimal price)
    {
        Product product;
        lock (_lock)
        {
            product = new Product
            {
                Id = _products.Count == 0 ? 1 : _products.Max(p => p.Id) + 1,
                Name = name,
                Price = price
            };
            _products.Add(product);
        }
        Changed?.Invoke();
        Activity?.Invoke($"Добавлен товар «{product.Name}», цена {product.Price:0.00}");
        return product;
    }

    public bool Update(int id, string name, decimal price)
    {
        lock (_lock)
        {
            var product = _products.FirstOrDefault(p => p.Id == id);
            if (product is null) return false;
            product.Name = name;
            product.Price = price;
        }
        Changed?.Invoke();
        Activity?.Invoke($"Товар «{name}» изменён, цена {price:0.00}");
        return true;
    }

    public bool Delete(int id)
    {
        Product? product;
        lock (_lock)
        {
            product = _products.FirstOrDefault(p => p.Id == id);
            if (product is null || !_products.Remove(product)) return false;
        }
        Changed?.Invoke();
        Activity?.Invoke($"Товар «{product.Name}» удалён");
        return true;
    }
}
