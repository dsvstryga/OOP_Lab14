using System.IO;
using System.IO.Compression;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;

namespace FileManager
{
    public partial class MainWindow : Window
    {
        private string _currentPath = "";
        private readonly Stack<string> _historyBack = new();
        private readonly Stack<string> _historyForward = new();
        private string? _clipboard = null;
        private bool _clipboardIsCut = false;
        private string? _editorFilePath = null;

        public MainWindow()
        {
            InitializeComponent();
            LoadDrives();
            LoadQuickAccess();
            Navigate(Environment.GetFolderPath(Environment.SpecialFolder.Desktop));
        }

        private void LoadDrives()
        {
            var drives = DriveInfo.GetDrives()
                .Where(d => d.IsReady)
                .Select(d => $"{d.Name} ({d.VolumeLabel})")
                .ToList();

            LstDrives.ItemsSource = drives;
        }

        private void LoadQuickAccess()
        {
            var items = new List<QuickAccessItem>
            {
                new() { Name = "Робочий стіл", Path = Environment.GetFolderPath(Environment.SpecialFolder.Desktop), Icon = "🖥" },
                new() { Name = "Документи",    Path = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), Icon = "📄" },
                new() { Name = "Завантаження", Path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"), Icon = "⬇" },
                new() { Name = "Зображення",   Path = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), Icon = "🖼" },
                new() { Name = "Музика",       Path = Environment.GetFolderPath(Environment.SpecialFolder.MyMusic), Icon = "🎵" },
                new() { Name = "Відео",        Path = Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), Icon = "🎬" },
            };

