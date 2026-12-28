using Opn.Revit.Adapter;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using Opn.Core;

namespace Opn.Revit.UI
{
    /// <summary>
    /// Окно настроек кнопки "Разместить отверстие на пересечение". 
    /// Только показывает данные и возвращает выбор.
    /// </summary>
    public partial class SettingsWindow : Window
    {
        public SettingsWindow(IList<LinkItem> links)
        {
            InitializeComponent();
            SectionBox.ItemsSource = FamilyNames.Sections;
            MepLinkBox.ItemsSource = links;
            HostLinkBox.ItemsSource = links;
            Restore(links);
        }

        private void Restore(IList<LinkItem> links)
        {
            Dictionary<string, string> saved = SettingsStore.Load();
            string value;

            if (saved.TryGetValue("section", out value))
            {
                SectionBox.SelectedItem = value;
            }
            if (saved.TryGetValue("host", out value) && value == HostKind.Floor.ToString())
            {
                FloorRadio.IsChecked = true;
            }
            if (saved.TryGetValue("round", out value) && value == bool.FalseString)
            {
                RectRadio.IsChecked = true;
            }
            if (saved.TryGetValue("offset", out value))
            {
                OffsetBox.Text = value;
            }

             //Линк, которого нет в текущей модели, оставляем невыбранным.
             foreach (LinkItem link in links)
            {
                if (saved.TryGetValue("mepLink", out value) && value == link.Id.ToString())
                {
                    MepLinkBox.SelectedItem = link;
                }
                if (saved.TryGetValue("hostLink", out value) && value == link.Id.ToString())
                {
                    HostLinkBox.SelectedItem = link;
                }
            }
        }

        public string Section { get; private set; }

        public HostKind HostKind { get; private set; }

        public bool IsRoundHole { get; private set; }

        public int MepLinkId { get; private set; }

        public int HostLinkId { get; private set; }

        public double OffsetMm { get; private set; }

        private void Next_Click(object sender, RoutedEventArgs e)
        {
            var mepLink = MepLinkBox.SelectedItem as LinkItem;
            var hostLink = HostLinkBox.SelectedItem as LinkItem;

            if (SectionBox.SelectedItem == null)
            {
                ErrorText.Text = "Выберите раздел.";
                return;
            }

            if (mepLink == null || hostLink == null)
            {
                ErrorText.Text = "Выберите оба линка.";
                return;
            }
            if (mepLink.Id == hostLink.Id)
            {
                ErrorText.Text = "Линк инженерной модели и линк АР/КР должны быть разными";
                return;
            }

            double offset;
            string text = (OffsetBox.Text ?? string.Empty).Trim().Replace(',','.');
            if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out offset) || offset < 0)
            {
                ErrorText.Text = "Отступ: число не меньше 0, в миллиметрах.";
                return;
            }

            Section = (string)SectionBox.SelectedItem;
            HostKind = FloorRadio.IsChecked == true ? HostKind.Floor : HostKind.Wall;
            IsRoundHole = RoundRadio.IsChecked == true;
            MepLinkId = mepLink.Id;
            HostLinkId = hostLink.Id;
            OffsetMm = offset;

            SettingsStore.Save(new Dictionary<string, string>
            {
                { "section", Section },
                { "host", HostKind.ToString()  },
                { "round", IsRoundHole.ToString() },
                { "offset", text },
                { "mepLink", MepLinkId.ToString() },
                { "hostLink", HostLinkId.ToString() }
            });
            DialogResult = true;
        }
    }
}
