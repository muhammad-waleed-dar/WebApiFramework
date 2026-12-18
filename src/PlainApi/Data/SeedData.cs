using PlainApi.Models;

namespace PlainApi.Data;

public static class SeedData
{
    // Adds 4 authors and 16 books, only if the table is empty
    public static void Seed(AppDbContext db)
    {
        if (db.Authors.Any()) return;

        db.Authors.AddRange(
            new Author { Name = "George Orwell", Books = {
                new Book { Title = "1984", Year = 1949, Price = 9.99 },
                new Book { Title = "Animal Farm", Year = 1945, Price = 7.50 },
                new Book { Title = "Homage to Catalonia", Year = 1938, Price = 8.25 },
                new Book { Title = "Down and Out in Paris and London", Year = 1933, Price = 8.00 } } },
            new Author { Name = "Jane Austen", Books = {
                new Book { Title = "Pride and Prejudice", Year = 1813, Price = 6.99 },
                new Book { Title = "Emma", Year = 1815, Price = 6.50 },
                new Book { Title = "Persuasion", Year = 1817, Price = 6.25 },
                new Book { Title = "Sense and Sensibility", Year = 1811, Price = 6.75 } } },
            new Author { Name = "Agatha Christie", Books = {
                new Book { Title = "The Mysterious Affair at Styles", Year = 1920, Price = 7.25 },
                new Book { Title = "Murder on the Orient Express", Year = 1934, Price = 9.50 },
                new Book { Title = "And Then There Were None", Year = 1939, Price = 9.75 },
                new Book { Title = "Death on the Nile", Year = 1937, Price = 9.25 } } },
            new Author { Name = "Mark Twain", Books = {
                new Book { Title = "Tom Sawyer", Year = 1876, Price = 5.99 },
                new Book { Title = "Huckleberry Finn", Year = 1884, Price = 6.49 },
                new Book { Title = "The Prince and the Pauper", Year = 1881, Price = 5.75 },
                new Book { Title = "Life on the Mississippi", Year = 1883, Price = 6.10 } } }
        );
        db.SaveChanges();
    }
}