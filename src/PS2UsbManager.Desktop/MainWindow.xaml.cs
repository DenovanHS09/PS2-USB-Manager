using Microsoft.Win32;
using PS2UsbManager.Core;
using System;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Threading.Tasks;
using WinForms = System.Windows.Forms;

namespace PS2UsbManager.Desktop
{
    public partial class MainWindow : Window
    {
        private Iso9660FileSystem _fileSystem;
        private string _currentDirectory = String.Empty;
        private string _imagePath;\n        private OplDiagnosticReport _lastOplReport;

        public MainWindow()
        {
            InitializeComponent();
            RefreshDrives();
            _ = RefreshPhysicalUsbAsync();
        }

        private void OpenIso_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog { Filter = "Imágenes ISO (*.iso)|*.iso|Todos (*.*)|*.*", CheckFileExists = true };
            if (dialog.ShowDialog() != true) return;
            try
            {
                var info = new Iso9660Reader().Inspect(dialog.FileName);
                _fileSystem = new Iso9660FileSystem(dialog.FileName);
                _imagePath = dialog.FileName;
                _currentDirectory = String.Empty;
                LoadDirectory();
                StatusText.Text = "ISO válida · " + info.GameId + " · " + (info.IsoLength / 1048576d).ToString("N2") + " MiB · " + info.VolumeLabel;
            }
            catch (Exception ex)
            {
                _fileSystem = null;
                EntriesList.ItemsSource = null;
                PathText.Text = "No se pudo abrir la ISO";
                StatusText.Text = ex.Message;
                MessageBox.Show(this, ex.Message, "Error al analizar ISO", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void LoadDirectory()
        {
            EntriesList.ItemsSource = _fileSystem.ListDirectory(_currentDirectory);
            PathText.Text = Path.GetFileName(_imagePath) + "  /  " + (_currentDirectory.Length == 0 ? " [raíz]" : _currentDirectory);
            UpButton.IsEnabled = _currentDirectory.Length > 0;
            ExtractButton.IsEnabled = false;
        }

        private void EntriesList_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            var selected = EntriesList.SelectedItem as IsoDirectoryEntry;
            ExtractButton.IsEnabled = selected != null && !selected.IsDirectory;
        }

        private void EntriesList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var entry = EntriesList.SelectedItem as IsoDirectoryEntry;
            if (entry == null) return;
            if (entry.IsDirectory)
            {
                _currentDirectory = entry.RelativePath;
                try { LoadDirectory(); }
                catch (Exception ex) { MessageBox.Show(this, ex.Message, "Error de directorio", MessageBoxButton.OK, MessageBoxImage.Warning); }
            }
            else ExtractButton.IsEnabled = true;
        }

        private void Up_Click(object sender, RoutedEventArgs e)
        {
            if (String.IsNullOrEmpty(_currentDirectory)) return;
            int separator = _currentDirectory.LastIndexOf('/');
            _currentDirectory = separator < 0 ? String.Empty : _currentDirectory.Substring(0, separator);
            LoadDirectory();
        }

        private void Extract_Click(object sender, RoutedEventArgs e)
        {
            var entry = EntriesList.SelectedItem as IsoDirectoryEntry;
            if (entry == null || entry.IsDirectory) return;
            var dialog = new SaveFileDialog { FileName = entry.Name, OverwritePrompt = true };
            if (dialog.ShowDialog() != true) return;
            try
            {
                _fileSystem.ExtractFile(entry, dialog.FileName);
                StatusText.Text = "Extraído correctamente: " + dialog.FileName;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Error de extracción", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }


        private void BrowseOplRoot_Click(object sender, RoutedEventArgs e)
        {
            using (var dialog = new WinForms.FolderBrowserDialog())
            {
                dialog.Description = "Selecciona la raíz de la unidad USB o de la carpeta OPL";
                dialog.ShowNewFolderButton = false;
                if (dialog.ShowDialog() == WinForms.DialogResult.OK)
                    OplRootText.Text = dialog.SelectedPath;
            }
        }

        private async void InspectOpl_Click(object sender, RoutedEventArgs e)
        {
            string root = OplRootText.Text;
            if (String.IsNullOrWhiteSpace(root))
            {
                MessageBox.Show(this, "Selecciona primero la raíz de la unidad o carpeta OPL.", "Diagnóstico OPL", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            _lastOplReport = null;\n            ExportOplReportButton.IsEnabled = false;\n            OplSummaryText.Text = "Analizando estructura OPL…";
            OplDiagnosticList.ItemsSource = null;
            try
            {
                OplDiagnosticReport report = await Task.Run(() => new OplUsbLayoutInspector().Inspect(root));
                _lastOplReport = report;\n                ExportOplReportButton.IsEnabled = true;\n                OplDiagnosticList.ItemsSource = report.Items;
                OplSummaryText.Text = report.Summary + " · Solo lectura.";
                StatusText.Text = "Diagnóstico OPL completado. No se modificó ningún archivo.";
            }
            catch (Exception ex)
            {
                OplSummaryText.Text = "No se pudo completar el diagnóstico: " + ex.Message;
                StatusText.Text = "Diagnóstico OPL fallido. No se modificó ningún archivo.";
            }
        }

        private void ExportOplReport_Click(object sender, RoutedEventArgs e)\n        {\n            if (_lastOplReport == null) return;\n            var dialog = new SaveFileDialog { FileName = "diagnostico-opl.csv", Filter = "Informe CSV (*.csv)|*.csv", DefaultExt = ".csv", AddExtension = true, OverwritePrompt = true };\n            if (dialog.ShowDialog() != true) return;\n            try\n            {\n                File.WriteAllText(dialog.FileName, OplDiagnosticReportExporter.ToCsv(_lastOplReport), new System.Text.UTF8Encoding(true));\n                StatusText.Text = "Informe CSV guardado: " + dialog.FileName;\n            }\n            catch (Exception ex)\n            {\n                MessageBox.Show(this, ex.Message, "Error al exportar informe", MessageBoxButton.OK, MessageBoxImage.Warning);\n            }\n        }\n\n        private void RefreshDrives_Click(object sender, RoutedEventArgs e) { RefreshDrives(); }
        private async void RefreshPhysicalUsb_Click(object sender, RoutedEventArgs e)
        {
            await RefreshPhysicalUsbAsync();
        }

        private async Task RefreshPhysicalUsbAsync()
        {
            StatusText.Text = "Consultando dispositivos USB…";
            try
            {
                var devices = await Task.Run(() => new PhysicalUsbDeviceScanner().Scan());
                PhysicalUsbList.ItemsSource = devices;
                StatusText.Text = "Inventario físico USB completado. Consulta WMI de solo lectura; no se modificó ningún dispositivo.";
            }
            catch (Exception ex)
            {
                StatusText.Text = "No se pudo consultar el inventario físico USB: " + ex.Message;
            }
        }

        private void RefreshDrives()
        {
            try
            {
                DriveList.ItemsSource = new RemovableDriveScanner().Scan();
                StatusText.Text = "Inspección completada. No se ha escrito ni cambiado nada en las unidades.";
            }
            catch (Exception ex)
            {
                StatusText.Text = "No se pudieron inspeccionar las unidades: " + ex.Message;
            }
        }
    }
}
