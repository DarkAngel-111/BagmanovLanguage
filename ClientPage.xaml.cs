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
        List<Client> TableList = new List<Client>();
        public ClientPage()
        {
            InitializeComponent();
            var currentClient = BagmanovLSEntities.GetContext().Client.ToList();
            ClientListView.ItemsSource = currentClient;
        }

        private void LoadData()
        {
            // Загружаем все данные один раз
            TableList = BagmanovLSEntities.GetContext().Client.ToList();
            CountRecords = TableList.Count;
            CountPage = (int)Math.Ceiling((double)CountRecords / NumberElements);

            // Показываем первую страницу
            ChangePage(0, 0);
        }
        private void ChangePage(int direction, int? selectedPage)
        {
            CurrentPageList.Clear();
            CountRecords = TableList.Count;
            CountPage = (int)Math.Ceiling((double)CountRecords / NumberElements); // Упрощённый расчёт количества страниц

            // Определяем новую страницу
            if (selectedPage.HasValue && selectedPage >= 0 && selectedPage < CountPage)
            {
                CurrentPage = selectedPage.Value;
            }
            else
            {
                switch (direction)
                {
                    case 1 when CurrentPage > 0: CurrentPage--; break;
                    case 2 when CurrentPage < CountPage - 1: CurrentPage++; break;
                }
            }

            // Заполняем текущую страницу
            int startIndex = CurrentPage * NumberElements;
            int endIndex = Math.Min(startIndex + NumberElements, CountRecords);
            CurrentPageList = TableList.Skip(startIndex).Take(10).ToList();

        }

        private void LeftDirButton_Click(object sender, RoutedEventArgs e)
        {
            ChangePage(0, 0);
        }

        private void RightDirButton_Click(object sender, RoutedEventArgs e)
        {
            ChangePage(0, 0);
        }
    }
}
