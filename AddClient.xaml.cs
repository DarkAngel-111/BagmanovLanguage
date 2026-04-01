using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.IO;
using System.Text.RegularExpressions;
using System.Net.Mail;

namespace BagmanovLanguage
{
    /// <summary>
    /// Логика взаимодействия для AddClient.xaml
    /// </summary>
    public partial class AddClient : Page
    {
        private Client _currentClient = new Client();
        private bool _isEditingMode = false;
        private string _photoPath = null;

        public AddClient(Client selectedClient)
        {
            InitializeComponent();

            if (selectedClient != null)
            {
                _currentClient = selectedClient;
                _isEditingMode = true;
                Title = "Редактирование клиента";
            }
            else
            {
                Title = "Добавление нового клиента";
                _isEditingMode = false;
            }

            DataContext = _currentClient;
            UpdateUI();
            LoadClientPhoto();
            InitializeGenderSelection();
            UpdateIDVisibility(); // Обновляем видимость ID
        }

        private void UpdateIDVisibility()
        {
            if (_isEditingMode)
            {
                IDTextBox.Visibility = Visibility.Visible;
                IDLabel.Visibility = Visibility.Visible;
            }
            else
            {
                IDTextBox.Visibility = Visibility.Collapsed;
                IDLabel.Visibility = Visibility.Collapsed;
            }
        }


        private void UpdateUI()
        {
            if (_isEditingMode)
            {
                EditBtn.Content = "Изменить фото";
                SaveBtn.Content = "Сохранить изменения";
            }
            else
            {
                EditBtn.Content = "Добавить фото";
                SaveBtn.Content = "Добавить клиента";
            }
        }

