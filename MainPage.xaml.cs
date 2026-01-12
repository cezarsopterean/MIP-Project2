using System.Text;
using System.IO;
using System.Linq;

namespace Project2;

public partial class MainPage : ContentPage
{
    private List<Book> books = new List<Book>();

    public class Book
    {
        public string Title { get; set; }
        public string Author { get; set; }
        public string Year { get; set; }
        // 0 = default, 1 = in progress, 2 = read
        public int Status { get; set; } = 0;

        // Reference to the UI Frame for this book
        public Frame FrameRef { get; set; }

        public string DisplayText =>
            Status switch
            {
                1 => $"{Title} - {Author} - {Year} (In Progress)",
                2 => $"✓ {Title} - {Author} - {Year}",
                _ => $"{Title} - {Author} - {Year}"
            };
    }

    private string FilePath =>
        Path.Combine(FileSystem.AppDataDirectory, "books.txt");

    public MainPage()
    {
        InitializeComponent();

        AddNewBookButton.Clicked += AddNewBook;
        DeleteBookButton.Clicked += DeleteBook;
        ToggleBookStatusButton.Clicked += ToggleBookStatus;
        BookList.SelectionChanged += BookList_SelectionChanged;

        LoadBooks();
    }

    private void LoadBooks()
    {
        if (!File.Exists(FilePath))
            return;

        var lines = File.ReadAllLines(FilePath);

        books = lines
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .Select(line =>
            {
                var parts = line.Split('|');
                if (parts.Length < 4)
                    return null;

                return new Book
                {
                    Title = parts[0],
                    Author = parts[1],
                    Year = parts[2],
                    Status = int.TryParse(parts[3], out var s) ? s : 0
                };
            })
            .Where(b => b != null)
            .ToList()!;

        BookList.ItemsSource = books;
    }

    private void SaveBooks()
    {
        var sb = new StringBuilder();

        foreach (var b in books)
            sb.AppendLine($"{b.Title}|{b.Author}|{b.Year}|{b.Status}");

        File.WriteAllText(FilePath, sb.ToString());
    }

    private void OnBookFrameLoaded(object sender, EventArgs e)
    {
        var frame = sender as Frame;
        var book = frame?.BindingContext as Book;

        if (book != null)
        {
            book.FrameRef = frame;

            VisualStateManager.GoToState(frame, book.Status switch
            {
                1 => "InProgress",
                2 => "Read",
                _ => "Default"
            });
        }
    }

    private async void AddNewBook(object sender, EventArgs e)
    {
        string title = await DisplayPromptAsync("Add Book", "Enter the book title:");
        if (string.IsNullOrWhiteSpace(title)) return;

        string author = await DisplayPromptAsync("Add Book", "Enter the author's name:");
        if (string.IsNullOrWhiteSpace(author)) return;

        string year = await DisplayPromptAsync("Add Book", "Enter the publishing year:");
        if (string.IsNullOrWhiteSpace(year)) return;

        var book = new Book
        {
            Title = title,
            Author = author,
            Year = year
        };

        books.Add(book);

        BookList.ItemsSource = null;
        BookList.ItemsSource = books;

        SaveBooks();
    }

    private async void DeleteBook(object sender, EventArgs e)
    {
        var selected = BookList.SelectedItem as Book;

        if (selected == null)
        {
            await DisplayAlert("Error", "No book was selected.", "OK");
            return;
        }

        books.Remove(selected);

        BookList.ItemsSource = null;
        BookList.ItemsSource = books;

        BookList.SelectedItem = null;

        SaveBooks();
    }

    private async void ToggleBookStatus(object sender, EventArgs e)
    {
        var selected = BookList.SelectedItem as Book;

        if (selected == null)
        {
            await DisplayAlert("Error", "No book was selected.", "OK");
            return;
        }

        selected.Status = (selected.Status + 1) % 3;

        BookList.ItemsSource = null;
        BookList.ItemsSource = books;

        if (selected.FrameRef != null)
        {
            VisualStateManager.GoToState(selected.FrameRef, selected.Status switch
            {
                1 => "InProgress",
                2 => "Read",
                _ => "Default"
            });
        }

        SaveBooks();
    }

    private void BookList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.PreviousSelection.FirstOrDefault() is Book oldBook && oldBook.FrameRef != null)
        {
            VisualStateManager.GoToState(oldBook.FrameRef, oldBook.Status switch
            {
                1 => "InProgress",
                2 => "Read",
                _ => "Default"
            });
        }

        if (e.CurrentSelection.FirstOrDefault() is Book newBook && newBook.FrameRef != null)
        {
            VisualStateManager.GoToState(newBook.FrameRef, "Selected");
        }
    }
}
