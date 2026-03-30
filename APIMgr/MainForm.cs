using System.ComponentModel;
using System.Runtime.InteropServices;
using APIMgr.Controls;
using APIMgr.Models;
using APIMgr.Services;

namespace APIMgr;

public partial class MainForm : Form
{
    private const string NameColumnName = "NameColumn";
    private const string ApiKeyColumnName = "ApiKeyColumn";
    private const string ExpiryDateColumnName = "ExpiryDateColumn";
    private const string NotesColumnName = "NotesColumn";
    private const string ActionsColumnName = "ActionsColumn";
    private const int ActionButtonWidth = 32;
    private const int ActionButtonHeight = 32;
    private const int ActionAreaPadding = 2;
    private const int SiidDelete = 84;
    private const uint ShgsiIcon = 0x000000100;
    private const uint ShgsiSmallIcon = 0x000000001;

    private readonly BindingList<ApiEntry> _entries = [];
    private readonly ApiEntryStore _store = new();
    private readonly Bitmap? _deleteIcon = LoadDeleteIcon();
    private int _hoveredDeleteRow = -1;
    private bool _showPlainText;
    private bool _suspendSave;

    public MainForm()
    {
        InitializeComponent();
        ConfigureGrid();
        _entries.ListChanged += Entries_ListChanged;
    }

    private void MainForm_Load(object? sender, EventArgs e)
    {
        ReloadEntries();
    }