        private void LoadClientPhoto()
        {
            try
            {
                // Если это новый клиент и фото ещё не выбрано
                if (!_isEditingMode && string.IsNullOrEmpty(_photoPath))
                {
                    ClientPhoto.Source = null;
                    return;
                }

                string photoPathToLoad = _isEditingMode
                    ? _currentClient.PhotoPath
                    : _photoPath;

                if (string.IsNullOrEmpty(photoPathToLoad))
                {
                    ClientPhoto.Source = null;
                    return;
                }

                // Получаем полный путь относительно исполняемого файла
                string fullPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, photoPathToLoad);

                if (!File.Exists(fullPath))
                {
                    MessageBox.Show($"Файл не найден: {fullPath}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    ClientPhoto.Source = null;
                    return;
                }

                BitmapImage bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.UriSource = new Uri(fullPath, UriKind.Absolute);
                bitmap.EndInit();

                ClientPhoto.Source = bitmap;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки фото: {ex.Message}\nПуть: {_currentClient.PhotoPath}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }


        private void EditBtn_Click(object sender, RoutedEventArgs e)
        {
            OpenPhotoDialog();
        }

        private void OpenPhotoDialog()
        {
            var openFileDialog = new Microsoft.Win32.OpenFileDialog
            {
                Title = "Выберите фото клиента",
                Filter = "Изображения (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp|Все файлы (*.*)|*.*",
                CheckFileExists = true
            };

            bool? result = openFileDialog.ShowDialog();

            if (result == true)
            {
                try
                {
                    string sourcePath = openFileDialog.FileName;
                    string fileName = System.IO.Path.GetFileName(sourcePath);

                    // Сохраняем относительно папки приложения
                    string relativePath = System.IO.Path.Combine("Клиенты", fileName);
                    string targetPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, relativePath);

                    string targetDirectory = System.IO.Path.GetDirectoryName(targetPath);
                    if (!Directory.Exists(targetDirectory))
                        Directory.CreateDirectory(targetDirectory);

                    File.Copy(sourcePath, targetPath, true);

                    _photoPath = relativePath; // Сохраняем относительный путь

                    LoadClientPhoto(); // Обновляем отображение фото после загрузки

                    MessageBox.Show("Фото успешно загружено", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при загрузке фото: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }


        private bool IsValidEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return false;

            // Запрещаем русские буквы
            if (Regex.IsMatch(email, @"[а-яА-ЯёЁ]"))
                return false;

            try
            {
                // Базовая проверка через MailAddress
                var addr = new System.Net.Mail.MailAddress(email);
                if (addr.Address != email)
                    return false;

                // Дополнительная проверка через регулярное выражение
                string pattern = @"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$";
                return Regex.IsMatch(email, pattern);
            }
            catch
            {
                return false;
            }
        }



        private bool IsValidPhone(string phone)
        {
            if (string.IsNullOrWhiteSpace(phone))
                return false;

            // Убираем пробелы, скобки, дефисы, плюсы
            string cleaned = System.Text.RegularExpressions.Regex.Replace(phone, @"[\s\-\(\)\+]", "");

            // Проверяем, что остались только цифры
            if (!System.Text.RegularExpressions.Regex.IsMatch(cleaned, @"^\d+$"))
                return false;

            // Длина номера — от 10 до 15 цифр (международные номера)
            return cleaned.Length >= 10 && cleaned.Length <= 15;
        }

        private void ShowValidationErrors(List<string> errors)
        {
            if (errors.Count == 0)
                return;

            string errorMessage = "Исправьте ошибки:\n" + string.Join("\n", errors);
            MessageBox.Show(errorMessage, "Ошибка ввода",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }


        private void SaveBtn_Click(object sender, RoutedEventArgs e)
        {
            List<string> validationErrors = new List<string>();

            // Проверка обязательных полей на пустоту
            if (string.IsNullOrWhiteSpace(_currentClient.FirstName))
                validationErrors.Add("Фамилия не может быть пустой");

            if (string.IsNullOrWhiteSpace(_currentClient.LastName))
                validationErrors.Add("Имя не может быть пустым");

            if (string.IsNullOrWhiteSpace(_currentClient.Patronymic))
                validationErrors.Add("Отчество не может быть пустым");

            // Проверка длины полей ФИО (не более 50 символов)
            if (!string.IsNullOrWhiteSpace(_currentClient.FirstName) && _currentClient.FirstName.Length > 50)
                validationErrors.Add("Фамилия не может содержать более 50 символов");

            if (!string.IsNullOrWhiteSpace(_currentClient.LastName) && _currentClient.LastName.Length > 50)
                validationErrors.Add("Имя не может содержать более 50 символов");

            if (!string.IsNullOrWhiteSpace(_currentClient.Patronymic) && _currentClient.Patronymic.Length > 50)
                validationErrors.Add("Отчество не может содержать более 50 символов");

            // Проверка допустимых символов в ФИО (только буквы, пробелы и дефисы)
            if (!string.IsNullOrWhiteSpace(_currentClient.FirstName) && !IsValidName(_currentClient.FirstName))
                validationErrors.Add("Фамилия может содержать только буквы, пробелы и дефисы");

            if (!string.IsNullOrWhiteSpace(_currentClient.LastName) && !IsValidName(_currentClient.LastName))
                validationErrors.Add("Имя может содержать только буквы, пробелы и дефисы");

            if (!string.IsNullOrWhiteSpace(_currentClient.Patronymic) && !IsValidName(_currentClient.Patronymic))
                validationErrors.Add("Отчество может содержать только буквы, пробелы и дефисы");

            // Проверка пола
            if (string.IsNullOrEmpty(_currentClient.GenderCode))
                validationErrors.Add("Необходимо выбрать пол клиента");

            // Проверка email
            if (!IsValidEmail(_currentClient.Email))
                validationErrors.Add("Некорректный email-адрес. Должен содержать @ и домен (например, .com, .net). Русские буквы запрещены");

            // Проверка телефона
            if (!IsValidPhone(_currentClient.Phone))
                validationErrors.Add("Некорректный номер телефона(должно быть 10–15 цифр). Запрещены буквы в номере телефона");

            // Если есть ошибки — показываем и прерываем сохранение
            if (validationErrors.Count > 0)
            {
                ShowValidationErrors(validationErrors);
                return;
            }

            // Если валидация пройдена — продолжаем сохранение
            try
            {
                var context = BagmanovLSEntities.GetContext();

                if (_photoPath != null)
                {
                    _currentClient.PhotoPath = _photoPath;
                }

                if (_isEditingMode)
                {
                    context.Entry(_currentClient).State = System.Data.Entity.EntityState.Modified;
                    MessageBox.Show("Данные клиента успешно обновлены", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    context.Client.Add(_currentClient);
                    MessageBox.Show("Новый клиент успешно добавлен", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }

                context.SaveChanges();
                Manager.MainFrame.GoBack();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }



        private void GenderRadioButton_Checked(object sender, RoutedEventArgs e)
        {
            RadioButton selectedButton = sender as RadioButton;

            if (selectedButton != null)
            {
                if (selectedButton == MaleRadioButton)
                {
                    _currentClient.GenderCode = "м";
                    UpdateGenderUI("Мужской");
                }
                else if (selectedButton == FemaleRadioButton)
                {
                    _currentClient.GenderCode = "ж";
                    UpdateGenderUI("Женский");
                }
            }
        }

        private void UpdateGenderUI(string genderText)  
        {
            SelectedGenderText.Text = genderText;

            // Визуальная обратная связь — подсвечиваем выбранный вариант
            MaleRadioButton.Foreground = genderText == "Мужской" ? Brushes.DarkBlue : Brushes.Black;
            FemaleRadioButton.Foreground = genderText == "Женский" ? Brushes.DarkBlue : Brushes.Black;
        }

        private void InitializeGenderSelection()
        {
            if (!string.IsNullOrEmpty(_currentClient.GenderCode))
            {
                switch (_currentClient.GenderCode)
                {
                    case "м":
                        MaleRadioButton.IsChecked = true;
                        UpdateGenderUI("Мужской");
                        break;
                    case "ж":
                        FemaleRadioButton.IsChecked = true;
                        UpdateGenderUI("Женский");
                        break;
                    default:
                        UpdateGenderUI("Не выбран");
                        break;
                }
            }
            else
            {
                UpdateGenderUI("Не выбран");
            }
        }

        /// <summary>
        /// Проверяет, что строка содержит только допустимые символы для ФИО:
        /// - буквы (кириллица и латиница)
        /// - пробелы
        /// - дефисы
        /// </summary>
        private bool IsValidName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return false;

            // Регулярное выражение: только буквы (кириллица/латиница), пробелы и дефисы
            string pattern = @"^[a-zA-Zа-яА-ЯёЁ\s\-]+$";
            return Regex.IsMatch(name, pattern);
        }


    }
}
