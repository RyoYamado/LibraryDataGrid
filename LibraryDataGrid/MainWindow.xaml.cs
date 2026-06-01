using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace LibraryDataGrid
{
    public partial class MainWindow : Window
    {
        public class Genre
        {
            public int Id { get; set; }
            public string Name { get; set; }
        }

        public class Book
        {
            public int Id { get; set; }
            public string Title { get; set; }
            public string Author { get; set; }
            public string Publisher { get; set; }
            public int YearOfPublication { get; set; }
            public decimal Price { get; set; }
            public int GenreId { get; set; }
            public Genre Genre { get; set; }
        }

        private const string ConnectionString =
            @"Server= (localdb)\MSSQLLocalDB;Database=librarydatabase;Trusted_Connection=True;";

        private List<Book> _allBooks = new List<Book>();

        public MainWindow()
        {
            InitializeComponent();
            LoadData();
            InitGenreFilter();
            ApplyFilters();
        }
        private void LoadData()
        {
            _allBooks = new List<Book>();

            const string sql = @"
                SELECT b.Id, b.Title, b.Author, b.Publisher,
                       b.YearOfPublication, b.Price, b.GenreId,
                       g.Name AS GenreName
                FROM Books b
                INNER JOIN Genres g ON b.GenreId = g.Id";

            try
            {
                using (SqlConnection conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            Book book = new Book
                            {
                                Id                = (int)reader["Id"],
                                Title             = reader["Title"].ToString(),
                                Author            = reader["Author"].ToString(),
                                Publisher         = reader["Publisher"].ToString(),
                                YearOfPublication = (int)reader["YearOfPublication"],
                                Price             = (decimal)reader["Price"],
                                GenreId           = (int)reader["GenreId"],
                                Genre = new Genre
                                {
                                    Id   = (int)reader["GenreId"],
                                    Name = reader["GenreName"].ToString()
                                }
                            };
                            _allBooks.Add(book);
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show(
                    "Ошибка подключения к БД:\n\n" + ex.Message +
                    "\n\nПроверьте строку подключения (поле ConnectionString).",
                    "Ошибка БД", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Непредвиденная ошибка:\n\n" + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void InitGenreFilter()
        {
            if (cmbGenre == null) return;

            string current = cmbGenre.SelectedItem != null
                ? cmbGenre.SelectedItem.ToString() : "— Все жанры —";

            var genreNames = _allBooks
                .Select(b => b.Genre.Name)
                .Distinct()
                .OrderBy(n => n)
                .ToList();

            cmbGenre.Items.Clear();
            cmbGenre.Items.Add("— Все жанры —");
            foreach (var g in genreNames)
                cmbGenre.Items.Add(g);

            int idx = cmbGenre.Items.IndexOf(current);
            cmbGenre.SelectedIndex = idx >= 0 ? idx : 0;
        }
        private void ApplyFilters()
        {
            if (dataGrid == null || cmbSort == null || cmbGenre == null || txtSearch == null)
                return;
            if (_allBooks == null) _allBooks = new List<Book>();

            string searchText    = txtSearch.Text != null ? txtSearch.Text.Trim().ToLower() : "";
            string selectedGenre = cmbGenre.SelectedItem != null ? cmbGenre.SelectedItem.ToString() : "";
            bool filterGenre     = selectedGenre != "— Все жанры —" && !string.IsNullOrEmpty(selectedGenre);

            IEnumerable<Book> result = _allBooks;

            if (!string.IsNullOrEmpty(searchText))
                result = result.Where(b =>
                    b.Title.ToLower().Contains(searchText) ||
                    b.Author.ToLower().Contains(searchText));

            if (filterGenre)
                result = result.Where(b => b.Genre.Name == selectedGenre);

            string sortOption = (cmbSort.SelectedItem as ComboBoxItem) != null
                ? (cmbSort.SelectedItem as ComboBoxItem).Content.ToString() : "";

            switch (sortOption)
            {
                case "Название (А-Я)":  result = result.OrderBy(b => b.Title); break;
                case "Название (Я-А)":  result = result.OrderByDescending(b => b.Title); break;
                case "Автор (А-Я)":     result = result.OrderBy(b => b.Author); break;
                case "Год (возр.)":     result = result.OrderBy(b => b.YearOfPublication); break;
                case "Год (убыв.)":     result = result.OrderByDescending(b => b.YearOfPublication); break;
                case "Цена (возр.)":    result = result.OrderBy(b => b.Price); break;
                case "Цена (убыв.)":    result = result.OrderByDescending(b => b.Price); break;
            }

            List<Book> list = result.ToList();
            dataGrid.ItemsSource = list;
            txtStatus.Text = string.Format("Показано записей: {0} из {1}", list.Count, _allBooks.Count);
        }

        private void btnAdd_Click(object sender, RoutedEventArgs e)
        {
            BookDialog dialog = new BookDialog();
            dialog.Owner = this;

            if (dialog.ShowDialog() == true && dialog.ResultBook != null)
            {
                _allBooks.Add(dialog.ResultBook);
                InitGenreFilter();
                ApplyFilters();
            }
        }

        private void btnEdit_Click(object sender, RoutedEventArgs e)
        {
            Book selected = dataGrid.SelectedItem as Book;
            if (selected == null)
            {
                MessageBox.Show("Выберите книгу для редактирования.",
                    "Редактирование", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            BookDialog dialog = new BookDialog(selected);
            dialog.Owner = this;

            if (dialog.ShowDialog() == true && dialog.ResultBook != null)
            {
                int idx = _allBooks.FindIndex(b => b.Id == selected.Id);
                if (idx >= 0)
                    _allBooks[idx] = dialog.ResultBook;

                InitGenreFilter();
                ApplyFilters();
            }
        }

        private void btnDelete_Click(object sender, RoutedEventArgs e)
        {
            Book selected = dataGrid.SelectedItem as Book;
            if (selected == null)
            {
                MessageBox.Show("Выберите книгу для удаления.",
                    "Удаление", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            MessageBoxResult confirm = MessageBox.Show(
                string.Format("Удалить книгу \"{0}\"?\nЭто действие нельзя отменить.", selected.Title),
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (confirm != MessageBoxResult.Yes) return;

            try
            {
                using (SqlConnection conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand("DELETE FROM Books WHERE Id = @Id", conn))
                    {
                        cmd.Parameters.AddWithValue("@Id", selected.Id);
                        cmd.ExecuteNonQuery();
                    }
                }

                _allBooks.Remove(selected);
                InitGenreFilter();
                ApplyFilters();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка удаления:\n" + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void txtSearch_TextChanged(object sender, TextChangedEventArgs e) => ApplyFilters();
        private void cmbGenre_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyFilters();
        private void cmbSort_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyFilters();

        private void btnReset_Click(object sender, RoutedEventArgs e)
        {
            txtSearch.Clear();
            cmbGenre.SelectedIndex = 0;
            cmbSort.SelectedIndex  = 0;
            ApplyFilters();
        }
    }
}
