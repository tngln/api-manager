using System.ComponentModel;
using System.Windows.Forms;

namespace APIMgr.Controls;

public sealed class DataGridViewDateTimePickerColumn : DataGridViewColumn
{
    public DataGridViewDateTimePickerColumn() : base(new DataGridViewDateTimePickerCell())
    {
        DefaultCellStyle.Format = "yyyy-MM-dd";
    }

    public override DataGridViewCell CellTemplate
    {
        get => base.CellTemplate;
        set
        {
            if (value is not DataGridViewDateTimePickerCell)
            {
                throw new InvalidCastException("CellTemplate must be a DataGridViewDateTimePickerCell.");
            }

            base.CellTemplate = value;
        }
    }
}

public sealed class DataGridViewDateTimePickerCell : DataGridViewTextBoxCell
{
    public DataGridViewDateTimePickerCell()
    {
        Style.Format = "yyyy-MM-dd";
    }

    public override Type EditType => typeof(DataGridViewDateTimePickerEditingControl);

    public override Type ValueType => typeof(DateTime?);

    public override object? DefaultNewRowValue => null;

    protected override object? GetFormattedValue(
        object? value,
        int rowIndex,
        ref DataGridViewCellStyle cellStyle,
        TypeConverter? valueTypeConverter,
        TypeConverter? formattedValueTypeConverter,
        DataGridViewDataErrorContexts context)
    {
        return value is DateTime date ? date.ToString("yyyy-MM-dd") : string.Empty;
    }

    public override void InitializeEditingControl(
        int rowIndex,
        object? initialFormattedValue,
        DataGridViewCellStyle dataGridViewCellStyle)
    {
        base.InitializeEditingControl(rowIndex, initialFormattedValue, dataGridViewCellStyle);

        if (DataGridView?.EditingControl is not DataGridViewDateTimePickerEditingControl control)
        {
            return;
        }

        if (Value is DateTime dateTime)
        {
            control.Checked = true;
            control.Value = dateTime;
        }
        else
        {
            control.Checked = false;
            control.Value = DateTime.Today;
        }
    }

    public override object? ParseFormattedValue(
        object? formattedValue,
        DataGridViewCellStyle cellStyle,
        TypeConverter? formattedValueTypeConverter,
        TypeConverter? valueTypeConverter)
    {
        return formattedValue;
    }
}

internal sealed class DataGridViewDateTimePickerEditingControl : DateTimePicker, IDataGridViewEditingControl
{
    private DataGridView? _dataGridView;
    private bool _valueChanged;
    private int _rowIndex;

    public DataGridViewDateTimePickerEditingControl()
    {
        Format = DateTimePickerFormat.Custom;
        CustomFormat = "yyyy-MM-dd";
        ShowCheckBox = true;
    }

    public object EditingControlFormattedValue
    {
        get => Checked ? Value.Date : null!;
        set
        {
            if (value is DateTime dateTime)
            {
                Checked = true;
                Value = dateTime;
            }
            else
            {
                Checked = false;
                Value = DateTime.Today;
            }
        }
    }

    public object GetEditingControlFormattedValue(DataGridViewDataErrorContexts context)
    {
        return Checked ? Value.Date : null!;
    }

    public void ApplyCellStyleToEditingControl(DataGridViewCellStyle dataGridViewCellStyle)
    {
        Font = dataGridViewCellStyle.Font;
        CalendarFont = dataGridViewCellStyle.Font;
    }

    public int EditingControlRowIndex
    {
        get => _rowIndex;
        set => _rowIndex = value;
    }

    public bool EditingControlWantsInputKey(Keys keyData, bool dataGridViewWantsInputKey)
    {
        return keyData switch
        {
            Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Home or Keys.End or Keys.PageDown or Keys.PageUp => true,
            _ => !dataGridViewWantsInputKey,
        };
    }

    public void PrepareEditingControlForEdit(bool selectAll)
    {
    }

    public bool RepositionEditingControlOnValueChange => false;

    public DataGridView? EditingControlDataGridView
    {
        get => _dataGridView;
        set => _dataGridView = value;
    }

    public bool EditingControlValueChanged
    {
        get => _valueChanged;
        set => _valueChanged = value;
    }

    public Cursor EditingPanelCursor => Cursors.Default;

    protected override void OnValueChanged(EventArgs eventargs)
    {
        NotifyDataGridView();
        base.OnValueChanged(eventargs);
    }

    protected override void OnCloseUp(EventArgs eventargs)
    {
        NotifyDataGridView();
        base.OnCloseUp(eventargs);
    }

    protected override void OnTextChanged(EventArgs e)
    {
        NotifyDataGridView();
        base.OnTextChanged(e);
    }

    private void NotifyDataGridView()
    {
        _valueChanged = true;
        _dataGridView?.NotifyCurrentCellDirty(true);
    }
}
