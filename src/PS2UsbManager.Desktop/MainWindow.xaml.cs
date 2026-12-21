using Microsoft.Win32;
using PS2UsbManager.Core;
using System;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;
using WinForms = System.Windows.Forms;

namespace PS2UsbManager.Desktop
{
    public partial class MainWindow : Window
    {
        private Iso9660FileSystem _fileSystem;
        private string _currentDirectory = String.Empty;
        private string _imagePath;
        private OplDiagnosticReport _lastOplReport;
        private IList<GameLibraryEntry> _gameLibrary = new List<GameLibraryEntry>();
        private void BrowsePreflightIso_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog { Filter = "Imágenes ISO (*.iso)|*.iso", CheckFileExists = true };
            if (dialog.ShowDialog() == true) PreflightIsoText.Text = dialog.FileName;
        }

        private void BrowsePreflightTarget_Click(object sender, RoutedEventArgs e)
        {
            using (var dialog = new WinForms.FolderBrowserDialog())
            {
                dialog.Description = "Selecciona una carpeta existente en la unidad de destino";
                dialog.ShowNewFolderButton = false;
                if (dialog.ShowDialog() == WinForms.DialogResult.OK) PreflightTargetText.Text = dialog.SelectedPath;
            }
        }

        private async void RunPreflight_Click(object sender, RoutedEventArgs e)
        {
            PreflightSummaryText.Text = "Comprobando ISO y destino…";
            PreflightChecksList.ItemsSource = null;
            try
            {
                var result = await Task.Run(() => new OplInstallPreflight().Check(PreflightIsoText.Text, PreflightTargetText.Text));
                PreflightChecksList.ItemsSource = result.Checks;
                PreflightSummaryText.Text = result.Summary;
                StatusText.Text = "Comprobación previa terminada. No se escribió ningún archivo ni se modificó la unidad.";
            }
            catch (Exception ex)
            {
                PreflightSummaryText.Text = "No se pudo comprobar: " + ex.Message;
                StatusText.Text = "Comprobación previa fallida; no se modificó ningún archivo.";
            }
        }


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


        private void BrowseLibrary_Click(object sender, RoutedEventArgs e)
        {
            using (var dialog = new WinForms.FolderBrowserDialog())
            {
                dialog.Description = "Selecciona la raíz de la biblioteca OPL";
                dialog.ShowNewFolderButton = false;
                if (dialog.ShowDialog() == WinForms.DialogResult.OK) LibraryRootText.Text = dialog.SelectedPath;
            }
        }

        private async void ScanLibrary_Click(object sender, RoutedEventArgs e)
        {
            string root = LibraryRootText.Text;
            if (String.IsNullOrWhiteSpace(root))
            {
                MessageBox.Show(this, "Selecciona la raíz de la biblioteca OPL.", "Biblioteca de juegos", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            LibrarySummaryText.Text = "Leyendo imágenes ISO…";
            try
            {
                var items = await Task.Run(() => new GameLibraryCatalog().Scan(root));
                _gameLibrary = items;
                ApplyLibraryFilter();
                StatusText.Text = "Catálogo actualizado. Se inspeccionaron ISO sin modificar los archivos originales.";
            }
            catch (Exception ex)
            {
                LibrarySummaryText.Text = "No se pudo leer la biblioteca: " + ex.Message;
                StatusText.Text = "Error al actualizar el catálogo.";
            }
        }

        private void LibrarySearch_Changed(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            if (GameLibraryList != null) ApplyLibraryFilter();
        }

        private void LibraryFilter_Changed(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (GameLibraryList != null) ApplyLibraryFilter();
        }

        private void ApplyLibraryFilter()
        {
            string folder = (LibraryFolderFilter.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content as string ?? "Todas";
            string status = (LibraryStatusFilter.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content as string ?? "Todos";
            var filtered = new GameLibraryCatalog().Filter(_gameLibrary, LibrarySearchText.Text, folder, status);
            GameLibraryList.ItemsSource = filtered;
            LibrarySummaryText.Text = String.Format("Juegos/ISO encontrados: {0} · Mostrados: {1} · Errores: {2} · Duplicados: {3}", _gameLibrary.Count, filtered.Count, _gameLibrary.Count(x => x.Status.StartsWith("No validada", StringComparison.Ordinal)), _gameLibrary.Count(x => x.Status.IndexOf("repetido", StringComparison.OrdinalIgnoreCase) >= 0));
        }

        private void ExportLibrary_Click(object sender, RoutedEventArgs e)
        {
            if (_gameLibrary.Count == 0) return;
            var dialog = new SaveFileDialog { FileName = "biblioteca-juegos.csv", Filter = "Informe CSV (*.csv)|*.csv", DefaultExt = ".csv", AddExtension = true, OverwritePrompt = true };
            if (dialog.ShowDialog() != true) return;
            try
            {
                File.WriteAllText(dialog.FileName, GameLibraryCsvExporter.ToCsv(_gameLibrary), new System.Text.UTF8Encoding(true));
                StatusText.Text = "Catálogo CSV guardado: " + dialog.FileName;
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "Error al exportar catálogo", MessageBoxButton.OK, MessageBoxImage.Warning); }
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

            _lastOplReport = null;
            ExportOplReportButton.IsEnabled = false;
            OplSummaryText.Text = "Analizando estructura OPL…";
            OplDiagnosticList.ItemsSource = null;
            try
            {
                OplDiagnosticReport report = await Task.Run(() => new OplUsbLayoutInspector().Inspect(root));
                _lastOplReport = report;
                ExportOplReportButton.IsEnabled = true;
                OplDiagnosticList.ItemsSource = report.Items;
                OplSummaryText.Text = report.Summary + " · Solo lectura.";
                StatusText.Text = "Diagnóstico OPL completado. No se modificó ningún archivo.";
            }
            catch (Exception ex)
            {
                OplSummaryText.Text = "No se pudo completar el diagnóstico: " + ex.Message;
                StatusText.Text = "Diagnóstico OPL fallido. No se modificó ningún archivo.";
            }
        }

        private void ExportOplReport_Click(object sender, RoutedEventArgs e)
        {
            if (_lastOplReport == null) return;
            var dialog = new SaveFileDialog { FileName = "diagnostico-opl.csv", Filter = "Informe CSV (*.csv)|*.csv", DefaultExt = ".csv", AddExtension = true, OverwritePrompt = true };
            if (dialog.ShowDialog() != true) return;
            try
            {
                File.WriteAllText(dialog.FileName, OplDiagnosticReportExporter.ToCsv(_lastOplReport), new System.Text.UTF8Encoding(true));
                StatusText.Text = "Informe CSV guardado: " + dialog.FileName;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Error al exportar informe", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void RefreshDrives_Click(object sender, RoutedEventArgs e) { RefreshDrives(); }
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
