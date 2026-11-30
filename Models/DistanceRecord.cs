using System.ComponentModel.DataAnnotations;

namespace BlazorApp.Models;

public class DistanceRecord
{
    public int Id { get; set; }

    [Display(Name = "Маршрут")]
    [Required(ErrorMessage = "Укажите название маршрута.")]
    [StringLength(100, ErrorMessage = "Название не длиннее 100 символов.")]
    public string Title { get; set; } = string.Empty;

    [Display(Name = "Широта 1")]
    [Range(-90, 90, ErrorMessage = "Широта должна быть от -90 до 90.")]
    public double Lat1 { get; set; }

    [Display(Name = "Долгота 1")]
    [Range(-180, 180, ErrorMessage = "Долгота должна быть от -180 до 180.")]
    public double Lon1 { get; set; }

    [Display(Name = "Широта 2")]
    [Range(-90, 90, ErrorMessage = "Широта должна быть от -90 до 90.")]
    public double Lat2 { get; set; }

    [Display(Name = "Долгота 2")]
    [Range(-180, 180, ErrorMessage = "Долгота должна быть от -180 до 180.")]
    public double Lon2 { get; set; }

    [Display(Name = "Расстояние, км")]
    public double DistanceKm { get; set; }   // считает сервер
}
