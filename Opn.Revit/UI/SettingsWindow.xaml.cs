using Opn.Revit.Adapter;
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
using System.Windows.Shapes;

namespace Opn.Revit.UI
{
    /// <summary>
    /// Окно настроек кнопки "Разместить отверстие на пересечение". Только показывает данные и возвращает выбор.
    /// </summary>
    public partial class SettingsWindow : Window
    {
        public SettingsWindow(IList<LinkItem> links) 
        {
            InitializeComponent();
            SectionBox.ItemsSource = FamilyNames.Sections;
            PipeLinBox.ItemsSource = links;
            HostLinBox.ItemsSource = links;
        }
    }
}
