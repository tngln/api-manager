using System.Windows.Forms;

namespace APIMgr;

partial class MainForm
{
    private System.ComponentModel.IContainer components = null!;
    private Panel topPanel = null!;
    private CheckBox showPlainTextCheckBox = null!;
    private DataGridView entriesGrid = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _deleteIcon?.Dispose();
            components?.Dispose();
        }

        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        topPanel = new Panel();
        showPlainTextCheckBox = new CheckBox();
        entriesGrid = new DataGridView();
        topPanel.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)entriesGrid).BeginInit();
        SuspendLayout();
        // 
        // topPanel
        // 
        topPanel.Controls.Add(showPlainTextCheckBox);
        topPanel.Dock = DockStyle.Top;
        topPanel.Location = new Point(0, 0);
        topPanel.Name = "topPanel";
        topPanel.Padding = new Padding(12, 10, 12, 10);
        topPanel.Size = new Size(784, 44);
        topPanel.TabIndex = 0;
        // 
        // showPlainTextCheckBox
        // 
        showPlainTextCheckBox.AutoSize = true;
        showPlainTextCheckBox.Location = new Point(15, 12);
        showPlainTextCheckBox.Name = "showPlainTextCheckBox";
        showPlainTextCheckBox.Size = new Size(75, 21);
        showPlainTextCheckBox.TabIndex = 0;
        showPlainTextCheckBox.Text = "显示明文";
        showPlainTextCheckBox.UseVisualStyleBackColor = true;
        showPlainTextCheckBox.CheckedChanged += ToggleVisibilityButton_CheckedChanged;
        // 
        // entriesGrid
        // 
        entriesGrid.AllowUserToAddRows = false;
        entriesGrid.AllowUserToResizeRows = false;
        entriesGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        entriesGrid.BackgroundColor = SystemColors.Window;
        entriesGrid.BorderStyle = BorderStyle.None;
        entriesGrid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        entriesGrid.Dock = DockStyle.Fill;
        entriesGrid.Location = new Point(0, 44);
        entriesGrid.MultiSelect = false;
        entriesGrid.Name = "entriesGrid";
        entriesGrid.EditMode = DataGridViewEditMode.EditOnEnter;
        entriesGrid.RowHeadersVisible = false;
        entriesGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        entriesGrid.Size = new Size(784, 417);
        entriesGrid.TabIndex = 1;
        entriesGrid.CellContentClick += EntriesGrid_CellContentClick;
        entriesGrid.CellFormatting += EntriesGrid_CellFormatting;
        entriesGrid.CellMouseClick += EntriesGrid_CellMouseClick;
        entriesGrid.CellMouseMove += EntriesGrid_CellMouseMove;
        entriesGrid.CellPainting += EntriesGrid_CellPainting;
        entriesGrid.RowPrePaint += EntriesGrid_RowPrePaint;
        entriesGrid.EditingControlShowing += EntriesGrid_EditingControlShowing;
        entriesGrid.KeyDown += EntriesGrid_KeyDown;
        entriesGrid.MouseLeave += EntriesGrid_MouseLeave;
        entriesGrid.RowsRemoved += EntriesGrid_RowsRemoved;
        entriesGrid.SelectionChanged += EntriesGrid_SelectionChanged;
        entriesGrid.UserDeletedRow += EntriesGrid_UserDeletedRow;
        // 
        // MainForm
        // 
        AutoScaleDimensions = new SizeF(7F, 17F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(784, 461);
        Controls.Add(entriesGrid);
        Controls.Add(topPanel);
        MinimumSize = new Size(680, 360);
        Name = "MainForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "API Manager";
        Load += MainForm_Load;
        topPanel.ResumeLayout(false);
        topPanel.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)entriesGrid).EndInit();
        ResumeLayout(false);
    }
}
