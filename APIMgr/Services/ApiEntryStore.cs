using System.Security.Cryptography;
using System.Text;
using APIMgr.Models;
using System.Globalization;

namespace APIMgr.Services;

public sealed class ApiEntryStore
{
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("APIMgr");
    private readonly string _filePath;

    public ApiEntryStore()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        _filePath = Path.Combine(appData, "APIMgr", "data.db");
    }

    public LoadResult Load()
    {
        if (!File.Exists(_filePath))
        {
            return new LoadResult([], null);
        }

        var result = new List<ApiEntry>();
        var warnings = new List<string>();
        string? currentName = null;
        string? currentApiKey = null;
        DateTime? currentExpiryDate = null;
        string? currentNotes = null;
        string? currentSectionName = null;
        string[] lines;
        string? fileWarningMessage = null;

        try
        {
            var fileText = File.ReadAllText(_filePath, Encoding.UTF8);
            var decodedText = TryDecodeFileContent(fileText, out var decodeWarningMessage);
            fileWarningMessage = decodeWarningMessage;
            lines = decodedText.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
        }
        catch (Exception ex)
        {
            return new LoadResult([], $"无法读取数据文件：{ex.Message}");
        }

        for (var lineIndex = 0; lineIndex < lines.Length; lineIndex++)
        {
            var rawLine = lines[lineIndex];
            var line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith(";") || line.StartsWith("#"))
            {
                continue;
            }

            if (line.StartsWith("[") && line.EndsWith("]"))
            {
                AppendEntry(result, currentName, currentApiKey, currentExpiryDate, currentNotes);
                currentName = null;
                currentApiKey = null;
                currentExpiryDate = null;
                currentNotes = null;
                currentSectionName = line.Substring(1, line.Length - 2);
                continue;
            }

            var separatorIndex = line.IndexOf('=');
            if (separatorIndex <= 0)
            {
                warnings.Add($"第 {lineIndex + 1} 行格式无效，已跳过。");
                continue;
            }

            var key = line.Substring(0, separatorIndex);
            var value = line.Substring(separatorIndex + 1);

            if (key.Equals("Name", StringComparison.OrdinalIgnoreCase))
            {
                currentName = Unescape(value);
            }
            else if (key.Equals("ApiKey", StringComparison.OrdinalIgnoreCase))
            {
                if (TryDecrypt(value, out var apiKey))
                {
                    currentApiKey = apiKey;
                }
                else
                {
                    var scope = currentSectionName is null ? $"第 {lineIndex + 1} 行" : $"节 [{currentSectionName}]";
                    warnings.Add($"{scope} 的 API Key 无法解密，已按空值处理。");
                    currentApiKey = string.Empty;
                }
            }
            else if (key.Equals("ExpiryDate", StringComparison.OrdinalIgnoreCase))
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    continue;
                }

                if (DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var expiryDate))
                {
                    currentExpiryDate = expiryDate.Date;
                }
                else
                {
                    warnings.Add($"第 {lineIndex + 1} 行的失效日期格式无效，已跳过。");
                }
            }
            else if (key.Equals("Notes", StringComparison.OrdinalIgnoreCase))
            {
                currentNotes = Unescape(value);
            }
        }

        AppendEntry(result, currentName, currentApiKey, currentExpiryDate, currentNotes);
        if (!string.IsNullOrWhiteSpace(fileWarningMessage))
        {
            warnings.Insert(0, fileWarningMessage ?? string.Empty);
        }

        var warningText = warnings.Count == 0 ? null : string.Join(Environment.NewLine, warnings);
        return new LoadResult(result, warningText);
    }

    public void Save(IEnumerable<ApiEntry> entries)
    {
        var directory = Path.GetDirectoryName(_filePath)!;
        Directory.CreateDirectory(directory);

        var builder = new StringBuilder();
        builder.AppendLine("; APIMgr data file");
        builder.AppendLine("; API keys are protected with DPAPI for the current user.");

        var index = 1;
        foreach (var entry in entries.Where(static e =>
                     !string.IsNullOrWhiteSpace(e.Name) ||
                     !string.IsNullOrWhiteSpace(e.ApiKey) ||
                     e.ExpiryDate.HasValue ||
                     !string.IsNullOrWhiteSpace(e.Notes)))
        {
            builder.AppendLine();
            builder.AppendLine($"[Entry{index}]");
            builder.Append("Name=").AppendLine(Escape(entry.Name ?? string.Empty));
            builder.Append("ApiKey=").AppendLine(Encrypt(entry.ApiKey ?? string.Empty));
            builder.Append("ExpiryDate=").AppendLine(entry.ExpiryDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty);
            builder.Append("Notes=").AppendLine(Escape(entry.Notes ?? string.Empty));
            index++;
        }

        var tempPath = Path.Combine(directory, $"{Path.GetFileName(_filePath)}.tmp");
        var backupPath = Path.Combine(directory, $"{Path.GetFileName(_filePath)}.bak");
        var encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        var fileContent = Convert.ToBase64String(encoding.GetBytes(builder.ToString()));

        File.WriteAllText(tempPath, fileContent, encoding);

        if (File.Exists(_filePath))
        {
            File.Replace(tempPath, _filePath, backupPath);
            TryDeleteFile(backupPath);
            return;
        }

        File.Move(tempPath, _filePath);
    }

    private static void AppendEntry(ICollection<ApiEntry> entries, string? name, string? apiKey, DateTime? expiryDate, string? notes)
    {
        if (name is null && apiKey is null && expiryDate is null && notes is null)
        {
            return;
        }

        entries.Add(new ApiEntry
        {
            Name = name ?? string.Empty,
            ApiKey = apiKey ?? string.Empty,
            ExpiryDate = expiryDate,
            Notes = notes ?? string.Empty,
        });
    }

    private static string Encrypt(string plainText)
    {
        var bytes = Encoding.UTF8.GetBytes(plainText);
        var protectedBytes = ProtectedData.Protect(bytes, Entropy, DataProtectionScope.CurrentUser);
        return Convert.ToBase64String(protectedBytes);
    }

    private static bool TryDecrypt(string cipherText, out string plainText)
    {
        if (string.IsNullOrWhiteSpace(cipherText))
        {
            plainText = string.Empty;
            return true;
        }

        try
        {
            var protectedBytes = Convert.FromBase64String(cipherText);
            var bytes = ProtectedData.Unprotect(protectedBytes, Entropy, DataProtectionScope.CurrentUser);
            plainText = Encoding.UTF8.GetString(bytes);
            return true;
        }
        catch (Exception)
        {
            plainText = string.Empty;
            return false;
        }
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (Exception)
        {
        }
    }

    private static string TryDecodeFileContent(string fileText, out string? warningMessage)
    {
        var normalized = fileText.Trim();
        if (normalized.Length == 0)
        {
            warningMessage = null;
            return string.Empty;
        }

        try
        {
            var bytes = Convert.FromBase64String(normalized);
            warningMessage = null;
            return Encoding.UTF8.GetString(bytes);
        }
        catch (FormatException)
        {
            warningMessage = "检测到旧版明文数据文件。当前已兼容读取，并会在下次保存时自动迁移为 Base64 格式。";
            return fileText;
        }
    }

    private static string Escape(string value)
    {
        value = value ?? string.Empty;

        return value
            .Replace("\\", "\\\\")
            .Replace("\r", "\\r")
            .Replace("\n", "\\n");
    }

    private static string Unescape(string value)
    {
        var builder = new StringBuilder(value.Length);

        for (var index = 0; index < value.Length; index++)
        {
            var current = value[index];
            if (current == '\\' && index + 1 < value.Length)
            {
                index++;
                builder.Append(value[index] switch
                {
                    'r' => '\r',
                    'n' => '\n',
                    '\\' => '\\',
                    _ => value[index],
                });
                continue;
            }

            builder.Append(current);
        }

        return builder.ToString();
    }

    public sealed record LoadResult(IReadOnlyList<ApiEntry> Entries, string? WarningMessage);
}
