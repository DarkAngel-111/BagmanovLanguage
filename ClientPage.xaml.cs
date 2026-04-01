using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace BagmanovLanguage
{
    /// <summary>
    /// Логика взаимодействия для ClientPage.xaml
    /// </summary>
    public partial class ClientPage : Page
    {
        int CountRecords;
        int CountPage;
        int CurrentPage = 0;
        int NumberElements = 10;

        List<Client> CurrentPageList = new List<Client>();
        List<Client> TableList;
        IEnumerable<Client> allClients; // Все клиенты из БД

        public ClientPage()
        {
            InitializeComponent();

            // Устанавливаем начальный выбор в ComboBox (10)
            if (CBPageSize != null)
                CBPageSize.SelectedIndex = 0;

            // Устанавливаем начальный выбор в ComboBox фильтрации (Все)
            if (ComboFil != null)
                ComboFil.SelectedIndex = 0;

            // Устанавливаем начальный выбор в ComboBox сортировки (нет)
            if (ComboSort != null)
                ComboSort.SelectedIndex = 0;

            this.IsVisibleChanged += Page_IsVisibleChanged;
        }

        private void Page_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (Visibility == Visibility.Visible)
            {
                // Загружаем всех клиентов с PhotoPath из БД
                var context = BagmanovLSEntities.GetContext();
                allClients = context.Client.ToList(); // PhotoPath должен быть в модели Client

                UpdateClients();
            }
        }


        private string CleanPhoneNumber(string phone)
        {
            return phone?.Replace("+", "")
                        .Replace("(", "")
                        .Replace(")", "")
                        .Replace(" ", "")
                        .Replace("-", "")
                        .ToLower() ?? string.Empty;
        }

        private void UpdateClients()
        {
            if (allClients == null) return;

            // Начинаем со всех клиентов
            var filteredClients = allClients.AsEnumerable();

            // 1. ПОИСК по ФИО, email, телефону
            string searchText = TBoxSearch.Text.Trim();
            if (!string.IsNullOrEmpty(searchText))
            {
                string searchLower = searchText.ToLower();
                string searchPhoneClean = CleanPhoneNumber(searchText);

                filteredClients = filteredClients.Where(client =>
                {
                    // Поиск по ФИО (Фамилия, Имя, Отчество)
                    bool matchesLastName = client.LastName?.ToLower().Contains(searchLower) == true;
                    bool matchesFirstName = client.FirstName?.ToLower().Contains(searchLower) == true;
                    bool matchesPatronymic = client.Patronymic?.ToLower().Contains(searchLower) == true;

                    // Поиск по email
                    bool matchesEmail = client.Email?.ToLower().Contains(searchLower) == true;

                    // Поиск по телефону (очищенному от спецсимволов)
                    string phoneClean = CleanPhoneNumber(client.Phone);
                    bool matchesPhone = phoneClean.Contains(searchPhoneClean);

                    return matchesLastName || matchesFirstName || matchesPatronymic ||
                           matchesEmail || matchesPhone;
                });
            }

            // 2. ФИЛЬТРАЦИЯ по полу
            if (ComboFil.SelectedItem != null && ComboFil.SelectedIndex > 0)
            {
                if (ComboFil.SelectedIndex == 1) // Мужской
                {
                    filteredClients = filteredClients.Where(p => p.GenderCode != null &&
                                                                 p.GenderCode.ToLower() == "м");
                }
                else if (ComboFil.SelectedIndex == 2) // Женский
                {
                    filteredClients = filteredClients.Where(p => p.GenderCode != null &&
                                                                 p.GenderCode.ToLower() == "ж");
                }
            }

            // 3. СОРТИРОВКА
            if (ComboSort.SelectedItem != null)
            {
                var selectedSort = (ComboSort.SelectedItem as ComboBoxItem)?.Content.ToString();

                // Сначала материализуем данные в память со всеми вычисляемыми свойствами
                var tempList = filteredClients.ToList();

                // Теперь сортируем уже в памяти
                switch (selectedSort)
                {
                    case "По фамилии от А до Я":
                        tempList = tempList.OrderBy(c => c.FirstName ?? "")
                                         .ToList();
                        break;

                    case "По дате последнего посещения":
                        // Здесь важный момент: LastVizitDate - это string, поэтому нужно 
                        // преобразовывать в DateTime для правильной сортировки
                        tempList = tempList
                            .OrderByDescending(c =>
                            {
                                // Пробуем распарсить дату, если это не "нет"
                                if (c.LastVizitDate != "нет" && DateTime.TryParse(c.LastVizitDate, out DateTime date))
                                    return date;
                                return DateTime.MinValue; // Для записей "нет" ставим минимальную дату
                            })
                            .ToList();
                        break;

                    case "По количеству посещений":
                        tempList = tempList.OrderByDescending(c => c.VisitCount).ToList();
                        break;

                    default: // "нет"
                        tempList = tempList.OrderBy(c => c.ID).ToList();
                        break;
                }

                filteredClients = tempList;
            }

            // Применяем результаты
            TableList = filteredClients.ToList();

            // Перестраиваем текущую страницу
            ChangePage(0, null);
        }

        private void ChangePage(int direction, int? selectedPage)
        {
            if (TableList == null || TableList.Count == 0)
            {
                ClientListView.ItemsSource = null;
                TBCount.Text = "0 из 0";
                UpdatePageNumbers();
                return;
            }

            CurrentPageList.Clear();
            CountRecords = TableList.Count;

            // Расчет количества страниц
            CountPage = (int)Math.Ceiling((double)CountRecords / NumberElements);
            if (CountPage == 0) CountPage = 1;

            // Определяем новую страницу
            if (selectedPage.HasValue && selectedPage >= 0 && selectedPage < CountPage)
            {
                CurrentPage = selectedPage.Value;
            }
            else
            {
                switch (direction)
                {
                    case 1: // Влево (предыдущая)
                        if (CurrentPage > 0) CurrentPage--;
                        break;
                    case 2: // Вправо (следующая)
                        if (CurrentPage < CountPage - 1) CurrentPage++;
                        break;
                }
            }

            // Заполняем текущую страницу
            int startIndex = CurrentPage * NumberElements;
            CurrentPageList = TableList.Skip(startIndex).Take(NumberElements).ToList();

            UpdatePageControls();
        }

        private void UpdatePageControls()
        {
            // Обновляем информацию о странице и записях
            if (CountRecords > 0)
            {
                int startRecord = CurrentPage * NumberElements + 1;
                int endRecord = Math.Min((CurrentPage + 1) * NumberElements, CountRecords);
                TBCount.Text = $"{startRecord}-{endRecord} из {CountRecords}";
            }
            else
            {
                TBCount.Text = "0 из 0";
            }

            // Обновляем состояние кнопок навигации
            LeftDirButton.IsEnabled = CurrentPage > 0;
            RightDirButton.IsEnabled = CurrentPage < CountPage - 1;

            // Обновляем ListView
            ClientListView.ItemsSource = CurrentPageList;
            ClientListView.Items.Refresh();

            // Обновляем номера страниц
            UpdatePageNumbers();
        }

        // Новый метод для создания кнопок с номерами страниц
        // Новый метод для создания кнопок с номерами страниц
        private void UpdatePageNumbers()
        {
            // Очищаем панель с номерами страниц
            PageNumbersPanel.Children.Clear();

            if (CountPage <= 1) return;

            // Определяем, какие страницы показывать (максимум 10 кнопок)
            int startPage = Math.Max(0, CurrentPage - 4);
            int endPage = Math.Min(CountPage - 1, startPage + 9);

            if (endPage - startPage < 9)
            {
                startPage = Math.Max(0, endPage - 9);
            }

            // Создаем кнопки для каждой страницы
            for (int i = startPage; i <= endPage; i++)
            {
                Button pageButton = new Button
                {
                    Content = (i + 1).ToString(),
                    Width = 30,
                    Height = 30,
                    Margin = new Thickness(2),
                    FontSize = 14,
                    Tag = i, // Сохраняем номер страницы (0-based)
                    Background = System.Windows.Media.Brushes.White, // Белый фон
                    BorderBrush = System.Windows.Media.Brushes.LightGray, // Светло-серая граница
                    BorderThickness = new Thickness(1) // Тонкая граница
                };

                // Выделяем текущую страницу (можно оставить синей или тоже сделать белой)
                if (i == CurrentPage)
                {
                    // Вариант 1: Сделать текущую страницу тоже белой
                    // pageButton.Background = System.Windows.Media.Brushes.White;

                    // Вариант 2: Сделать текущую страницу синей (как было)
                    pageButton.Background = System.Windows.Media.Brushes.LightBlue;

                    // Вариант 3: Сделать текущую страницу белой, но с жирным шрифтом
                    // pageButton.FontWeight = FontWeights.Bold;

                    // Вариант 4: Сделать текущую страницу с другой рамкой
                    // pageButton.BorderBrush = System.Windows.Media.Brushes.Blue;
                    // pageButton.BorderThickness = new Thickness(2);

                    pageButton.FontWeight = FontWeights.Bold;
                }

                pageButton.Click += PageButton_Click;
                PageNumbersPanel.Children.Add(pageButton);
            }
        }

        // Обработчик для кнопок страниц
        private void PageButton_Click(object sender, RoutedEventArgs e)
        {
            Button button = sender as Button;
            if (button != null && button.Tag != null)
            {
                int pageNumber = (int)button.Tag;
                ChangePage(0, pageNumber);
            }
        }

        // Обработчики событий
        private void TBoxSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            UpdateClients();
        }

        private void ComboFil_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateClients();
        }

        private void ComboSort_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateClients();
        }

        private void LeftDirButton_Click(object sender, RoutedEventArgs e)
        {
            ChangePage(1, null);
        }

        private void RightDirButton_Click(object sender, RoutedEventArgs e)
        {
            ChangePage(2, null);
        }

        private void CBPageSize_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (CBPageSize.SelectedItem != null)
            {
                ComboBoxItem selectedItem = CBPageSize.SelectedItem as ComboBoxItem;
                if (selectedItem != null)
                {
                    string content = selectedItem.Content.ToString();

                    // Обработка значения "Все"
                    if (content == "Все")
                    {
                        if (TableList != null)
                            NumberElements = TableList.Count;
                    }
                    else if (int.TryParse(content, out int newSize))
                    {
                        NumberElements = newSize;
                    }

                    CurrentPage = 0;

                    if (TableList != null)
                    {
                        // Пересчитываем количество страниц
                        CountPage = (int)Math.Ceiling((double)CountRecords / NumberElements);
                        if (CountPage == 0) CountPage = 1;

                        UpdatePageControls();
                    }
                }
            }
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Button button = sender as Button;
                if (button != null)
                {
                    Client selectedClient = button.DataContext as Client;

                    if (selectedClient != null)
                    {
                        var context = BagmanovLSEntities.GetContext();

                        // Проверяем наличие посещений
                        int visitsCount = context.ClientService.Count(cs => cs.ClientID == selectedClient.ID);

                        if (visitsCount > 0)
                        {
                            string visitWord = GetVisitWord(visitsCount);
                            MessageBox.Show(
                                $"Невозможно удалить клиента {selectedClient.LastName} {selectedClient.FirstName} {selectedClient.Patronymic},\n" +
                                $"так как у него есть информация о посещениях ({visitsCount} {visitWord})",
                                "Удаление запрещено",
                                MessageBoxButton.OK,
                                MessageBoxImage.Warning);
                            return;
                        }

                        MessageBoxResult result = MessageBox.Show(
                            $"Вы действительно хотите удалить клиента {selectedClient.LastName} {selectedClient.FirstName} {selectedClient.Patronymic}?",
                            "Подтверждение удаления",
                            MessageBoxButton.YesNo,
                            MessageBoxImage.Question);

                        if (result == MessageBoxResult.Yes)
                        {
                            context.Client.Remove(selectedClient);
                            context.SaveChanges();

                            // Обновляем allClients после удаления
                            allClients = BagmanovLSEntities.GetContext().Client.ToList();
                            UpdateClients();

                            MessageBox.Show("Клиент успешно удален", "Успех",
                                MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при удалении: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private string GetVisitWord(int count)
        {
            if (count % 10 == 1 && count % 100 != 11)
                return "посещение";
            else if (count % 10 >= 2 && count % 10 <= 4 && (count % 100 < 10 || count % 100 >= 20))
                return "посещения";
            else
                return "посещений";
        }

        private void AddClient_Click(object sender, RoutedEventArgs e)
        {
            Manager.MainFrame.Navigate(new AddClient(null));
        }

        private void EditBtn_Click(object sender, RoutedEventArgs e)
        {
            Manager.MainFrame.Navigate(new AddClient((sender as Button).DataContext as Client));
        }
    }
}