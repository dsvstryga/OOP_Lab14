using System.IO;

namespace FileManager
{
    public class FileSystemItem
    {
        public string FullPath { get; set; } = "";
        public string Name { get; set; } = "";
        public bool IsDirectory { get; set; }
        public long Size { get; set; }
        public DateTime Modified { get; set; }
        public DateTime Created { get; set; }
        public FileAttributes Attributes { get; set; }

        public string DisplayName => IsDirectory ? $"📁  {Name}" : $"📄  {Name}";

        public string TypeString => IsDirectory ? "Папка" : GetExtensionLabel();

        public string SizeString
        {
            get
            {
                if (IsDirectory) return "";
                if (Size < 1024) return $"{Size} Б";
                if (Size < 1024 * 1024) return $"{Size / 1024.0:F1} КБ";
                if (Size < 1024L * 1024 * 1024) return $"{Size / (1024.0 * 1024):F1} МБ";
                return $"{Size / (1024.0 * 1024 * 1024):F2} ГБ";
            }
        }

        public string ModifiedString => Modified.ToString("dd.MM.yyyy HH:mm");

        public string AttributeString
        {
            get
            {
                var parts = new List<string>();
                if (Attributes.HasFlag(FileAttributes.ReadOnly)) parts.Add("R");
                if (Attributes.HasFlag(FileAttributes.Hidden)) parts.Add("H");
                if (Attributes.HasFlag(FileAttributes.Archive)) parts.Add("A");
                if (Attributes.HasFlag(FileAttributes.System)) parts.Add("S");
                return string.Join(" ", parts);
            }
        }

        private string GetExtensionLabel()
        {
            var ext = Path.GetExtension(Name).ToLower();
            return ext switch
            {
                ".txt" => "Текст",
                ".pdf" => "PDF",
                ".doc" or ".docx" => "Word",
                ".xls" or ".xlsx" => "Excel",
                ".zip" or ".rar" or ".7z" => "Архів",
                ".jpg" or ".jpeg" or ".png" or ".bmp" or ".gif" => "Зображення",
                ".mp3" or ".wav" or ".flac" => "Аудіо",
                ".mp4" or ".avi" or ".mkv" => "Відео",
                ".exe" => "Програма",
                ".cs" => "C# файл",
                ".js" => "JavaScript",
                ".html" or ".htm" => "HTML",
                "" => "Файл",
                _ => $"{ext.TrimStart('.')} файл"
            };
        }
    }

    public class QuickAccessItem
    {
        public string Name { get; set; } = "";
        public string Path { get; set; } = "";
        public string Icon { get; set; } = "📁";
    }
}
