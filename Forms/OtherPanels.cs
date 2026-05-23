using StockManager.Models;

namespace StockManager.Forms;

// ── КАТЕГОРИИ ─────────────────────────────────────────────────────────────────

public class CategoriesPanel : UserControl, IRefreshable
{
    private DataGridView  _grid = null!;
    private List<Category> _cats = new();

    public CategoriesPanel() { Padding = new Padding(8); BuildUI(); LoadData(); }

    private void BuildUI()
    {
        var toolbar = new Panel { Dock = DockStyle.Top, Height = 40 };

        var btnAdd  = MakeBtn("Добавить", 0);
        var btnEdit = MakeBtn("Изменить", 90);
        var btnDel  = MakeBtn("Удалить",  180);

        btnAdd.Click  += (_, _) => OpenEditor(null);
        btnEdit.Click += (_, _) => { if (Selected() is { } c) OpenEditor(c); };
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
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Название",   FillWeight = 40 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Описание",   FillWeight = 60 });

        _grid.CellDoubleClick += (_, _) => { if (Selected() is { } c) OpenEditor(c); };
        Controls.Add(_grid);
        Controls.Add(toolbar);
    }

    private static Button MakeBtn(string text, int left) => new()
        { Text = text, Width = 82, Height = 28, Top = 6, Left = left, Font = new Font("Segoe UI", 9) };

    private void LoadData()
    {
        _cats = Program.Db.GetCategories();
        _grid.Rows.Clear();
        foreach (var c in _cats) _grid.Rows.Add(c.Name, c.Description);
    }

    private Category? Selected()
    {
        if (_grid.SelectedRows.Count == 0) return null;
        int i = _grid.SelectedRows[0].Index;
        return i >= 0 && i < _cats.Count ? _cats[i] : null;
    }

    private void OpenEditor(Category? cat)
    {
        using var dlg = new CategoryEditForm(cat);
        if (dlg.ShowDialog() == DialogResult.OK) LoadData();
    }

    private void DeleteSelected()
    {
        if (Selected() is not { } c) return;
        if (MessageBox.Show($"Удалить «{c.Name}»?", "Подтверждение",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
        { Program.Db.DeleteCategory(c.Id); LoadData(); }
    }

    public new void Refresh() => LoadData();
}

public class CategoryEditForm : Form
{
    private readonly Category? _cat;
    private TextBox _name = null!, _desc = null!;

    public CategoryEditForm(Category? cat)
    {
        _cat = cat;
        Text = cat == null ? "Новая категория" : "Редактировать категорию";
        Size = new Size(360, 180);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false;
        BuildUI();
        if (cat != null) { _name.Text = cat.Name; _desc.Text = cat.Description ?? ""; }
    }

    private void BuildUI()
    {
        int y = 12;
        _name = AddF("Название:", ref y, new TextBox());
        _desc = AddF("Описание:", ref y, new TextBox());

        var btnOk = new Button { Text = "Сохранить", Left = 170, Top = y + 8, Width = 90, Height = 28, DialogResult = DialogResult.OK };
        var btnCancel = new Button { Text = "Отмена", Left = 268, Top = y + 8, Width = 80, Height = 28, DialogResult = DialogResult.Cancel };
        btnOk.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(_name.Text)) { MessageBox.Show("Введите название."); DialogResult = DialogResult.None; return; }
            Program.Db.SaveCategory(new Category { Id = _cat?.Id ?? 0, Name = _name.Text.Trim(), Description = _desc.Text.Trim() });
        };
        Controls.Add(btnOk); Controls.Add(btnCancel);
        AcceptButton = btnOk; CancelButton = btnCancel;
    }

    private T AddF<T>(string lbl, ref int y, T ctrl) where T : Control
    {
        Controls.Add(new Label { Text = lbl, Left = 12, Top = y + 4, Width = 100 });
        ctrl.Left = 118; ctrl.Top = y; ctrl.Width = 220; ctrl.Font = new Font("Segoe UI", 10);
        Controls.Add(ctrl); y += 34; return ctrl;
    }
}

// ── ДВИЖЕНИЕ ТОВАРОВ ─────────────────────────────────────────────────────────

public class MovementsPanel : UserControl, IRefreshable
{
    private DataGridView _grid = null!;

    public MovementsPanel() { Padding = new Padding(8); BuildUI(); LoadData(); }

    private void BuildUI()
    {
        var toolbar = new Panel { Dock = DockStyle.Top, Height = 40 };
        var btnRefresh = new Button
            { Text = "Обновить", Width = 90, Height = 28, Top = 6, Left = 0, Font = new Font("Segoe UI", 9) };
        btnRefresh.Click += (_, _) => LoadData();
        toolbar.Controls.Add(btnRefresh);

        _grid = new DataGridView
        {
            Dock = DockStyle.Fill, ReadOnly = true,
            AllowUserToAddRows = false, AllowUserToDeleteRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            BackgroundColor = Color.White, RowHeadersVisible = false,
            Font = new Font("Segoe UI", 10),
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Дата",       FillWeight = 15 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Товар",      FillWeight = 25 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Тип",        FillWeight = 10 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Кол-во",     FillWeight = 10 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Цена",       FillWeight = 10 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Поставщик",  FillWeight = 15 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Примечание", FillWeight = 15 });

        Controls.Add(_grid);
        Controls.Add(toolbar);
    }

    private void LoadData()
    {
        var list = Program.Db.GetMovements();
        _grid.Rows.Clear();
        foreach (var m in list)
            _grid.Rows.Add(
                m.MovedAt.ToString("dd.MM.yyyy HH:mm"),
                m.ProductName,
                m.Type == MovementType.In ? "Приход" : "Расход",
                m.Quantity,
                m.UnitPrice + " руб.",
                m.SupplierName,
                m.Note);
    }

    public new void Refresh() => LoadData();
}
