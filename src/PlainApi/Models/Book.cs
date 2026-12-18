using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace PlainApi.Models;

public class Book
{
    public int Id { get; set; }

    [Required, StringLength(200)]
    public string Title { get; set; } = "";

    [Range(1000, 2100)]
    public int Year { get; set; }

    // double, not decimal: SQLite cannot sort decimal columns
    [Range(0, 10000)]
    public double Price { get; set; }

    public int AuthorId { get; set; }

    [JsonIgnore]
    public Author? Author { get; set; }
}