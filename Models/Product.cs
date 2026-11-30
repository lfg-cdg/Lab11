using System.ComponentModel.DataAnnotations;

namespace BlazorApp.Models;

public class Product
{
    public int Id { get; set; }

    [Display(Name = "Название")]
    [Required(ErrorMessage = "Укажите название товара.")]
    [StringLength(100, ErrorMessage = "Название не длиннее 100 символов.")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Цена")]
    [Range(0.01, 1_000_000, ErrorMessage = "Цена должна быть от 0,01 до 1 000 000.")]
    public decimal Price { get; set; }
}
