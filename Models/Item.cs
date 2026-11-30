using System.ComponentModel.DataAnnotations;

namespace BlazorApp.Models;

// Лабораторная 11: запись в таблице Items базы PostgreSQL
public class Item
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Укажите название.")]
    [StringLength(100, ErrorMessage = "Название не длиннее 100 символов.")]
    public string Name { get; set; } = string.Empty;

    // Npgsql хранит время в timestamptz, поэтому только UTC
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
