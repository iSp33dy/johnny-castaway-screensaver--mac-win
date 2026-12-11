using System.Windows;
using System.Windows.Controls;

namespace JohnnyCastaway
{
    public partial class SettingsWindow : Window
    {
        private readonly SaverConfig _config;

        public SettingsWindow()
        {
            InitializeComponent();
            _config = SaverConfig.Load();
            LoadIntoUi(_config);
            SaveButton.Click += (_, __) => { SaveFromUi(); Close(); };
            CancelButton.Click += (_, __) => Close();
        }

        private void LoadIntoUi(SaverConfig cfg)
        {
            SelectTag(TimeCombo, cfg.timeMode);
            SelectTag(HolidayCombo, cfg.holiday);
            SoundCheck.IsChecked = cfg.sound;
            ClockCheck.IsChecked = cfg.clock;
            CloudsCheck.IsChecked = cfg.clouds;
            WavesCheck.IsChecked = cfg.waves;
        }

        private static void SelectTag(ComboBox combo, string tag)
        {
            foreach (ComboBoxItem item in combo.Items)
            {
                if ((string)item.Tag == tag) { combo.SelectedItem = item; return; }
            }
            combo.SelectedIndex = 0;
        }

        private static string SelectedTag(ComboBox combo)
        {
            if (combo.SelectedItem is ComboBoxItem item) return (string)item.Tag;
            return "";
        }

        private void SaveFromUi()
        {
            _config.timeMode = SelectedTag(TimeCombo);
            _config.holiday = SelectedTag(HolidayCombo);
            _config.sound = SoundCheck.IsChecked == true;
            _config.clock = ClockCheck.IsChecked == true;
            _config.clouds = CloudsCheck.IsChecked == true;
            _config.waves = WavesCheck.IsChecked == true;
            _config.Save();
        }
    }
}