            LstQuickAccess.ItemsSource = items.Where(i => Directory.Exists(i.Path)).ToList();
        }

        private void Navigate(string path)
        {
            if (!Directory.Exists(path))
            {
                ShowStatus($"Каталог не існує: {path}", isError: true);
                return;
            }

            if (_currentPath != "" && _currentPath != path)
                _historyBack.Push(_currentPath);

            _historyForward.Clear();
            _currentPath = path;
            TxtPath.Text = path;

            RefreshFiles();
        }

        private void RefreshFiles()
        {
            if (string.IsNullOrEmpty(_currentPath)) return;

            try
            {
                var items = new List<FileSystemItem>();

                foreach (var dir in Directory.GetDirectories(_currentPath))
                {
                    try
                    {
                        var info = new DirectoryInfo(dir);
                        items.Add(new FileSystemItem
                        {
                            FullPath = dir,
                            Name = info.Name,
                            IsDirectory = true,
                            Modified = info.LastWriteTime,
                            Created = info.CreationTime,
                            Attributes = info.Attributes
                        });
                    }
                    catch { }
                }

                foreach (var file in Directory.GetFiles(_currentPath))
                {
                    try
                    {
                        var info = new FileInfo(file);
                        items.Add(new FileSystemItem
                        {
                            FullPath = file,
                            Name = info.Name,
                            IsDirectory = false,
                            Size = info.Length,
                            Modified = info.LastWriteTime,
                            Created = info.CreationTime,
                            Attributes = info.Attributes
                        });
                    }
                    catch { }
                }

                LstFiles.ItemsSource = items;
                TxtItemCount.Text = $"{items.Count(i => i.IsDirectory)} папок, {items.Count(i => !i.IsDirectory)} файлів";
                ShowStatus($"Відкрито: {_currentPath}");
                ClearPropertiesPanel();
            }
            catch (UnauthorizedAccessException)
            {
                ShowStatus("Немає доступу до цього каталогу", isError: true);
            }
            catch (Exception ex)
            {
                ShowStatus($"Помилка: {ex.Message}", isError: true);
            }
        }

        private FileSystemItem? GetSelectedItem()
            => LstFiles.SelectedItem as FileSystemItem;

        private void ShowStatus(string message, bool isError = false)
        {
            TxtStatus.Text = message;
            TxtStatus.Foreground = isError
                ? new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(243, 139, 168))
                : new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(88, 91, 112));
        }

        private void UpdatePropertiesPanel(FileSystemItem item)
        {
            TxtPropsIcon.Text = item.IsDirectory ? "📁" : GetFileIcon(item.Name);
            TxtPropsName.Text = item.Name;
            TxtPropsType.Text = item.TypeString;
            TxtPropsSize.Text = item.IsDirectory ? "—" : item.SizeString;
            TxtPropsCreated.Text = item.Created.ToString("dd.MM.yyyy HH:mm");
            TxtPropsModified.Text = item.Modified.ToString("dd.MM.yyyy HH:mm");
            TxtPropsPath.Text = item.FullPath;

            var attribs = new List<string>();
            if (item.Attributes.HasFlag(FileAttributes.ReadOnly)) attribs.Add("Тільки для читання");
            if (item.Attributes.HasFlag(FileAttributes.Hidden)) attribs.Add("Прихований");
            if (item.Attributes.HasFlag(FileAttributes.Archive)) attribs.Add("Архівний");
            if (item.Attributes.HasFlag(FileAttributes.System)) attribs.Add("Системний");
            TxtPropsAttribs.Text = attribs.Count > 0 ? string.Join(", ", attribs) : "Немає";

            if (!item.IsDirectory)
            {
                ChkReadOnly.IsChecked = item.Attributes.HasFlag(FileAttributes.ReadOnly);
                ChkHidden.IsChecked = item.Attributes.HasFlag(FileAttributes.Hidden);
                ChkArchive.IsChecked = item.Attributes.HasFlag(FileAttributes.Archive);
            }
        }

        private void ClearPropertiesPanel()
        {
            TxtPropsIcon.Text = "📁";
            TxtPropsName.Text = "Нічого не вибрано";
            TxtPropsType.Text = "";
            TxtPropsSize.Text = "";
            TxtPropsCreated.Text = "";
            TxtPropsModified.Text = "";
            TxtPropsPath.Text = "";
            TxtPropsAttribs.Text = "";
        }

        private string GetFileIcon(string name)
        {
            var ext = Path.GetExtension(name).ToLower();
            return ext switch
            {
                ".txt" or ".log" or ".md" => "📝",
                ".pdf" => "📕",
                ".doc" or ".docx" => "📘",
                ".xls" or ".xlsx" => "📗",
                ".zip" or ".rar" or ".7z" => "📦",
                ".jpg" or ".jpeg" or ".png" or ".bmp" or ".gif" => "🖼",
                ".mp3" or ".wav" or ".flac" => "🎵",
                ".mp4" or ".avi" or ".mkv" => "🎬",
                ".exe" or ".msi" => "⚙",
                ".cs" or ".js" or ".py" or ".cpp" => "💻",
                _ => "📄"
            };
        }

        // Navigation handlers

        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            if (_historyBack.Count == 0) return;
            _historyForward.Push(_currentPath);
            var prev = _historyBack.Pop();
            _currentPath = "";
            Navigate(prev);
        }

        private void BtnForward_Click(object sender, RoutedEventArgs e)
        {
            if (_historyForward.Count == 0) return;
            var next = _historyForward.Pop();
            _historyBack.Push(_currentPath);
            _currentPath = "";
            Navigate(next);
        }

        private void BtnUp_Click(object sender, RoutedEventArgs e)
        {
            var parent = Directory.GetParent(_currentPath)?.FullName;
            if (parent != null) Navigate(parent);
        }

        private void BtnRefresh_Click(object sender, RoutedEventArgs e) => RefreshFiles();

        private void TxtPath_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) Navigate(TxtPath.Text.Trim());
        }

        private void LstDrives_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (LstDrives.SelectedItem is string driveStr)
            {
                var driveLetter = driveStr.Split(' ')[0];
                Navigate(driveLetter);
            }
        }

        private void LstQuickAccess_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (LstQuickAccess.SelectedItem is QuickAccessItem item)
                Navigate(item.Path);
            LstQuickAccess.SelectedIndex = -1;
        }

        private void LstFiles_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var item = GetSelectedItem();
            if (item == null) return;

            if (item.IsDirectory)
            {
                Navigate(item.FullPath);
            }
            else
            {
                try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(item.FullPath) { UseShellExecute = true }); }
                catch (Exception ex) { ShowStatus($"Не вдалося відкрити: {ex.Message}", isError: true); }
            }
        }

        private void LstFiles_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var item = GetSelectedItem();
            if (item != null) UpdatePropertiesPanel(item);
        }

        private void BtnOpen_Click(object sender, RoutedEventArgs e)
        {
            LstFiles_MouseDoubleClick(sender, null!);
        }

        // New folder / new file

        private void BtnNewFolder_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new InputDialog("Нова папка", "Введіть назву нової папки:");
            if (dialog.ShowDialog() != true || string.IsNullOrWhiteSpace(dialog.Result)) return;

            var newPath = Path.Combine(_currentPath, dialog.Result);
            try
            {
                Directory.CreateDirectory(newPath);
                ShowStatus($"Папку створено: {newPath}");
                RefreshFiles();
            }
            catch (Exception ex)
            {
                ShowStatus($"Помилка: {ex.Message}", isError: true);
            }
        }

        private void BtnNewFile_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new InputDialog("Новий файл", "Введіть назву нового файлу:");
            if (dialog.ShowDialog() != true || string.IsNullOrWhiteSpace(dialog.Result)) return;

            var newPath = Path.Combine(_currentPath, dialog.Result);
            try
            {
                File.WriteAllText(newPath, "");
                ShowStatus($"Файл створено: {newPath}");
                RefreshFiles();
            }
            catch (Exception ex)
            {
                ShowStatus($"Помилка: {ex.Message}", isError: true);
            }
        }

        // Cut / Copy / Paste

        private void BtnCut_Click(object sender, RoutedEventArgs e)
        {
            var item = GetSelectedItem();
            if (item == null) return;
            _clipboard = item.FullPath;
            _clipboardIsCut = true;
            ShowStatus($"Вирізано: {item.Name}");
        }

        private void BtnCopy_Click(object sender, RoutedEventArgs e)
        {
            var item = GetSelectedItem();
            if (item == null) return;
            _clipboard = item.FullPath;
            _clipboardIsCut = false;
            ShowStatus($"Скопійовано: {item.Name}");
        }

        private void BtnPaste_Click(object sender, RoutedEventArgs e)
        {
            if (_clipboard == null)
            {
                ShowStatus("Буфер обміну порожній", isError: true);
                return;
            }

            try
            {
                var name = Path.GetFileName(_clipboard);
                var dest = Path.Combine(_currentPath, name);

                if (Directory.Exists(_clipboard))
                {
                    if (_clipboardIsCut)
                    {
                        if (!Directory.Exists(dest))
                            Directory.Move(_clipboard, dest);
                        else
                            ShowStatus("Папка з такою назвою вже існує", isError: true);
                    }
                    else
                    {
                        CopyDirectory(_clipboard, dest);
                    }
                }
                else if (File.Exists(_clipboard))
                {
                    File.Copy(_clipboard, dest, overwrite: true);
                    if (_clipboardIsCut) File.Delete(_clipboard);
                }

                if (_clipboardIsCut) _clipboard = null;
                ShowStatus($"Вставлено: {name}");
                RefreshFiles();
            }
            catch (Exception ex)
            {
                ShowStatus($"Помилка вставки: {ex.Message}", isError: true);
            }
        }

        private static void CopyDirectory(string source, string dest)
        {
            Directory.CreateDirectory(dest);
            foreach (var file in Directory.GetFiles(source))
                File.Copy(file, Path.Combine(dest, Path.GetFileName(file)), true);
            foreach (var dir in Directory.GetDirectories(source))
                CopyDirectory(dir, Path.Combine(dest, Path.GetFileName(dir)));
        }

        // Delete

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            var item = GetSelectedItem();
            if (item == null) return;

            var typeLabel = item.IsDirectory ? "папку" : "файл";
            var result = MessageBox.Show(
                $"Видалити {typeLabel} «{item.Name}»?",
                "Підтвердження видалення",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes) return;

            try
            {
                if (item.IsDirectory)
                    Directory.Delete(item.FullPath, recursive: true);
                else
                    File.Delete(item.FullPath);

                ShowStatus($"Видалено: {item.Name}");
                RefreshFiles();
            }
            catch (Exception ex)
            {
                ShowStatus($"Помилка видалення: {ex.Message}", isError: true);
            }
        }

        // Rename

        private void BtnRename_Click(object sender, RoutedEventArgs e)
        {
            var item = GetSelectedItem();
            if (item == null) return;

            var dialog = new InputDialog("Перейменування", "Нова назва:", item.Name);
            if (dialog.ShowDialog() != true || string.IsNullOrWhiteSpace(dialog.Result)) return;

            var newPath = Path.Combine(_currentPath, dialog.Result);
            try
            {
                if (item.IsDirectory)
                    Directory.Move(item.FullPath, newPath);
                else
                    File.Move(item.FullPath, newPath);

                ShowStatus($"Перейменовано на: {dialog.Result}");
                RefreshFiles();
            }
            catch (Exception ex)
            {
                ShowStatus($"Помилка: {ex.Message}", isError: true);
            }
        }

        // Properties panel

        private void BtnProperties_Click(object sender, RoutedEventArgs e)
        {
            var item = GetSelectedItem();
            if (item != null) UpdatePropertiesPanel(item);
        }

        // Directory-level move / copy from the bottom panel

        private void BtnMoveDir_Click(object sender, RoutedEventArgs e)
        {
            var item = GetSelectedItem();
            if (item == null || !item.IsDirectory)
            {
                ShowStatus("Спочатку виберіть папку у списку", isError: true);
                return;
            }

            var dest = TxtDirDestPath.Text.Trim();
            if (string.IsNullOrEmpty(dest))
            {
                ShowStatus("Введіть шлях призначення", isError: true);
                return;
            }

            try
            {
                Directory.Move(item.FullPath, dest);
                ShowStatus($"Папку переміщено до: {dest}");
                RefreshFiles();
            }
            catch (Exception ex)
            {
                ShowStatus($"Помилка: {ex.Message}", isError: true);
            }
        }

        private void BtnCopyDir_Click(object sender, RoutedEventArgs e)
        {
            var item = GetSelectedItem();
            if (item == null || !item.IsDirectory)
            {
                ShowStatus("Спочатку виберіть папку у списку", isError: true);
                return;
            }

            var dest = TxtDirDestPath.Text.Trim();
            if (string.IsNullOrEmpty(dest))
            {
                ShowStatus("Введіть шлях призначення", isError: true);
                return;
            }

            try
            {
                CopyDirectory(item.FullPath, dest);
                ShowStatus($"Папку скопійовано до: {dest}");
            }
            catch (Exception ex)
            {
                ShowStatus($"Помилка: {ex.Message}", isError: true);
            }
        }

        // File-level move / copy from the bottom panel

        private void BtnMoveFile_Click(object sender, RoutedEventArgs e)
        {
            var item = GetSelectedItem();
            if (item == null || item.IsDirectory)
            {
                ShowStatus("Спочатку виберіть файл у списку", isError: true);
                return;
            }

            var dest = TxtFileDest.Text.Trim();
            if (string.IsNullOrEmpty(dest))
            {
                ShowStatus("Введіть шлях або нову назву файлу", isError: true);
                return;
            }

            try
            {
                File.Move(item.FullPath, dest, overwrite: true);
                ShowStatus($"Файл переміщено до: {dest}");
                RefreshFiles();
            }
            catch (Exception ex)
            {
                ShowStatus($"Помилка: {ex.Message}", isError: true);
            }
        }

        private void BtnCopyFile_Click(object sender, RoutedEventArgs e)
        {
            var item = GetSelectedItem();
            if (item == null || item.IsDirectory)
            {
                ShowStatus("Спочатку виберіть файл у списку", isError: true);
                return;
            }

            var dest = TxtFileDest.Text.Trim();
            if (string.IsNullOrEmpty(dest))
            {
                ShowStatus("Введіть шлях призначення", isError: true);
                return;
            }

            try
            {
                File.Copy(item.FullPath, dest, overwrite: true);
                ShowStatus($"Файл скопійовано до: {dest}");
                RefreshFiles();
            }
            catch (Exception ex)
            {
                ShowStatus($"Помилка: {ex.Message}", isError: true);
            }
        }

        // File attributes

        private void BtnApplyAttribs_Click(object sender, RoutedEventArgs e)
        {
            var item = GetSelectedItem();
            if (item == null || item.IsDirectory)
            {
                ShowStatus("Виберіть файл для зміни атрибутів", isError: true);
                return;
            }

            try
            {
                var attribs = FileAttributes.Normal;
                if (ChkReadOnly.IsChecked == true) attribs |= FileAttributes.ReadOnly;
                if (ChkHidden.IsChecked == true) attribs |= FileAttributes.Hidden;
                if (ChkArchive.IsChecked == true) attribs |= FileAttributes.Archive;

                File.SetAttributes(item.FullPath, attribs);
                ShowStatus($"Атрибути файлу «{item.Name}» оновлено");
                RefreshFiles();
            }
            catch (Exception ex)
            {
                ShowStatus($"Помилка зміни атрибутів: {ex.Message}", isError: true);
            }
        }

        // ZIP archive / extract

        private void BtnZip_Click(object sender, RoutedEventArgs e)
        {
            var item = GetSelectedItem();
            if (item == null)
            {
                ShowStatus("Виберіть файл або папку для архівації", isError: true);
                return;
            }

            var zipPath = TxtZipPath.Text.Trim();
            if (string.IsNullOrEmpty(zipPath))
                zipPath = item.FullPath + ".zip";

            try
            {
                if (item.IsDirectory)
                    ZipFile.CreateFromDirectory(item.FullPath, zipPath);
                else
                {
                    using var archive = ZipFile.Open(zipPath, ZipArchiveMode.Create);
                    archive.CreateEntryFromFile(item.FullPath, item.Name);
                }

                ShowStatus($"Архів створено: {zipPath}");
                RefreshFiles();
            }
            catch (Exception ex)
            {
                ShowStatus($"Помилка архівації: {ex.Message}", isError: true);
            }
        }

        private void BtnUnzip_Click(object sender, RoutedEventArgs e)
        {
            var item = GetSelectedItem();
            if (item == null || item.IsDirectory ||
                !item.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
            {
                ShowStatus("Виберіть ZIP файл для розпакування", isError: true);
                return;
            }

            var dest = TxtZipPath.Text.Trim();
            if (string.IsNullOrEmpty(dest))
                dest = Path.Combine(_currentPath, Path.GetFileNameWithoutExtension(item.Name));

            try
            {
                ZipFile.ExtractToDirectory(item.FullPath, dest, overwriteFiles: true);
                ShowStatus($"Розпаковано до: {dest}");
                RefreshFiles();
            }
            catch (Exception ex)
            {
                ShowStatus($"Помилка розпакування: {ex.Message}", isError: true);
            }
        }

        // Text editor

        private void BtnEditorOpen_Click(object sender, RoutedEventArgs e)
        {
            var item = GetSelectedItem();
            string? path = null;

            if (item != null && !item.IsDirectory)
            {
                path = item.FullPath;
            }
            else
            {
                var dlg = new OpenFileDialog
                {
                    Filter = "Текстові файли|*.txt;*.log;*.md;*.cs;*.js;*.html;*.css;*.xml;*.json|Всі файли|*.*",
                    InitialDirectory = _currentPath
                };
                if (dlg.ShowDialog() == true)
                    path = dlg.FileName;
            }

            if (path == null) return;

            try
            {
                TxtEditor.Text = File.ReadAllText(path);
                _editorFilePath = path;
                TxtEditorFile.Text = Path.GetFileName(path);
                ShowStatus($"Відкрито в редакторі: {path}");
            }
            catch (Exception ex)
            {
                ShowStatus($"Не вдалося відкрити: {ex.Message}", isError: true);
            }
        }

        private void BtnEditorSave_Click(object sender, RoutedEventArgs e)
        {
            if (_editorFilePath == null)
            {
                BtnEditorSaveAs_Click(sender, e);
                return;
            }

            try
            {
                File.WriteAllText(_editorFilePath, TxtEditor.Text);
                ShowStatus($"Збережено: {_editorFilePath}");
                RefreshFiles();
            }
            catch (Exception ex)
            {
                ShowStatus($"Помилка збереження: {ex.Message}", isError: true);
            }
        }

        private void BtnEditorSaveAs_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                Filter = "Текстові файли|*.txt|Всі файли|*.*",
                InitialDirectory = _currentPath,
                FileName = _editorFilePath != null ? Path.GetFileName(_editorFilePath) : "новий_файл.txt"
            };

            if (dlg.ShowDialog() != true) return;

            try
            {
                File.WriteAllText(dlg.FileName, TxtEditor.Text);
                _editorFilePath = dlg.FileName;
                TxtEditorFile.Text = Path.GetFileName(dlg.FileName);
                ShowStatus($"Збережено як: {dlg.FileName}");
                RefreshFiles();
            }
            catch (Exception ex)
            {
                ShowStatus($"Помилка: {ex.Message}", isError: true);
            }
        }
    }
}
