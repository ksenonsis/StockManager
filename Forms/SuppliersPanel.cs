using StockManager.Models;

namespace StockManager.Forms;

public class SuppliersPanel : UserControl, IRefreshable
{
    private DataGridView  _grid = null!;
    private List<Supplier> _suppliers = new();

    public SuppliersPanel()
    {
        Padding = new Padding(8);
        BuildUI();
        LoadData();
    }

    private void BuildUI()
    {
        var toolbar = new Panel { Dock = DockStyle.Top, Height = 40 };

        var btnAdd  = MakeBtn("Добавить", 0);
        var btnEdit = MakeBtn("Изменить", 90);
        var btnDel  = MakeBtn("Удалить",  180);

        btnAdd.Click  += (_, _) => OpenEditor(null);
        btnEdit.Click += (_, _) => { if (Selected() is { } s) OpenEditor(s); };
        btnDel.Click  += (_, _) => DeleteSelected();

        toolbar.Controls.AddRange(new Control[] { btnAdd, btnEdit, btnDel });

        _grid = new DataGridView
        {
            Dock = DockStyle.Fill, ReadOnly = true,
            AllowUserToAddRows = false, AllowUserToDeleteRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false, BackgroundColor = Color.White,
            RowHeadersVisible = false, Font = new Font("Segoe UI", 10),
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Название",  FillWeight = 25 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Контакт",   FillWeight = 20 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Телефон",   FillWeight = 15 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Email",     FillWeight = 20 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Адрес",     FillWeight = 20 });

        _grid.CellDoubleClick += (_, _) => { if (Selected() is { } s) OpenEditor(s); };

        Controls.Add(_grid);
        Controls.Add(toolbar);
    }

    private static Button MakeBtn(string text, int left) => new()
        { Text = text, Width = 82, Height = 28, Top = 6, Left = left, Font = new Font("Segoe UI", 9) };

    private void LoadData()
    {
        _suppliers = Program.Db.GetSuppliers();
        _grid.Rows.Clear();
        foreach (var s in _suppliers)
            _grid.Rows.Add(s.Name, s.ContactPerson, s.Phone, s.Email, s.Address);
    }

    private Supplier? Selected()
    {
        if (_grid.SelectedRows.Count == 0) return null;
        int i = _grid.SelectedRows[0].Index;
        return i >= 0 && i < _suppliers.Count ? _suppliers[i] : null;
    }

    private void OpenEditor(Supplier? supplier)
    {
        using var dlg = new SupplierEditForm(supplier);
        if (dlg.ShowDialog() == DialogResult.OK) LoadData();
    }

    private void DeleteSelected()
    {
        if (Selected() is not { } s) return;
        if (MessageBox.Show($"Удалить «{s.Name}»?", "Подтверждение",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
        { Program.Db.DeleteSupplier(s.Id); LoadData(); }
    }

    public new void Refresh() => LoadData();
}

public class SupplierEditForm : Form
{
    private readonly Supplier? _supplier;
    private TextBox _name = null!, _contact = null!, _phone = null!, _email = null!, _address = null!;

    public SupplierEditForm(Supplier? supplier)
    {
        _supplier = supplier;
        Text = supplier == null ? "Новый поставщик" : "Редактировать поставщика";
        Size = new Size(400, 280);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false;
        BuildUI();
        if (supplier != null)
        {
            _name.Text = supplier.Name; _contact.Text = supplier.ContactPerson ?? "";
            _phone.Text = supplier.Phone ?? ""; _email.Text = supplier.Email ?? "";
            _address.Text = supplier.Address ?? "";
        }
    }

    private void BuildUI()
    {
        int y = 12;
        _name    = AddField("Название:",  ref y, new TextBox());
        _contact = AddField("Контакт:",   ref y, new TextBox());
        _phone   = AddField("Телефон:",   ref y, new TextBox());
        _email   = AddField("Email:",     ref y, new TextBox());
        _address = AddField("Адрес:",     ref y, new TextBox());

        var btnOk = new Button { Text = "Сохранить", Left = 200, Top = y + 10, Width = 90, Height = 28, DialogResult = DialogResult.OK };
        var btnCancel = new Button { Text = "Отмена", Left = 298, Top = y + 10, Width = 80, Height = 28, DialogResult = DialogResult.Cancel };
        btnOk.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(_name.Text)) { MessageBox.Show("Введите название."); DialogResult = DialogResult.None; return; }
            Program.Db.SaveSupplier(new Supplier { Id = _supplier?.Id ?? 0, Name = _name.Text.Trim(), ContactPerson = _contact.Text.Trim(), Phone = _phone.Text.Trim(), Email = _email.Text.Trim(), Address = _address.Text.Trim() });
        };
        Controls.Add(btnOk); Controls.Add(btnCancel);
        AcceptButton = btnOk; CancelButton = btnCancel;
    }

    private T AddField<T>(string label, ref int y, T ctrl) where T : Control
    {
        Controls.Add(new Label { Text = label, Left = 12, Top = y + 4, Width = 100, AutoSize = false });
        ctrl.Left = 118; ctrl.Top = y; ctrl.Width = 258; ctrl.Font = new Font("Segoe UI", 10);
        Controls.Add(ctrl); y += 34; return ctrl;
    }
}
