using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.ComponentModel.Composition;
using System.ComponentModel.Composition.Hosting;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using Path = System.IO.Path;
using ProtocolAggregator;
using MolexUtility;

namespace UIRealTimeStatus
{
    /// <summary>
    /// Interaction logic for RealTimeStatus.xaml
    /// </summary>
    [Export(typeof(UserControl))]
    [ExportMetadata("name", "UIRealTimeStatus")]
    public partial class RealTimeStatus : UserControl
    {
        /// <summary>
        /// 将触发者容器注入
        /// </summary>
        [Import(typeof(IEventAggregator))]
        public IEventAggregator EventAggregator { get; set; }

        public ObservableCollection<RealtimeStatusInfo> AllStatus { get; set; }

        private bool statusUpdateRegistered;

        public RealTimeStatus()
        {
            InitializeComponent();
            AllStatus = new ObservableCollection<RealtimeStatusInfo>();
           
            listStatus.ItemsSource = AllStatus;
            popupListStatus.ItemsSource = AllStatus;
        }

        private void Compose()
        {
            var catalog = new DirectoryCatalog(Environment.CurrentDirectory + "\\module");
            CompositionContainer container = new CompositionContainer(catalog);
            container.ComposeParts(this);
        }

        /// <summary>
        /// 与插件通信，将传进的模板信息进行显示
        /// </summary>
        private void StatusUpdateRegister()
        {
            if (statusUpdateRegistered)
                return;

            EventAggregator.GetEvent<EventRealTimeStatus>().Subscribe
                (
                    info =>
                    {
                        UpdateStatus(info);
                    }
                );
            statusUpdateRegistered = true;
        }

        public void UpdateStatus(RealtimeStatusInfo status)
        {
            status.Index = AllStatus.Count;
            AllStatus.Insert(0, status);
            listStatus.SelectedIndex = 0;
            popupListStatus.SelectedIndex = 0;
            WritePanelLog(status);
        }

        private static IEnumerable<string> GetPanelLogDirectoryCandidates()
        {
            yield return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Log");
            yield return Path.Combine(Environment.CurrentDirectory, "Log");
            yield return Path.Combine(Path.GetTempPath(), "OCITestSystem", "Log");
        }

        private static void WritePanelLog(RealtimeStatusInfo status)
        {
            string fileName = "logpanel-" + DateTime.Now.ToString("yyyy-MM-dd") + ".log";
            string content = string.Format("[Index={0}] [Type={1}] {2}", status.Index, status.Type, status.Status ?? "");
            foreach (string logDir in GetPanelLogDirectoryCandidates())
            {
                try
                {
                    Directory.CreateDirectory(logDir);
                    if (CommonFunction.WriteLog(content, Path.Combine(logDir, fileName)) == 0)
                        return;
                }
                catch
                {
                }
            }
        }

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            bool popupMode = string.Equals(Tag as string, "PopupExpander", StringComparison.OrdinalIgnoreCase);
            legacyStatusView.Visibility = popupMode ? Visibility.Collapsed : Visibility.Visible;
            diagnosticStatusExpander.Visibility = popupMode ? Visibility.Visible : Visibility.Collapsed;

            Compose();
            StatusUpdateRegister();
        }

        private void DiagnosticStatusExpander_Expanded(object sender, RoutedEventArgs e)
        {
            statusPopup.PlacementTarget = diagnosticStatusExpander;
            statusPopupBorder.Width = diagnosticStatusExpander.ActualWidth;
            statusPopup.IsOpen = true;
        }

        private void DiagnosticStatusExpander_Collapsed(object sender, RoutedEventArgs e)
        {
            statusPopup.IsOpen = false;
        }

        private void DiagnosticStatusExpander_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (!statusPopup.IsOpen)
                return;

            statusPopup.IsOpen = false;
            diagnosticStatusExpander.IsExpanded = false;
            e.Handled = true;
        }

        private void DiagnosticStatusExpander_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (statusPopupBorder != null && e.NewSize.Width > 0)
                statusPopupBorder.Width = e.NewSize.Width;
        }

        private void StatusPopup_Closed(object sender, EventArgs e)
        {
            diagnosticStatusExpander.IsExpanded = false;
        }
    }

    public sealed class BackgroundConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            /*if (type == StatusType.Normal)
            {
                return Brushes.LightBlue;
            }
            else if (type == StatusType.Warning)
            {
                return Brushes.Beige;
            }
            else if (type == StatusType.Error)
            {
                return Brushes.Red;
            }
            else*/
                return Brushes.LightBlue;

        }
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return null;
        }
    }
}
