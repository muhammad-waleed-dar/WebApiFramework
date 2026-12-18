using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace PlainApi.Models;

public class Author
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = "";

    // One author has many books. Hidden from JSON to avoid loops.
    [JsonIgnore]
    public List<Book> Books { get; set; } = new();
}