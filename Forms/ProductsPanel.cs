using StockManager.Models;

namespace StockManager.Forms;

public class ProductsPanel : UserControl, IRefreshable
{
    private DataGridView _grid = null!;
    private TextBox      _search = null!;
    private ComboBox     _catFilter = null!;
    private List<Product> _products = new();

    public ProductsPanel()
    {
        Padding = new Padding(8);
        BuildUI();
        LoadData();
    }

    private void BuildUI()
    {
        // --- Панель кнопок сверху ---
        var toolbar = new Panel { Dock = DockStyle.Top, Height = 40 };

        _search = new TextBox
        {
            PlaceholderText = "Поиск...",
            Width = 180, Top = 6, Left = 0,
            Font = new Font("Segoe UI", 10)
        };
        _search.TextChanged += (_, _) => LoadData();

        var lblCat = new Label { Text = "Категория:", Top = 10, Left = 188, AutoSize = true };

        _catFilter = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 150, Top = 6, Left = 258,
            Font = new Font("Segoe UI", 10)
        };
        _catFilter.SelectedIndexChanged += (_, _) => LoadData();

        var btnAdd  = MakeBtn("Добавить", 420);
        var btnEdit = MakeBtn("Изменить", 510);
        var btnDel  = MakeBtn("Удалить",  600);
        var btnIn   = MakeBtn("Приход",   690);
        var btnOut  = MakeBtn("Расход",   778);

        btnAdd.Click  += (_, _) => OpenEditor(null);
        btnEdit.Click += (_, _) => { if (Selected() is { } p) OpenEditor(p); };
        btnDel.Click  += (_, _) => DeleteSelected();
        btnIn.Click   += (_, _) => { if (Selected() is { } p) OpenMovement(p, MovementType.In); };
        btnOut.Click  += (_, _) => { if (Selected() is { } p) OpenMovement(p, MovementType.Out); };

        toolbar.Controls.AddRange(new Control[]
            { _search, lblCat, _catFilter, btnAdd, btnEdit, btnDel, btnIn, btnOut });

        // --- Таблица ---
        _grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            BackgroundColor = Color.White,
            RowHeadersVisible = false,
            Font = new Font("Segoe UI", 10),
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };

        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Name",     HeaderText = "Название",    FillWeight = 28 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Category", HeaderText = "Категория",   FillWeight = 14 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Supplier", HeaderText = "Поставщик",   FillWeight = 14 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Price",    HeaderText = "Цена",        FillWeight = 10 });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Qty",      HeaderText = "Кол-во",      FillWeight = 9  });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "MinQty",   HeaderText = "Мин.",        FillWeight = 8  });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Unit",     HeaderText = "Ед.",         FillWeight = 7  });
        _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Status",   HeaderText = "Статус",      FillWeight = 10 });

        // Подсветка строк с маленьким остатком
        _grid.CellFormatting += (s, e) =>
        {
            if (e.RowIndex < 0 || e.RowIndex >= _products.Count) return;
            var p = _products[e.RowIndex];
            if (p.MinQuantity > 0 && p.Quantity <= p.MinQuantity)
                _grid.Rows[e.RowIndex].DefaultCellStyle.BackColor = Color.LightCoral;
        };

        _grid.CellDoubleClick += (_, _) => { if (Selected() is { } p) OpenEditor(p); };

        Controls.Add(_grid);
        Controls.Add(toolbar);

        LoadCategoryFilter();
    }

    private static Button MakeBtn(string text, int left) => new()
    {
        Text = text, Width = 82, Height = 28,
        Top = 6, Left = left,
        Font = new Font("Segoe UI", 9)
    };

    private void LoadCategoryFilter()
    {
        _catFilter.Items.Clear();
        _catFilter.Items.Add(new Category { Id = 0, Name = "Все" });
        foreach (var c in Program.Db.GetCategories()) _catFilter.Items.Add(c);
        _catFilter.SelectedIndex = 0;
    }

    private void LoadData()
    {
        var catId = (_catFilter.SelectedItem as Category)?.Id ?? 0;
        var text  = _search.Text.Trim();
        _products = Program.Db.GetProducts(text.Length > 0 ? text : null, catId);

        _grid.Rows.Clear();
        foreach (var p in _products)
        {
            var status = p.MinQuantity > 0 && p.Quantity <= p.MinQuantity ? "Мало!" : "OK";
            _grid.Rows.Add(p.Name, p.CategoryName, p.SupplierName,
                p.Price + " руб.", p.Quantity, p.MinQuantity, p.Unit, status);
        }
    }

    private Product? Selected()
    {
        if (_grid.SelectedRows.Count == 0) return null;
        int i = _grid.SelectedRows[0].Index;
        return i >= 0 && i < _products.Count ? _products[i] : null;
    }

    private void OpenEditor(Product? product)
    {
        using var dlg = new ProductEditForm(product);
        if (dlg.ShowDialog() == DialogResult.OK) { LoadData(); LoadCategoryFilter(); }
    }

    private void OpenMovement(Product product, MovementType type)
    {
        using var dlg = new MovementForm(product, type);
        if (dlg.ShowDialog() == DialogResult.OK) LoadData();
    }

    private void DeleteSelected()
    {
        if (Selected() is not { } p) return;
        var answer = MessageBox.Show($"Удалить товар «{p.Name}»?",
            "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (answer == DialogResult.Yes) { Program.Db.DeleteProduct(p.Id); LoadData(); }
    }

    public new void Refresh() => LoadData();
}
