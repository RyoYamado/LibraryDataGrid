using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace LibraryDataGrid
{
    public partial class BookDialog : Window
    {
        private const string ConnectionString =
            @"Server=(localdb)\MSSQLLocalDB;Database=librarydatabase;Trusted_Connection=True;";

        public MainWindow.Book ResultBook { get; private set; }

        private List<MainWindow.Genre> _genres = new List<MainWindow.Genre>();
        private MainWindow.Book _editBook;

        public BookDialog(MainWindow.Book bookToEdit = null)
        {
            InitializeComponent();
            _editBook = bookToEdit;
            LoadGenres();

            if (_editBook != null)
            {
                Title         = "Редактировать книгу";
                txtTitle.Text     = _editBook.Title;
                txtAuthor.Text    = _editBook.Author;
                txtPublisher.Text = _editBook.Publisher;
                txtYear.Text      = _editBook.YearOfPublication.ToString();
                txtPrice.Text     = _editBook.Price.ToString("N2").Replace(",", ".");

                for (int i = 0; i < cmbGenre.Items.Count; i++)
                {
                    var item = cmbGenre.Items[i] as ComboBoxItem;
                    if (item != null && (int)item.Tag == _editBook.GenreId)
                    {
                        cmbGenre.SelectedIndex = i;
                        break;
                    }
                }
            }
            else
            {
                Title = "Добавить книгу";
            }
        }

        private void LoadGenres()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand("SELECT Id, Name FROM Genres ORDER BY Name", conn))
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var genre = new MainWindow.Genre
                            {
                                Id   = (int)reader["Id"],
                                Name = reader["Name"].ToString()
                            };
                            _genres.Add(genre);

                            var item = new ComboBoxItem
                            {
                                Content = genre.Name,
                                Tag     = genre.Id
                            };
                            cmbGenre.Items.Add(item);
                        }
                    }
                }

                if (cmbGenre.Items.Count > 0)
                    cmbGenre.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки жанров:\n" + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtTitle.Text))
            { MessageBox.Show("Введите название книги.", "Проверка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

            if (string.IsNullOrWhiteSpace(txtAuthor.Text))
            { MessageBox.Show("Введите автора.", "Проверка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

            int year;
            if (!int.TryParse(txtYear.Text, out year) || year < 1 || year > DateTime.Now.Year)
            { MessageBox.Show("Введите корректный год.", "Проверка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

            decimal price;
            string priceText = txtPrice.Text.Replace(",", ".");
            if (!decimal.TryParse(priceText, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out price) || price < 0)
            { MessageBox.Show("Введите корректную цену.", "Проверка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

            if (cmbGenre.SelectedItem == null)
            { MessageBox.Show("Выберите жанр.", "Проверка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

            int genreId = (int)(cmbGenre.SelectedItem as ComboBoxItem).Tag;
            string genreName = (cmbGenre.SelectedItem as ComboBoxItem).Content.ToString();

            try
            {
                using (SqlConnection conn = new SqlConnection(ConnectionString))
                {
                    conn.Open();

                    if (_editBook == null)
                    {
                        string sql = @"INSERT INTO Books (Title, Author, Publisher, YearOfPublication, Price, GenreId)
                                       VALUES (@Title, @Author, @Publisher, @Year, @Price, @GenreId);
                                       SELECT SCOPE_IDENTITY();";

                        using (SqlCommand cmd = new SqlCommand(sql, conn))
                        {
                            cmd.Parameters.AddWithValue("@Title",     txtTitle.Text.Trim());
                            cmd.Parameters.AddWithValue("@Author",    txtAuthor.Text.Trim());
                            cmd.Parameters.AddWithValue("@Publisher", txtPublisher.Text.Trim());
                            cmd.Parameters.AddWithValue("@Year",      year);
                            cmd.Parameters.AddWithValue("@Price",     price);
                            cmd.Parameters.AddWithValue("@GenreId",   genreId);

                            int newId = Convert.ToInt32(cmd.ExecuteScalar());

                            ResultBook = new MainWindow.Book
                            {
                                Id = newId,
                                Title = txtTitle.Text.Trim(),
                                Author = txtAuthor.Text.Trim(),
                                Publisher = txtPublisher.Text.Trim(),
                                YearOfPublication = year,
                                Price = price,
                                GenreId = genreId,
                                Genre = new MainWindow.Genre { Id = genreId, Name = genreName }
                            };
                        }
                    }
                    else
                    {
                        string sql = @"UPDATE Books SET
                                           Title = @Title, Author = @Author,
                                           Publisher = @Publisher, YearOfPublication = @Year,
                                           Price = @Price, GenreId = @GenreId
                                       WHERE Id = @Id";

                        using (SqlCommand cmd = new SqlCommand(sql, conn))
                        {
                            cmd.Parameters.AddWithValue("@Title",     txtTitle.Text.Trim());
                            cmd.Parameters.AddWithValue("@Author",    txtAuthor.Text.Trim());
                            cmd.Parameters.AddWithValue("@Publisher", txtPublisher.Text.Trim());
                            cmd.Parameters.AddWithValue("@Year",      year);
                            cmd.Parameters.AddWithValue("@Price",     price);
                            cmd.Parameters.AddWithValue("@GenreId",   genreId);
                            cmd.Parameters.AddWithValue("@Id",        _editBook.Id);
                            cmd.ExecuteNonQuery();
                        }

                        ResultBook = new MainWindow.Book
                        {
                            Id = _editBook.Id,
                            Title = txtTitle.Text.Trim(),
                            Author = txtAuthor.Text.Trim(),
                            Publisher = txtPublisher.Text.Trim(),
                            YearOfPublication = year,
                            Price = price,
                            GenreId = genreId,
                            Genre = new MainWindow.Genre { Id = genreId, Name = genreName }
                        };
                    }
                }

                DialogResult = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка сохранения:\n" + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