    private void ConfigureGrid()
    {
        entriesGrid.AutoGenerateColumns = false;
        entriesGrid.Columns.Clear();
        entriesGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = NameColumnName,
            DataPropertyName = nameof(ApiEntry.Name),
            HeaderText = "名称",
            FillWeight = 35,
        });
        entriesGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = ApiKeyColumnName,
            DataPropertyName = nameof(ApiEntry.ApiKey),
            HeaderText = "API Key",
            FillWeight = 34,
        });
        entriesGrid.Columns.Add(new DataGridViewDateTimePickerColumn
        {
            Name = ExpiryDateColumnName,
            DataPropertyName = nameof(ApiEntry.ExpiryDate),
            HeaderText = "失效日期",
            FillWeight = 16,
            MinimumWidth = 120,
        });
        entriesGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = NotesColumnName,
            DataPropertyName = nameof(ApiEntry.Notes),
            HeaderText = "备注",
            FillWeight = 24,
        });
        entriesGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = ActionsColumnName,
            HeaderText = string.Empty,
            ReadOnly = true,
            SortMode = DataGridViewColumnSortMode.NotSortable,
            FillWeight = 5,
            MinimumWidth = 56,
        });
        entriesGrid.DataSource = _entries;
        entriesGrid.ClipboardCopyMode = DataGridViewClipboardCopyMode.Disable;
        entriesGrid.RowTemplate.Height = 36;
    }

    private void ReloadEntries()
    {
        _suspendSave = true;
        _entries.Clear();

        var loadResult = _store.Load();
        foreach (var entry in loadResult.Entries)
        {
            _entries.Add(entry);
        }

        if (_entries.Count == 0)
        {
            _entries.Add(new ApiEntry());
        }

        _suspendSave = false;
        EnsurePlaceholderRow();
        PersistEntries(showErrorDialog: false);

        if (!string.IsNullOrWhiteSpace(loadResult.WarningMessage))
        {
            MessageBox.Show(
                $"数据文件已加载，但发现以下问题：{Environment.NewLine}{Environment.NewLine}{loadResult.WarningMessage}",
                "加载提示",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
    }

    private void PersistEntries(bool showErrorDialog = true)
    {
        if (_suspendSave)
        {
            return;
        }

        try
        {
            _store.Save(_entries);
        }
        catch (Exception ex)
        {
            if (!showErrorDialog)
            {
                return;
            }

            MessageBox.Show(
                $"保存数据时发生错误：{ex.Message}",
                "保存失败",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private void ToggleVisibilityButton_CheckedChanged(object? sender, EventArgs e)
    {
        _showPlainText = showPlainTextCheckBox.Checked;
        entriesGrid.InvalidateColumn(entriesGrid.Columns[ApiKeyColumnName].Index);
    }

    private void EntriesGrid_CellContentClick(object? sender, DataGridViewCellEventArgs e)
    {
    }

    private void EntriesGrid_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0)
        {
            return;
        }

        if (entriesGrid.Columns[e.ColumnIndex].Name == ActionsColumnName)
        {
            e.Value = string.Empty;
            e.FormattingApplied = true;
            return;
        }

        if (_showPlainText || e.RowIndex < 0 || entriesGrid.Columns[e.ColumnIndex].Name != ApiKeyColumnName)
        {
            return;
        }

        if (e.Value is string apiKey && apiKey.Length > 0)
        {
            e.Value = new string('●', Math.Max(8, apiKey.Length));
            e.FormattingApplied = true;
        }
    }

    private void EntriesGrid_RowPrePaint(object? sender, DataGridViewRowPrePaintEventArgs e)
    {
        if (e.RowIndex < 0 || e.RowIndex >= _entries.Count)
        {
            return;
        }

        var row = entriesGrid.Rows[e.RowIndex];
        var state = GetExpiryVisualState(_entries[e.RowIndex]);

        row.DefaultCellStyle.BackColor = state.BackColor;
        row.DefaultCellStyle.SelectionBackColor = state.BackColor;
        row.DefaultCellStyle.ForeColor = SystemColors.ControlText;
        row.DefaultCellStyle.SelectionForeColor = SystemColors.ControlText;
    }

    private void EntriesGrid_EditingControlShowing(object? sender, DataGridViewEditingControlShowingEventArgs e)
    {
        if (e.Control is not TextBox textBox)
        {
            return;
        }

        var isApiKeyColumn = entriesGrid.CurrentCell?.OwningColumn.Name == ApiKeyColumnName;
        textBox.UseSystemPasswordChar = isApiKeyColumn && !_showPlainText;

        if (isApiKeyColumn)
        {
            BeginInvoke(() => textBox.SelectAll());
        }
    }

    private void EntriesGrid_CellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex < 0 || entriesGrid.Columns[e.ColumnIndex].Name != ActionsColumnName)
        {
            return;
        }

        e.PaintBackground(e.CellBounds, true);
        e.PaintContent(e.CellBounds);

        if (e.Graphics is not null && ShouldShowActionButtons(e.RowIndex))
        {
            DrawDeleteButton(e.Graphics, GetDeleteButtonBounds(e.CellBounds), e.RowIndex == _hoveredDeleteRow);
        }

        e.Handled = true;
    }

    private void EntriesGrid_CellMouseClick(object? sender, DataGridViewCellMouseEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0 || entriesGrid.Columns[e.ColumnIndex].Name != ActionsColumnName)
        {
            return;
        }

        if (!ShouldShowActionButtons(e.RowIndex))
        {
            return;
        }

        var cellBounds = entriesGrid.GetCellDisplayRectangle(e.ColumnIndex, e.RowIndex, false);
        var clickPoint = new Point(cellBounds.X + e.X, cellBounds.Y + e.Y);

        if (GetDeleteButtonBounds(cellBounds).Contains(clickPoint))
        {
            entriesGrid.CurrentCell = entriesGrid.Rows[e.RowIndex].Cells[NameColumnName];
            DeleteCurrentRow();
        }
    }

    private void EntriesGrid_CellMouseMove(object? sender, DataGridViewCellMouseEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0 || entriesGrid.Columns[e.ColumnIndex].Name != ActionsColumnName || !ShouldShowActionButtons(e.RowIndex))
        {
            UpdateHoveredDeleteRow(-1);
            return;
        }

        var cellBounds = entriesGrid.GetCellDisplayRectangle(e.ColumnIndex, e.RowIndex, false);
        var hoverPoint = new Point(cellBounds.X + e.X, cellBounds.Y + e.Y);
        var isHoveringDelete = GetDeleteButtonBounds(cellBounds).Contains(hoverPoint);
        UpdateHoveredDeleteRow(isHoveringDelete ? e.RowIndex : -1);
    }

    private void EntriesGrid_MouseLeave(object? sender, EventArgs e)
    {
        UpdateHoveredDeleteRow(-1);
    }

    private void EntriesGrid_KeyDown(object? sender, KeyEventArgs e)
    {
        if (!e.Control || e.KeyCode != Keys.C)
        {
            return;
        }

        if (TryCopyCurrentApiKey())
        {
            e.SuppressKeyPress = true;
            e.Handled = true;
        }
    }

    private void EntriesGrid_RowsRemoved(object? sender, DataGridViewRowsRemovedEventArgs e)
    {
        EnsurePlaceholderRow();
        PersistEntries();
    }

    private void EntriesGrid_SelectionChanged(object? sender, EventArgs e)
    {
        UpdateHoveredDeleteRow(-1);
        entriesGrid.Invalidate();
    }

    private void EntriesGrid_UserDeletedRow(object? sender, DataGridViewRowEventArgs e)
    {
        EnsurePlaceholderRow();
        PersistEntries();
    }

    private void Entries_ListChanged(object? sender, ListChangedEventArgs e)
    {
        if (e.ListChangedType is ListChangedType.ItemAdded or ListChangedType.ItemChanged or ListChangedType.ItemDeleted or ListChangedType.Reset)
        {
            EnsurePlaceholderRow();
            PersistEntries();
            entriesGrid.Invalidate();
        }
    }

    private void DeleteCurrentRow()
    {
        if (entriesGrid.CurrentRow?.DataBoundItem is not ApiEntry entry)
        {
            return;
        }

        if (IsPlaceholderEntry(entry))
        {
            return;
        }

        var displayName = string.IsNullOrWhiteSpace(entry.Name) ? "这条记录" : $"“{entry.Name}”";
        var confirmed = MessageBox.Show(
            $"确定要删除 {displayName} 吗？",
            "确认删除",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2);

        if (confirmed != DialogResult.Yes)
        {
            return;
        }

        _entries.Remove(entry);
        EnsurePlaceholderRow();
        PersistEntries();
    }

    private bool TryCopyCurrentApiKey()
    {
        if (entriesGrid.CurrentRow == null)
        {
            return false;
        }

        var rowEntry = entriesGrid.CurrentRow.DataBoundItem as ApiEntry;
        if (rowEntry == null || string.IsNullOrEmpty(rowEntry.ApiKey))
        {
            return false;
        }

        Clipboard.SetText(rowEntry.ApiKey);
        return true;
    }

    private void EnsurePlaceholderRow()
    {
        if (_entries.Count > 1)
        {
            for (var index = _entries.Count - 2; index >= 0; index--)
            {
                if (IsPlaceholderEntry(_entries[index]))
                {
                    _entries.RemoveAt(index);
                }
            }
        }

        if (_entries.Count > 0 && !HasContent(_entries[_entries.Count - 1]))
        {
            entriesGrid.InvalidateColumn(entriesGrid.Columns[ActionsColumnName].Index);
            return;
        }

        if (_entries.Count == 0)
        {
            _entries.Add(new ApiEntry());
            return;
        }

        _entries.Add(new ApiEntry());
    }

    private bool ShouldShowActionButtons(int rowIndex)
    {
        if (rowIndex < 0 || rowIndex >= _entries.Count || !entriesGrid.Rows[rowIndex].Selected)
        {
            return false;
        }

        return !IsPlaceholderEntry(_entries[rowIndex]);
    }

    private static bool HasContent(ApiEntry entry)
    {
        return !string.IsNullOrWhiteSpace(entry.Name) ||
               !string.IsNullOrWhiteSpace(entry.ApiKey) ||
               entry.ExpiryDate.HasValue ||
               !string.IsNullOrWhiteSpace(entry.Notes);
    }

    private static bool IsPlaceholderEntry(ApiEntry entry)
    {
        return !HasContent(entry);
    }

    private static Rectangle GetDeleteButtonBounds(Rectangle cellBounds)
    {
        var startX = cellBounds.X + Math.Max(ActionAreaPadding, (cellBounds.Width - ActionButtonWidth) / 2);
        var startY = cellBounds.Y + Math.Max(4, (cellBounds.Height - ActionButtonHeight) / 2);
        return new Rectangle(startX, startY, ActionButtonWidth, ActionButtonHeight);
    }

    private void DrawDeleteButton(Graphics graphics, Rectangle bounds, bool isHovered)
    {
        if (isHovered)
        {
            using var pen = new Pen(SystemColors.ControlDark);
            var borderBounds = Rectangle.Inflate(bounds, -1, -1);
            graphics.DrawRectangle(pen, borderBounds);
        }

        if (_deleteIcon is null)
        {
            return;
        }

        var iconX = bounds.X + (bounds.Width - _deleteIcon.Width) / 2;
        var iconY = bounds.Y + (bounds.Height - _deleteIcon.Height) / 2;
        graphics.DrawImage(_deleteIcon, iconX, iconY, _deleteIcon.Width, _deleteIcon.Height);
    }

    private void UpdateHoveredDeleteRow(int rowIndex)
    {
        if (_hoveredDeleteRow == rowIndex)
        {
            return;
        }

        var previousRow = _hoveredDeleteRow;
        _hoveredDeleteRow = rowIndex;

        InvalidateActionRow(previousRow);
        InvalidateActionRow(_hoveredDeleteRow);
    }

    private void InvalidateActionRow(int rowIndex)
    {
        if (rowIndex < 0 || rowIndex >= entriesGrid.Rows.Count)
        {
            return;
        }

        var columnIndex = entriesGrid.Columns[ActionsColumnName].Index;
        entriesGrid.InvalidateCell(columnIndex, rowIndex);
    }

    private static Bitmap? LoadDeleteIcon()
    {
        var info = new ShStockIconInfo
        {
            cbSize = (uint)Marshal.SizeOf<ShStockIconInfo>(),
        };

        var result = SHGetStockIconInfo(SiidDelete, ShgsiIcon | ShgsiSmallIcon, ref info);
        if (result != 0 || info.hIcon == IntPtr.Zero)
        {
            return null;
        }

        try
        {
            using var icon = Icon.FromHandle(info.hIcon);
            return icon.ToBitmap();
        }
        finally
        {
            DestroyIcon(info.hIcon);
        }
    }

    [DllImport("Shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHGetStockIconInfo(int siid, uint uFlags, ref ShStockIconInfo psii);

    [DllImport("User32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ShStockIconInfo
    {
        public uint cbSize;
        public IntPtr hIcon;
        public int iSysImageIndex;
        public int iIcon;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string szPath;
    }

    private static ExpiryVisualState GetExpiryVisualState(ApiEntry entry)
    {
        if (!entry.ExpiryDate.HasValue)
        {
            return new ExpiryVisualState(SystemColors.Window);
        }

        var today = DateTime.Today;
        var expiryDate = entry.ExpiryDate.Value.Date;

        if (expiryDate <= today)
        {
            return new ExpiryVisualState(Color.FromArgb(255, 221, 221));
        }

        if (expiryDate <= today.AddMonths(1))
        {
            return new ExpiryVisualState(Color.FromArgb(255, 245, 204));
        }

        return new ExpiryVisualState(SystemColors.Window);
    }

    private readonly record struct ExpiryVisualState(Color BackColor);
}
